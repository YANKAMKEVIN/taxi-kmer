using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Habillage du sol le long de l'itinéraire (lot « visible 3 bis ») : touffes d'herbe au dos du trottoir, buissons,
    /// bananiers, plaques d'herbe et taches de terre claire ou sombre qui cassent la nappe de latérite, traces de pneus,
    /// flaques, cailloux et déchets. Déterministe (graine fixe), pas de carrefour, pas devant un bâtiment. Logique pure.
    /// </summary>
    public static class GroundDressing
    {
        public sealed class Options
        {
            /// <summary>Largeur du trottoir depuis le bord du goudron (m).</summary>
            public float SidewalkWidth = 2.6f;
            /// <summary>Densité : 1 = normale ; 0 coupe tout (niveau Bas).</summary>
            public float Density = 1f;
        }

        /// <param name="foliage">Jeu de sous-maillages (cartes, cailloux) du bloc qui contient (x, z).</param>
        /// <param name="decals">Idem pour les décalques à fondu.</param>
        /// <param name="occupied">Vrai si un bâtiment ou un élément du front de rue gêne à (x, z) dans le rayon donné.</param>
        public static void Build(Func<float, float, MeshSet> foliage, Func<float, float, MeshSet> decals, float[] route, RoadEdges edges,
            Func<float, float, bool> nearOtherRoad, Func<float, float, float, bool> occupied, Options o, int seed)
        {
            if (route == null || route.Length < 4 || o.Density <= 0f) return;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var rnd = new Random(seed);
            float R() => (float)rnd.NextDouble();
            var k = 0;
            foreach (var side in new[] { -1f, 1f })
            {
                bool At(float d, float offset, out float x, out float z, out float dx, out float dz)
                {
                    WorldGeometry.SampleAlong(route, cum, d, out var cx, out var cz, out dx, out dz);
                    var e = edges.At(d, side) + offset;
                    x = cx + dz * side * e;
                    z = cz - dx * side * e;
                    return !nearOtherRoad(x, z);
                }
                // Touffes d'herbe au dos du trottoir et dans les creux du caniveau.
                for (var d = 2f + R() * 2f; d < length - 2f; d += (0.9f + R() * 1.6f) / o.Density)
                {
                    if (R() < 0.3f || !At(d, o.SidewalkWidth + 0.08f + R() * 0.3f, out var x, out var z, out _, out _)) continue;
                    FoliageBuilder.Tuft(foliage(x, z), x, z, 1.1f + R() * 0.9f, R() * 3f);
                }
                // Buissons bas et grosses touffes plus loin du trottoir, là où rien ne bâtit.
                for (var d = 6f + R() * 8f; d < length - 4f; d += (9f + R() * 8f) / o.Density)
                {
                    if (!At(d, o.SidewalkWidth + 0.5f + R() * 1.4f, out var x, out var z, out _, out _) || occupied(x, z, 1.6f)) continue;
                    FoliageBuilder.Bush(foliage(x, z), x, z, 0.9f + R() * 0.8f, seed + (k++));
                    for (var t = 0; t < 4; t++) FoliageBuilder.Tuft(foliage(x, z), x + (R() - 0.5f) * 2.2f, z + (R() - 0.5f) * 2.2f, 1f + R() * 0.6f, R() * 3f);
                }
                // Bananiers par bouquets de trois.
                for (var d = 25f + R() * 30f; d < length - 8f; d += (45f + R() * 35f) / o.Density)
                {
                    if (!At(d, o.SidewalkWidth + 2f + R() * 3f, out var x, out var z, out _, out _) || occupied(x, z, 2.8f)) continue;
                    for (var t = 0; t < 3; t++)
                    {
                        float bx = x + (R() - 0.5f) * 2.4f, bz = z + (R() - 0.5f) * 2.4f;
                        FoliageBuilder.Banana(foliage(bx, bz), bx, bz, 0.9f + R() * 0.45f, t + k);
                    }
                }
                // Plaques d'herbe (décalque vert) avec leurs touffes, taches de terre claire ou sombre à grande échelle.
                for (var d = 10f + R() * 10f; d < length - 6f; d += (6f + R() * 6f) / o.Density)
                {
                    var green = R() < 0.3f;
                    var off = o.SidewalkWidth + (green ? 0.6f + R() * 4f : 1.5f + R() * 28f);
                    if (!At(d, off, out var x, out var z, out var dx, out var dz)) continue;
                    var size = green ? 4f + R() * 5f : 10f + R() * 20f;
                    var slot = green ? CitySlot.BlotchGreen : (R() < 0.5f ? CitySlot.BlotchDark : CitySlot.BlotchLight);
                    var y = 0.008f + (k++ % 9) * 0.0015f; // sous les routes (0,03) : elles les recouvrent
                    Patch(decals(x, z)[slot], x, z, size, size * (0.6f + R() * 0.5f), R() * 6.2831853f, y);
                    if (green && !occupied(x, z, 1f))
                        for (var t = 0; t < 5; t++)
                            FoliageBuilder.Tuft(foliage(x, z), x + (R() - 0.5f) * size * 0.8f, z + (R() - 0.5f) * size * 0.6f, 1f + R() * 0.7f, R() * 3f);
                }
                // Herbes sèches éparses sur toute la bande de terre rouge : casse la nappe plate.
                for (var d = 1f; d < length - 1f; d += (2.4f + R() * 2.4f) / o.Density)
                {
                    if (!At(d, o.SidewalkWidth + 0.5f + R() * 22f, out var x, out var z, out _, out _) || occupied(x, z, 0.6f)) continue;
                    FoliageBuilder.Tuft(foliage(x, z), x, z, 0.9f + R() * 1.1f, R() * 3f);
                }
                // Cailloux et déchets au bord, flaques sur le goudron abîmé.
                for (var d = 8f + R() * 10f; d < length - 4f; d += (18f + R() * 14f) / o.Density)
                {
                    if (!At(d, o.SidewalkWidth + 0.2f + R() * 1.6f, out var x, out var z, out var dx, out var dz)) continue;
                    var set = foliage(x, z);
                    for (var t = 0; t < 5; t++)
                    {
                        var s = 0.1f + R() * 0.2f;
                        WorldGeometry.AddBox(set[CitySlot.RoofConcrete], x + (R() - 0.5f) * 1.6f, s * 0.4f, z + (R() - 0.5f) * 1.6f, s, s * 0.8f, s * 1.2f, R() - 0.5f, R() - 0.5f);
                    }
                    if (R() < 0.6f)
                        WorldGeometry.AddBox(set.Get(PropBuilder.Goods), x + (R() - 0.5f), 0.04f, z + (R() - 0.5f), 0.22f, 0.06f, 0.3f, R() - 0.5f, R() - 0.5f);
                }
                for (var d = 20f + R() * 40f; d < length - 8f; d += (60f + R() * 60f) / o.Density)
                {
                    if (!At(d, -0.7f - R() * 0.5f, out var x, out var z, out var dx, out var dz)) continue;
                    Patch(decals(x, z)[CitySlot.Puddle], x, z, 1.9f + R() * 1.2f, 1.1f + R() * 0.6f, (float)Math.Atan2(dz, dx) + 1.57f, 0.1f);
                }
            }
            // Grandes taches de terre claire et sombre, plus nombreuses et plus larges : casse l'aplat de latérite à grande échelle
            // (graine propre, pour ne pas décaler les tirages des autres habillages).
            var big = new Random(seed + 77);
            float B() => (float)big.NextDouble();
            foreach (var side in new[] { -1f, 1f })
                for (var d = 3f; d < length - 3f; d += (3.5f + B() * 3f) / o.Density)
                {
                    WorldGeometry.SampleAlong(route, cum, d, out var cx, out var cz, out var dx, out var dz);
                    var e = edges.At(d, side) + o.SidewalkWidth + 0.6f + B() * 30f;
                    float x = cx + dz * side * e, z = cz - dx * side * e;
                    if (nearOtherRoad(x, z)) continue;
                    var size = 14f + B() * 30f;
                    var slot = B() < 0.5f ? CitySlot.BlotchDark : CitySlot.BlotchLight;
                    Patch(decals(x, z)[slot], x, z, size, size * (0.5f + B() * 0.5f), B() * 6.2831853f, 0.009f + (k++ % 9) * 0.0015f);
                }
            // Traces de pneus : deux ornières sur 16 m, sur une voie, par tronçons de 4 m (la chaussée peut tourner).
            for (var d = 15f + R() * 20f; d < length - 20f; d += (50f + R() * 40f) / o.Density)
            {
                var side = R() < 0.5f ? -1f : 1f;
                var lane = 1.0f + R() * 1.1f;
                var run = 0f;
                for (var s = 0f; s < 16f; s += 4f)
                {
                    WorldGeometry.SampleAlong(route, cum, d + s, out var ax, out var az, out var adx, out var adz);
                    WorldGeometry.SampleAlong(route, cum, d + s + 4f, out var bx, out var bz, out var bdx, out var bdz);
                    if (nearOtherRoad(ax, az)) break;
                    float hw = 0.8f;
                    float a0x = ax + adz * side * lane, a0z = az - adx * side * lane, b0x = bx + bdz * side * lane, b0z = bz - bdx * side * lane;
                    var m = decals(ax, az)[CitySlot.Tyres];
                    var ia = m.AddVertex(new Vec3(a0x - adz * hw, 0.095f, a0z + adx * hw), 0f, run / 4f);
                    var ib = m.AddVertex(new Vec3(a0x + adz * hw, 0.095f, a0z - adx * hw), 1f, run / 4f);
                    var ic = m.AddVertex(new Vec3(b0x + bdz * hw, 0.095f, b0z - bdx * hw), 1f, (run + 1f) / 4f);
                    var id = m.AddVertex(new Vec3(b0x - bdz * hw, 0.095f, b0z + bdx * hw), 0f, (run + 1f) / 4f);
                    var up = new Vec3(0, 1, 0);
                    m.AddTriangle(ia, ib, ic, up);
                    m.AddTriangle(ia, ic, id, up);
                    run += 1f;
                }
            }
        }

        private static void Patch(MeshData m, float cx, float cz, float w, float l, float rot, float y)
        {
            float c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
            Vec3 P(float u, float v) => new Vec3(cx + c * u - s * v, y, cz + s * u + c * v);
            var ia = m.AddVertex(P(-w / 2, -l / 2), 0f, 0f);
            var ib = m.AddVertex(P(w / 2, -l / 2), 1f, 0f);
            var ic = m.AddVertex(P(w / 2, l / 2), 1f, 1f);
            var id = m.AddVertex(P(-w / 2, l / 2), 0f, 1f);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }
    }
}
