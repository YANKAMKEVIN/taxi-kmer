using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Usure de la chaussée le long de l'itinéraire (lot « visible 3 ») : bord de goudron mangé par la terre rouge (largeur
    /// irrégulière), caniveau sombre au pied de la bordure, pièces de réfection et nids-de-poule posés à plat juste
    /// au-dessus du goudron. Déterministe (graine fixe), interrompu aux carrefours. Logique pure.
    /// </summary>
    public static class RoadWear
    {
        public const float DustY = 0.075f;
        public const float GutterY = 0.065f;
        public const float PatchY = 0.07f;
        public const float HoleY = 0.085f;

        /// <param name="setAt">Jeu de sous-maillages du bloc qui contient le point (x, z).</param>
        public static void Build(Func<float, float, MeshSet> setAt, float[] route, RoadEdges edges, Func<float, float, bool> nearOtherRoad, int seed)
        {
            if (route == null || route.Length < 4) return;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            const float step = 2f;
            foreach (var side in new[] { -1f, 1f })
            {
                float runGutter = 0f, runDust = 0f;
                for (var d = 0f; d + step <= length + 1e-3f; d += step)
                {
                    var d1 = Math.Min(length, d + step);
                    Frame(route, cum, edges, d, side, out var a);
                    Frame(route, cum, edges, d1, side, out var b);
                    if (nearOtherRoad(a.X, a.Z) || nearOtherRoad(b.X, b.Z)) { runGutter = runDust = 0f; continue; }
                    var set = setAt(a.X, a.Z);
                    // Caniveau : bande sombre de 0,45 m au pied de la bordure.
                    Strip(set[CitySlot.Patch], a, b, 0.5f, 0.05f, GutterY, runGutter, d1 - d);
                    runGutter += d1 - d;
                    // Terre rouge qui mord le goudron : largeur de 0,2 à 1,5 m, valeur de bruit différente à chaque pas.
                    var wa = Width(seed, side, d);
                    var wb = Width(seed, side, d1);
                    if (wa < 0.25f && wb < 0.25f) { runDust = 0f; continue; }
                    StripVar(set[CitySlot.RoadDirt], a, b, wa, wb, DustY, runDust, d1 - d);
                    runDust += d1 - d;
                }
            }
            // Pièces de réfection et nids-de-poule : un tirage par tranche de 28 m, sur toute la largeur de la chaussée.
            for (var d = 12f; d < length - 12f; d += 28f)
            {
                var h = Hash(seed, (int)d, 7);
                if (h % 100 < 35) continue;
                Frame(route, cum, edges, d, 1f, out var right);
                Frame(route, cum, edges, d, -1f, out var left);
                if (nearOtherRoad(right.X, right.Z) || nearOtherRoad(left.X, left.Z)) continue;
                var t = 0.15f + 0.7f * (Hash(seed, (int)d, 11) % 100) / 100f;
                float px = left.X + (right.X - left.X) * t, pz = left.Z + (right.Z - left.Z) * t;
                var set = setAt(px, pz);
                var rot = (Hash(seed, (int)d, 13) % 628) / 100f;
                if (h % 3 == 0) Patch(set[CitySlot.Patch], px, pz, 1.2f + (h % 7) * 0.12f, 2.2f + (h % 5) * 0.3f, rot, PatchY);
                else Pothole(set[CitySlot.Pothole], px, pz, 0.35f + (h % 6) * 0.08f, rot, HoleY);
            }
        }

        private struct Pt { public float X, Z, DirX, DirZ, RX, RZ; }

        /// <summary>Point du bord du goudron (côté <paramref name="side"/>) et repère local.</summary>
        private static void Frame(float[] route, float[] cum, RoadEdges edges, float along, float side, out Pt p)
        {
            WorldGeometry.SampleAlong(route, cum, along, out var cx, out var cz, out var dx, out var dz);
            float rx = dz, rz = -dx;
            var e = edges.At(along, side);
            p = new Pt { X = cx + rx * side * e, Z = cz + rz * side * e, DirX = dx, DirZ = dz, RX = rx * side, RZ = rz * side };
        }

        /// <summary>Bande de largeur constante, de <paramref name="from"/> m vers le centre jusqu'à <paramref name="to"/> m.</summary>
        private static void Strip(MeshData m, Pt a, Pt b, float width, float inset, float y, float run, float len) =>
            StripVar(m, a, b, width, width, y, run, len, inset);

        private static void StripVar(MeshData m, Pt a, Pt b, float wa, float wb, float y, float run, float len, float inset = 0.1f)
        {
            // Du bord (reculé de inset vers la route) vers le centre de la chaussée sur la largeur w.
            var a0 = new Vec3(a.X - a.RX * inset, y, a.Z - a.RZ * inset);
            var a1 = new Vec3(a.X - a.RX * (inset + wa), y, a.Z - a.RZ * (inset + wa));
            var b0 = new Vec3(b.X - b.RX * inset, y, b.Z - b.RZ * inset);
            var b1 = new Vec3(b.X - b.RX * (inset + wb), y, b.Z - b.RZ * (inset + wb));
            const float tile = 2f;
            var ia = m.AddVertex(a0, run / tile, 0f);
            var ib = m.AddVertex(b0, (run + len) / tile, 0f);
            var ic = m.AddVertex(b1, (run + len) / tile, wb / tile);
            var id = m.AddVertex(a1, run / tile, wa / tile);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }

        private static float Width(int seed, float side, float d)
        {
            // Bruit de valeur : deux octaves, par pas de 2 m, de 0 à 1,5 m (négatif ramené à 0).
            var i = (int)(d / 2f);
            var n = (Hash(seed, i * 2 + (side > 0 ? 1 : 0), 3) % 100) / 100f;
            var slow = (Hash(seed, i / 6 * 2 + (side > 0 ? 1 : 0), 5) % 100) / 100f;
            return Math.Max(0f, (n * 0.6f + slow * 0.9f) - 0.1f);
        }

        private static void Pothole(MeshData m, float cx, float cz, float r, float rot, float y)
        {
            const int sides = 9;
            var centre = m.AddVertex(new Vec3(cx, y, cz), 0.5f, 0.5f);
            var first = -1;
            var prev = -1;
            for (var k = 0; k <= sides; k++)
            {
                var ang = rot + k * 6.2831853f / sides;
                var rr = r * (0.75f + 0.35f * ((Hash(1, k % sides, (int)(cx * 10f)) % 100) / 100f));
                var v = m.AddVertex(new Vec3(cx + (float)Math.Cos(ang) * rr * 1.25f, y, cz + (float)Math.Sin(ang) * rr), 0.5f, 0.5f);
                if (first < 0) first = v;
                if (prev >= 0) m.AddTriangle(centre, prev, v, new Vec3(0, 1, 0));
                prev = v;
            }
        }

        private static void Patch(MeshData m, float cx, float cz, float w, float l, float rot, float y)
        {
            float c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
            Vec3 P(float u, float v) => new Vec3(cx + c * u - s * v, y, cz + s * u + c * v);
            var ia = m.AddVertex(P(-w / 2, -l / 2), 0f, 0f);
            var ib = m.AddVertex(P(w / 2, -l / 2), w / 2f, 0f);
            var ic = m.AddVertex(P(w / 2, l / 2), w / 2f, l / 2f);
            var id = m.AddVertex(P(-w / 2, l / 2), 0f, l / 2f);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }

        private static int Hash(int seed, int a, int b)
        {
            unchecked
            {
                var h = seed * 73856093 ^ a * 19349663 ^ b * 83492791;
                h ^= h >> 13; h *= 1274126177; h ^= h >> 16;
                return h & 0x7fffffff;
            }
        }
    }
}
