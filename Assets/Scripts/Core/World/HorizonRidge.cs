using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Anneau de collines à l'horizon (lot « visible 7 ») : ruban fermé autour d'un centre, dont la crête ondule par
    /// plusieurs sinusoïdes de périodes premières entre elles (les collines de Yaoundé), pied sous le sol. Logique pure.
    /// </summary>
    public static class HorizonRidge
    {
        /// <summary>Hauteur de la crête à l'angle <paramref name="angle"/> (rad) : entre minH et maxH, déterministe pour une graine.</summary>
        public static float Height(float angle, float minH, float maxH, int seed)
        {
            var p = seed * 0.7f;
            var v = 0.42f * Math.Sin(angle * 3f + p) + 0.26f * Math.Sin(angle * 7f + p * 1.7f) + 0.14f * Math.Sin(angle * 13f + p * 0.3f)
                + 0.1f * Math.Sin(angle * 29f + p * 2.3f) + 0.08f * Math.Sin(angle * 53f + p * 0.9f); // crête dentelée : cimes d'arbres
            var t = (float)(v * 0.5 + 0.5); // 0..1
            return minH + (maxH - minH) * Math.Max(0f, Math.Min(1f, t));
        }

        /// <summary>Mont isolé (gaussienne) planté dans l'anneau : angle central, demi-largeur (rad), hauteur de sa cime ; <paramref name="rows"/> rangées de sommets du pied à la cime.</summary>
        public static void AddPeak(MeshData m, float radius, float centerAngle, float halfWidth, float peakHeight, float baseY, int rows = 1)
        {
            const int n = 48;
            if (rows < 1) rows = 1;
            var prev = new int[rows + 1];
            for (var i = 0; i <= n; i++)
            {
                var a = centerAngle + (i / (float)n * 2f - 1f) * halfWidth * 2f;
                var g = (float)Math.Exp(-Math.Pow((a - centerAngle) / halfWidth, 2));
                float x = (float)Math.Cos(a) * radius * 0.995f, z = (float)Math.Sin(a) * radius * 0.995f;
                var inward = new Vec3(-(float)Math.Cos(a), 0f, -(float)Math.Sin(a));
                var cur = new int[rows + 1];
                for (var r = 0; r <= rows; r++)
                    cur[r] = m.AddVertex(new Vec3(x, baseY + (baseY + (peakHeight - baseY) * g - baseY) * (r / (float)rows), z), i / (float)n, r / (float)rows);
                if (i > 0)
                    for (var r = 0; r < rows; r++)
                    {
                        m.AddTriangle(prev[r], prev[r + 1], cur[r + 1], inward);
                        m.AddTriangle(prev[r], cur[r + 1], cur[r], inward);
                    }
                prev = cur;
            }
        }

        /// <summary>Anneau à <paramref name="rows"/> rangées de sommets (couleurs par sommet : taches d'arbres sur les pentes).</summary>
        public static void BuildGrid(MeshData m, float radius, float baseY, float minH, float maxH, int segments, int seed, int rows)
        {
            if (segments < 8) segments = 8;
            if (rows < 1) rows = 1;
            var ids = new int[segments, rows + 1];
            for (var i = 0; i < segments; i++)
            {
                var a = (float)(i * 2.0 * Math.PI / segments);
                float x = (float)Math.Cos(a) * radius, z = (float)Math.Sin(a) * radius;
                var top = Height(a, minH, maxH, seed);
                for (var r = 0; r <= rows; r++)
                    ids[i, r] = m.AddVertex(new Vec3(x, baseY + (top - baseY) * (r / (float)rows), z), i / (float)segments, r / (float)rows);
            }
            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                var inward = new Vec3(-(float)Math.Cos((i + 0.5) * 2.0 * Math.PI / segments), 0f, -(float)Math.Sin((i + 0.5) * 2.0 * Math.PI / segments));
                for (var r = 0; r < rows; r++)
                {
                    m.AddTriangle(ids[i, r], ids[i, r + 1], ids[j, r + 1], inward);
                    m.AddTriangle(ids[i, r], ids[j, r + 1], ids[j, r], inward);
                }
            }
        }

        /// <summary>Ruban : sommets en bas (baseY) puis en haut (crête), faces tournées vers le centre.</summary>
        public static void Build(MeshData m, float radius, float baseY, float minH, float maxH, int segments, int seed)
        {
            if (segments < 8) segments = 8;
            var down = new int[segments];
            var up = new int[segments];
            for (var i = 0; i < segments; i++)
            {
                var a = (float)(i * 2.0 * Math.PI / segments);
                float x = (float)Math.Cos(a) * radius, z = (float)Math.Sin(a) * radius;
                down[i] = m.AddVertex(new Vec3(x, baseY, z), i / (float)segments, 0f);
                up[i] = m.AddVertex(new Vec3(x, Height(a, minH, maxH, seed), z), i / (float)segments, 1f);
            }
            for (var i = 0; i < segments; i++)
            {
                var j = (i + 1) % segments;
                var inward = new Vec3(-(float)Math.Cos((i + 0.5) * 2.0 * Math.PI / segments), 0f, -(float)Math.Sin((i + 0.5) * 2.0 * Math.PI / segments));
                m.AddTriangle(down[i], up[i], up[j], inward);
                m.AddTriangle(down[i], up[j], down[j], inward);
            }
        }
    }
}
