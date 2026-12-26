using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Marchandises du marché en formes reconnaissables (lot « visible 11 ») : tas de tomates, régimes de plantain, bassines
    /// pleines, sacs de riz ficelés, piles de tissus pliés. Logique pure : chaque forme s'ajoute à un <see cref="MeshSet"/>, dans
    /// des matériaux de couleur propres (<see cref="CitySlot.GoodsRed"/> et suivants). Tout est petit et faceté : lisible à
    /// quelques mètres, léger pour un téléphone.
    /// </summary>
    public static class MarketGoods
    {
        /// <summary>Les sortes de marchandise d'un étal, dans l'ordre où elles se suivent le long de la table.</summary>
        public const int Kinds = 5;

        /// <summary>Marchandise posée sur la table à la position (x, y, z) ; <paramref name="kind"/> de 0 à <see cref="Kinds"/> - 1.</summary>
        public static void OnTable(MeshSet set, int kind, int seed, float x, float y, float z, float dx, float dz)
        {
            switch (((kind % Kinds) + Kinds) % Kinds)
            {
                case 0: TomatoPile(set, seed, x, y, z); break;
                case 1: PlantainBunch(set, seed, x, y, z, dx, dz); break;
                case 2: Basin(set, seed, x, y, z, set[CitySlot.GoodsYellow]); break;   // oignons, citrons
                case 3: Basin(set, seed, x, y, z, set[CitySlot.GoodsRed]); break;      // piments, tomates en bassine
                default: ClothStack(set, seed, x, y, z, dx, dz); break;
            }
        }

        /// <summary>Sac de riz posé au sol : corps renflé, col ficelé, couleur de toile beige.</summary>
        public static void RiceSack(MeshSet set, float x, float z, float dx, float dz, int stack)
        {
            var m = set[CitySlot.GoodsBeige];
            var y = 0f;
            for (var k = 0; k <= stack; k++)
            {
                WorldGeometry.AddBox(m, x, y + 0.2f, z, 0.5f, 0.4f, 0.34f, dx, dz);          // corps
                WorldGeometry.AddBox(m, x, y + 0.2f, z, 0.54f, 0.2f, 0.3f, dx, dz);          // ventre renflé
                WorldGeometry.AddBox(m, x, y + 0.43f, z, 0.2f, 0.08f, 0.16f, dx, dz);        // col ficelé
                y += 0.38f;
            }
        }

        /// <summary>Tas de tomates : une grappe de billes facettées en pyramide, rouges.</summary>
        public static void TomatoPile(MeshSet set, int seed, float x, float y, float z)
        {
            var m = set[CitySlot.GoodsRed];
            var h = Math.Abs(seed);
            for (var layer = 0; layer < 3; layer++)
            {
                var n = layer == 0 ? 6 : layer == 1 ? 4 : 1;
                var radius = layer == 0 ? 0.1f : layer == 1 ? 0.055f : 0f;
                for (var i = 0; i < n; i++)
                {
                    var a = (i + (h % 3) * 0.3f) * 2f * (float)Math.PI / n;
                    var r = n == 1 ? 0f : radius;
                    Ball(m, x + (float)Math.Cos(a) * r, y + 0.06f + layer * 0.075f, z + (float)Math.Sin(a) * r * 0.8f, 0.062f);
                }
            }
        }

        /// <summary>Régime de plantain : tige courbe verte, deux étages de doigts serrés qui pendent et remontent.</summary>
        public static void PlantainBunch(MeshSet set, int seed, float x, float y, float z, float dx, float dz)
        {
            var green = set[CitySlot.GoodsGreen];
            var yellow = set[CitySlot.GoodsYellow];
            float rx = -dz, rz = dx;
            // Tige oblique, de l'arrière vers l'avant de la table.
            PropBuilder.Cylinder(green, x - rx * 0.12f, y + 0.02f, z - rz * 0.12f, x + rx * 0.12f, y + 0.14f, z + rz * 0.12f, 0.025f, 0.02f, 4);
            for (var tier = 0; tier < 2; tier++)
                for (var f = 0; f < 4; f++)
                {
                    var u = -0.1f + f * 0.065f;
                    var v = tier * 0.05f;
                    var body = (f + tier + seed) % 5 == 0 ? yellow : green; // quelques doigts mûrs
                    // Chaque doigt : deux segments qui s'écartent de la tige puis se redressent (arc), pointe noire ignorée.
                    var bx = x + dx * u + rx * (0.0f); var bz = z + dz * u + rz * 0.0f;
                    var mx = bx + dx * 0.03f + rx * (0.06f + v); var mz = bz + dz * 0.03f + rz * (0.06f + v);
                    var tx = bx + dx * 0.05f + rx * (0.12f + v); var tz = bz + dz * 0.05f + rz * (0.12f + v);
                    PropBuilder.Cylinder(body, bx, y + 0.1f, bz, mx, y + 0.07f - tier * 0.02f, mz, 0.018f, 0.024f, 4);
                    PropBuilder.Cylinder(body, mx, y + 0.07f - tier * 0.02f, mz, tx, y + 0.11f, tz, 0.024f, 0.012f, 4);
                }
        }

        /// <summary>Bassine ronde de plastique (orange vif) avec son contenu en dôme.</summary>
        public static void Basin(MeshSet set, int seed, float x, float y, float z, MeshData contents)
        {
            var plastic = set[CitySlot.GoodsOrange];
            PropBuilder.Cylinder(plastic, x, y, z, x, y + 0.12f, z, 0.17f, 0.25f, 10);    // paroi évasée
            PropBuilder.Cylinder(plastic, x, y + 0.11f, z, x, y + 0.125f, z, 0.255f, 0.255f, 10); // rebord
            // Contenu : dôme de billes (bassine pleine à ras bord, qui déborde un peu au milieu).
            for (var i = 0; i < 7; i++)
            {
                var a = i * 2f * (float)Math.PI / 6f;
                var r = i == 6 ? 0f : 0.13f;
                Ball(contents, x + (float)Math.Cos(a) * r, y + (i == 6 ? 0.2f : 0.15f), z + (float)Math.Sin(a) * r, i == 6 ? 0.08f : 0.07f);
            }
        }

        /// <summary>Pile de tissus pliés : quatre épaisseurs de couleurs vives qui se décalent un peu.</summary>
        public static void ClothStack(MeshSet set, int seed, float x, float y, float z, float dx, float dz)
        {
            for (var k = 0; k < 4; k++)
            {
                var m = set.Get(PropBuilder.Umbrella0 + (Math.Abs(seed) + k) % 3);
                var wobble = ((k * 7 + Math.Abs(seed)) % 5 - 2) * 0.012f;
                WorldGeometry.AddBox(m, x - dz * wobble, y + 0.03f + k * 0.055f, z + dx * wobble, 0.42f, 0.05f, 0.3f, dx, dz);
            }
        }

        /// <summary>Bille facettée (6 pans, 3 anneaux) : un fruit ou un oignon, sans chercher plus fin.</summary>
        public static void Ball(MeshData m, float cx, float cy, float cz, float r)
        {
            const int sides = 6;
            var low = m.AddVertex(new Vec3(cx, cy - r, cz), 0.5f, 0f);
            var rings = new int[3 * sides];
            for (var ring = 0; ring < 3; ring++)
            {
                var lat = (-0.5f + ring * 0.5f) * 1.1f;             // -0,55 ; 0 ; +0,55 rad
                var rr = r * (float)Math.Cos(lat);
                var yy = cy + r * (float)Math.Sin(lat);
                for (var i = 0; i < sides; i++)
                {
                    var a = i * 2f * (float)Math.PI / sides;
                    rings[ring * sides + i] = m.AddVertex(new Vec3(cx + (float)Math.Cos(a) * rr, yy, cz + (float)Math.Sin(a) * rr), i / (float)sides, 0.2f + ring * 0.3f);
                }
            }
            var high = m.AddVertex(new Vec3(cx, cy + r, cz), 0.5f, 1f);
            var centre = new Vec3(cx, cy, cz);
            void Tri(int a, int b, int c)
            {
                var va = m.Vertices[a]; var vb = m.Vertices[b]; var vc = m.Vertices[c];
                var mid = new Vec3((va.X + vb.X + vc.X) / 3f, (va.Y + vb.Y + vc.Y) / 3f, (va.Z + vb.Z + vc.Z) / 3f);
                m.AddTriangle(a, b, c, mid - centre);
            }
            for (var i = 0; i < sides; i++)
            {
                var j = (i + 1) % sides;
                Tri(low, rings[i], rings[j]);
                for (var ring = 0; ring < 2; ring++)
                {
                    int a = rings[ring * sides + i], b = rings[ring * sides + j], c = rings[(ring + 1) * sides + j], d = rings[(ring + 1) * sides + i];
                    Tri(a, b, c); Tri(a, c, d);
                }
                Tri(rings[2 * sides + i], rings[2 * sides + j], high);
            }
        }
    }
}
