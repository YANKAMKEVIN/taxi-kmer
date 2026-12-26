using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Végétation en cartes à découpe alpha (lot « visible 3 bis ») : houppiers de manguier faits de plusieurs masses
    /// irrégulières, palmiers à palmes retombantes, bananiers, touffes d'herbe, buissons. Chaque carte est un rectangle
    /// (v = 0 en bas, 1 en haut : le vent du shader bouge surtout le haut). Logique pure.
    /// </summary>
    public static class FoliageBuilder
    {
        /// <summary>Carte verticale centrée en (cx, cy, cz), de côté <paramref name="size"/>, tournée de <paramref name="yaw"/> et inclinée.</summary>
        public static void Card(MeshData m, float cx, float cy, float cz, float width, float height, float yaw, float tilt = 0f)
        {
            float c = (float)Math.Cos(yaw), s = (float)Math.Sin(yaw);
            float hw = width / 2f, hh = height / 2f;
            float lean = (float)Math.Sin(tilt) * hh;   // bascule du haut de la carte
            Vec3 P(float u, float v, float lift) => new Vec3(cx + c * u + s * lean * (v > 0 ? 1 : -1), cy + v, cz + s * u - c * lean * (v > 0 ? 1 : -1));
            var ia = m.AddVertex(P(-hw, -hh, 0), 0f, 0f);
            var ib = m.AddVertex(P(hw, -hh, 0), 1f, 0f);
            var ic = m.AddVertex(P(hw, hh, 0), 1f, 1f);
            var id = m.AddVertex(P(-hw, hh, 0), 0f, 1f);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }

        /// <summary>Masse de feuillage : plusieurs cartes croisées dans une sphère aplatie.</summary>
        public static void Mass(MeshData m, float cx, float cy, float cz, float radius, int cards, Random rnd)
        {
            for (var k = 0; k < cards; k++)
            {
                var a = (float)rnd.NextDouble() * 6.2831853f;
                var r = radius * 0.55f * (float)Math.Sqrt(rnd.NextDouble());
                var size = radius * (1.5f + (float)rnd.NextDouble() * 0.7f);
                Card(m, cx + (float)Math.Cos(a) * r, cy + ((float)rnd.NextDouble() - 0.4f) * radius * 0.7f, cz + (float)Math.Sin(a) * r,
                    size, size * 0.9f, (float)rnd.NextDouble() * 3.1416f, ((float)rnd.NextDouble() - 0.5f) * 0.6f);
            }
        }

        /// <summary>Manguier : tronc court qui se divise en trois charpentières, cinq masses de feuillage irrégulières.</summary>
        public static void Mango(MeshSet set, Prop p)
        {
            var s = p.Scale;
            var rnd = new Random((int)(p.X * 31 + p.Z * 17));
            var trunk = set.Get(PropBuilder.Trunk);
            var fork = 2.5f * s;
            PropBuilder.Cylinder(trunk, p.X, 0f, p.Z, p.X, fork, p.Z, 0.34f * s, 0.24f * s, 7);
            var leaf = set[CitySlot.LeafCard];
            for (var k = 0; k < 3; k++)
            {
                var a = k * 2.1f + p.Variant * 0.9f + (float)rnd.NextDouble() * 0.4f;
                float ox = (float)Math.Cos(a) * 1.7f * s, oz = (float)Math.Sin(a) * 1.7f * s;
                var top = (4.0f + (float)rnd.NextDouble() * 0.7f) * s;
                PropBuilder.Cylinder(trunk, p.X, fork, p.Z, p.X + ox, top, p.Z + oz, 0.17f * s, 0.1f * s, 5);
                Mass(leaf, p.X + ox * 1.15f, top + 0.9f * s, p.Z + oz * 1.15f, (1.9f + (float)rnd.NextDouble() * 0.5f) * s, 9, rnd);
            }
            Mass(leaf, p.X, 5.4f * s, p.Z, 2.1f * s, 9, rnd);
            Mass(leaf, p.X + ((float)rnd.NextDouble() - 0.5f) * 2f * s, 3.7f * s, p.Z + ((float)rnd.NextDouble() - 0.5f) * 2f * s, 1.7f * s, 7, rnd);
            ContactShadow(set, p.X, p.Z, 3.2f * s);
        }

        /// <summary>Palmier : stipe courbé, couronne de onze palmes à nervures et folioles qui retombent.</summary>
        public static void Palm(MeshSet set, Prop p)
        {
            var s = p.Scale;
            var h = 7.5f * s;
            float lx = p.DirZ * 0.5f, lz = -p.DirX * 0.5f;
            float x = p.X, z = p.Z, y = 0f;
            for (var i = 1; i <= 3; i++)
            {
                var t = i / 3f;
                float nx = p.X + lx * t * t, nz = p.Z + lz * t * t;
                PropBuilder.Cylinder(set.Get(PropBuilder.Trunk), x, y, z, nx, h * t, nz, 0.17f * s, 0.13f * s, 6);
                x = nx; z = nz; y = h * t;
            }
            var m = set[CitySlot.FrondCard];
            const int n = 11;
            for (var k = 0; k < n; k++)
            {
                var a = k * 6.2831853f / n + p.Variant * 0.37f;
                Frond(m, x, y, z, (float)Math.Cos(a), (float)Math.Sin(a), (4.6f + 0.7f * ((k * 7 + p.Variant) % 3) / 2f) * s, 1.9f * s, 0.8f - 0.12f * (k % 3));
            }
            ContactShadow(set, p.X, p.Z, 1.2f * s);
        }

        /// <summary>Bananier : tronc court et six grandes feuilles larges.</summary>
        public static void Banana(MeshSet set, float x, float z, float scale, int variant)
        {
            var m = set[CitySlot.BananaCard];
            PropBuilder.Cylinder(set.Get(PropBuilder.Trunk), x, 0f, z, x, 1.5f * scale, z, 0.12f * scale, 0.09f * scale, 5);
            for (var k = 0; k < 6; k++)
            {
                var a = k * 1.047f + variant * 0.7f;
                Frond(m, x, 1.4f * scale, z, (float)Math.Cos(a), (float)Math.Sin(a), 2.3f * scale, 0.95f * scale, 0.55f + 0.15f * (k % 2));
            }
            ContactShadow(set, x, z, 1.6f * scale);
        }

        /// <summary>
        /// Feuille longue en deux segments : racine → milieu relevé (<paramref name="arch"/>) → pointe qui retombe. v croît vers
        /// la pointe, l'image (nervure au centre) est posée à plat dans la largeur.
        /// </summary>
        private static void Frond(MeshData m, float x, float y, float z, float dx, float dz, float len, float width, float arch)
        {
            float rx = -dz * width / 2f, rz = dx * width / 2f;
            Vec3 At(float t, float up, float w) => new Vec3(x + dx * len * t + rx * w, y + up, z + dz * len * t + rz * w);
            var rows = new[] { (t: 0f, up: 0f, w: 0.12f, v: 0f), (t: 0.5f, up: arch, w: 1f, v: 0.5f), (t: 1f, up: -arch * 1.4f, w: 0.12f, v: 1f) };
            var idx = new int[rows.Length * 2];
            for (var i = 0; i < rows.Length; i++)
            {
                idx[i * 2] = m.AddVertex(At(rows[i].t, rows[i].up, -rows[i].w), 0f, rows[i].v);
                idx[i * 2 + 1] = m.AddVertex(At(rows[i].t, rows[i].up, rows[i].w), 1f, rows[i].v);
            }
            var up = new Vec3(0, 1, 0);
            for (var i = 0; i < rows.Length - 1; i++)
            {
                m.AddTriangle(idx[i * 2], idx[i * 2 + 1], idx[i * 2 + 3], up);
                m.AddTriangle(idx[i * 2], idx[i * 2 + 3], idx[i * 2 + 2], up);
            }
        }

        /// <summary>Touffe d'herbe : trois cartes croisées.</summary>
        public static void Tuft(MeshSet set, float x, float z, float scale, float yaw)
        {
            var m = set[CitySlot.GrassCard];
            for (var k = 0; k < 3; k++) Card(m, x, 0.26f * scale, z, 0.75f * scale, 0.52f * scale, yaw + k * 1.047f);
        }

        /// <summary>Buisson bas : deux masses de petites feuilles au ras du sol.</summary>
        public static void Bush(MeshSet set, float x, float z, float scale, int seed)
        {
            var rnd = new Random(seed);
            var m = set[CitySlot.LeafCard];
            Mass(m, x, 0.55f * scale, z, 0.8f * scale, 6, rnd);
            Mass(m, x + 0.6f * scale, 0.45f * scale, z + 0.3f * scale, 0.6f * scale, 5, rnd);
        }

        /// <summary>Ombre de contact : disque sombre et doux posé juste au-dessus du sol.</summary>
        public static void ContactShadow(MeshSet set, float x, float z, float radius, float y = 0.045f, float dirX = 0f, float dirZ = 1f, float stretch = 1f)
        {
            var m = set[CitySlot.Shadow];
            var len = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (len < 1e-4f) { dirX = 0f; dirZ = 1f; len = 1f; }
            dirX /= len; dirZ /= len;
            float rx = dirZ * radius, rz = -dirX * radius, fx = dirX * radius * stretch, fz = dirZ * radius * stretch;
            var ia = m.AddVertex(new Vec3(x - rx - fx, y, z - rz - fz), 0f, 0f);
            var ib = m.AddVertex(new Vec3(x + rx - fx, y, z + rz - fz), 1f, 0f);
            var ic = m.AddVertex(new Vec3(x + rx + fx, y, z + rz + fz), 1f, 1f);
            var id = m.AddVertex(new Vec3(x - rx + fx, y, z - rz + fz), 0f, 1f);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }
    }
}
