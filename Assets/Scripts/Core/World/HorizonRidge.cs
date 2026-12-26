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
            var v = 0.5f * Math.Sin(angle * 3f + p) + 0.3f * Math.Sin(angle * 7f + p * 1.7f) + 0.2f * Math.Sin(angle * 13f + p * 0.3f);
            var t = (float)(v * 0.5 + 0.5); // 0..1
            return minH + (maxH - minH) * Math.Max(0f, Math.Min(1f, t));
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
