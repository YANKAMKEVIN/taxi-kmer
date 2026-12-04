using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Trottoir le long de l'itinéraire, des deux côtés : bordure en béton au bord du goudron, puis une bande dallée jusqu'aux
    /// devantures du front de rue (comme sur la RN1). Interrompu aux carrefours et dans les virages trop serrés. Logique pure.
    /// </summary>
    public static class Sidewalk
    {
        /// <param name="setAt">Jeu de sous-maillages du bloc du monde qui contient le point (x, z).</param>
        public static void Build(Func<float, float, MeshSet> setAt, FrontageConfig c, float[] route, RoadEdges edges, Func<float, float, bool> nearOtherRoad)
        {
            if (route == null || route.Length < 4 || c.sidewalkWidth <= 0f) return;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var step = Math.Max(0.5f, c.sidewalkStep);
            foreach (var side in new[] { -1f, 1f })
            {
                var run = 0f; // longueur cumulée de la bande en cours (coordonnées de texture continues)
                for (var d = 0f; d + step <= length + 1e-3f; d += step)
                {
                    var d1 = Math.Min(length, d + step);
                    var a = Edge(route, cum, edges, d, side, c);
                    var b = Edge(route, cum, edges, d1, side, c);
                    if (!Fits(route, cum, a, edges, d, c) || !Fits(route, cum, b, edges, d1, c) ||
                        nearOtherRoad(a.OutX, a.OutZ) || nearOtherRoad(b.OutX, b.OutZ))
                    {
                        run = 0f;
                        continue;
                    }
                    var len = d1 - d;
                    var set = setAt(a.InX, a.InZ);
                    var curb = set[CitySlot.Median];
                    var paving = set[CitySlot.Sidewalk];
                    // Bordure : face côté route, dessus, puis la dalle du trottoir et sa face arrière.
                    Quad(curb, a.InX, a.InZ, 0f, b.InX, b.InZ, 0f, b.InX, b.InZ, c.curbHeight, a.InX, a.InZ, c.curbHeight, run, len, 0f, c.curbHeight, -side * a.RX, -side * a.RZ);
                    Quad(curb, a.InX, a.InZ, c.curbHeight, b.InX, b.InZ, c.curbHeight, b.CurbX, b.CurbZ, c.curbHeight, a.CurbX, a.CurbZ, c.curbHeight, run, len, 0f, c.curbWidth, 0f, 0f);
                    Quad(paving, a.CurbX, a.CurbZ, c.curbHeight - 0.02f, b.CurbX, b.CurbZ, c.curbHeight - 0.02f, b.OutX, b.OutZ, c.curbHeight - 0.02f,
                        a.OutX, a.OutZ, c.curbHeight - 0.02f, run, len, 0f, c.sidewalkWidth, 0f, 0f);
                    Quad(paving, a.OutX, a.OutZ, c.curbHeight - 0.02f, b.OutX, b.OutZ, c.curbHeight - 0.02f, b.OutX, b.OutZ, 0f, a.OutX, a.OutZ, 0f,
                        run, len, 0f, c.curbHeight, side * a.RX, side * a.RZ);
                    run += len;
                }
            }
        }

        private struct Cut
        {
            public float InX, InZ, CurbX, CurbZ, OutX, OutZ, RX, RZ, Edge;
        }

        private static Cut Edge(float[] route, float[] cum, RoadEdges edges, float along, float side, FrontageConfig c)
        {
            WorldGeometry.SampleAlong(route, cum, along, out var cx, out var cz, out var dx, out var dz);
            float rx = dz, rz = -dx; // droite de l'itinéraire
            var e = edges.At(along, side);
            float Px(float o) => cx + rx * side * o;
            float Pz(float o) => cz + rz * side * o;
            return new Cut
            {
                InX = Px(e), InZ = Pz(e), CurbX = Px(e + c.curbWidth), CurbZ = Pz(e + c.curbWidth),
                OutX = Px(e + c.sidewalkWidth), OutZ = Pz(e + c.sidewalkWidth), RX = rx, RZ = rz, Edge = e,
            };
        }

        /// <summary>Dans un virage serré, le bord extérieur retombe sur la chaussée plus loin : pas de trottoir là.</summary>
        private static bool Fits(float[] route, float[] cum, Cut cut, RoadEdges edges, float along, FrontageConfig c) =>
            !edges.OnRoad(route, cum, cut.OutX, cut.OutZ, -0.5f) && !edges.OnRoad(route, cum, cut.InX, cut.InZ, -0.3f);

        /// <summary>Quadrilatère a b c d (dans l'ordre), coordonnées de texture en mètres / 2 (dalles de 50 cm sur une texture de 2 m).</summary>
        private static void Quad(MeshData m, float ax, float az, float ay, float bx, float bz, float by, float cx, float cz, float cy,
            float dx, float dz, float dy, float u0, float du, float v0, float dv, float nx, float nz)
        {
            const float tile = 2f;
            var ia = m.AddVertex(new Vec3(ax, ay, az), u0 / tile, v0 / tile);
            var ib = m.AddVertex(new Vec3(bx, by, bz), (u0 + du) / tile, v0 / tile);
            var ic = m.AddVertex(new Vec3(cx, cy, cz), (u0 + du) / tile, (v0 + dv) / tile);
            var id = m.AddVertex(new Vec3(dx, dy, dz), u0 / tile, (v0 + dv) / tile);
            var n = nx == 0f && nz == 0f ? new Vec3(0, 1, 0) : new Vec3(nx, 0, nz);
            m.AddTriangle(ia, ib, ic, n);
            m.AddTriangle(ia, ic, id, n);
        }
    }
}
