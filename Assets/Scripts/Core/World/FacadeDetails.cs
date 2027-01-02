using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Reliefs collés aux murs d'un bâtiment (lot « visible 3 ») : soubassement, cordons d'étage, appuis et linteaux de
    /// fenêtres, balcons à garde-corps, auvents de boutique, corniches et débords de toit. Chaque relief est un petit pavé
    /// sans face arrière : il donne des ombres et des arêtes là où les murs étaient lisses. Logique pure.
    /// </summary>
    public static class FacadeDetails
    {
        /// <summary>
        /// Pavé posé sur le mur (a → b, direction unitaire d, normale extérieure n) : de <paramref name="from"/> sur
        /// <paramref name="width"/> m le long du mur, de y0 à y1, sur <paramref name="depth"/> m vers l'extérieur
        /// (à partir de <paramref name="start"/> m du mur). Sans face contre le mur ni dessous (sauf <paramref name="under"/>).
        /// </summary>
        public static void Slab(MeshData m, float ax, float az, float dx, float dz, float from, float width, float y0, float y1,
            float nx, float nz, float depth, float start = 0f, bool under = false)
        {
            if (width <= 0f || y1 <= y0 || depth <= start) return;
            float x0 = ax + dx * from, z0 = az + dz * from, x1 = ax + dx * (from + width), z1 = az + dz * (from + width);
            float fx0 = x0 + nx * depth, fz0 = z0 + nz * depth, fx1 = x1 + nx * depth, fz1 = z1 + nz * depth;
            float sx0 = x0 + nx * start, sz0 = z0 + nz * start, sx1 = x1 + nx * start, sz1 = z1 + nz * start;
            const float tile = 3f;
            var u0 = from / tile;
            var u1 = (from + width) / tile;
            var facing = new Vec3(nx, 0, nz);
            // Face avant.
            Quad(m, new Vec3(fx0, y0, fz0), new Vec3(fx1, y0, fz1), new Vec3(fx1, y1, fz1), new Vec3(fx0, y1, fz0), u0, u1, y0 / tile, y1 / tile, facing);
            // Dessus.
            var dtop = (depth - start) / tile;
            Quad(m, new Vec3(sx0, y1, sz0), new Vec3(sx1, y1, sz1), new Vec3(fx1, y1, fz1), new Vec3(fx0, y1, fz0), u0, u1, 0f, dtop, new Vec3(0, 1, 0));
            if (under)
                Quad(m, new Vec3(sx0, y0, sz0), new Vec3(sx1, y0, sz1), new Vec3(fx1, y0, fz1), new Vec3(fx0, y0, fz0), u0, u1, 0f, dtop, new Vec3(0, -1, 0));
            // Flancs.
            var left = new Vec3(-dx, 0, -dz);
            var right = new Vec3(dx, 0, dz);
            Quad(m, new Vec3(sx0, y0, sz0), new Vec3(fx0, y0, fz0), new Vec3(fx0, y1, fz0), new Vec3(sx0, y1, sz0), 0f, dtop, y0 / tile, y1 / tile, left);
            Quad(m, new Vec3(sx1, y0, sz1), new Vec3(fx1, y0, fz1), new Vec3(fx1, y1, fz1), new Vec3(sx1, y1, sz1), 0f, dtop, y0 / tile, y1 / tile, right);
        }

        private static void Quad(MeshData m, Vec3 a, Vec3 b, Vec3 c, Vec3 d, float u0, float u1, float v0, float v1, Vec3 facing)
        {
            var ia = m.AddVertex(a, u0, v0);
            var ib = m.AddVertex(b, u1, v0);
            var ic = m.AddVertex(c, u1, v1);
            var id = m.AddVertex(d, u0, v1);
            m.AddTriangle(ia, ib, ic, facing);
            m.AddTriangle(ia, ic, id, facing);
        }

        /// <summary>Bas de mur sali de terre rouge : bandeau à fondu (opaque au pied, transparent à 1,4 m) devant le mur.</summary>
        public static void Grime(MeshSet set, float ax, float az, float dx, float dz, float len, float nx, float nz, float offset)
        {
            var m = set[CitySlot.Grime];
            float x0 = ax + nx * offset, z0 = az + nz * offset, x1 = ax + dx * len + nx * offset, z1 = az + dz * len + nz * offset;
            Quad(m, new Vec3(x0, 0f, z0), new Vec3(x1, 0f, z1), new Vec3(x1, 1.4f, z1), new Vec3(x0, 1.4f, z0), 0f, 1f, 1f, 0f, new Vec3(nx, 0, nz));
        }

        /// <summary>Ombre de contact au pied d'un mur : bande sombre sur le sol, qui ancre le bâtiment (occlusion au contact).</summary>
        public static void FootShadow(MeshSet set, float ax, float az, float dx, float dz, float len, float nx, float nz)
        {
            var m = set[CitySlot.Shadow];
            const float reach = 1.4f, y = 0.16f; // au-dessus du trottoir (0,13 m)
            float x0 = ax - dx * 0.3f, z0 = az - dz * 0.3f, x1 = ax + dx * (len + 0.3f), z1 = az + dz * (len + 0.3f);
            Quad(m, new Vec3(x0 - nx * 0.2f, y, z0 - nz * 0.2f), new Vec3(x1 - nx * 0.2f, y, z1 - nz * 0.2f),
                new Vec3(x1 + nx * reach, y, z1 + nz * reach), new Vec3(x0 + nx * reach, y, z0 + nz * reach), 0f, 1f, 0f, 1f, new Vec3(0, 1, 0));
        }

        /// <summary>Coulure sale sous une fenêtre : traînée sombre qui descend du rebord (décalque tache).</summary>
        public static void Streak(MeshSet set, float ax, float az, float dx, float dz, float center, float sillY, float nx, float nz, float len)
        {
            var m = set[CitySlot.BlotchDark];
            const float off = 0.2f;
            // Trois traînées superposées (large, moyenne, fine) : la teinte se cumule au centre, la coulure se lit de loin.
            foreach (var half in new[] { 0.5f, 0.32f, 0.17f })
            {
                float x0 = ax + dx * (center - half), z0 = az + dz * (center - half), x1 = ax + dx * (center + half), z1 = az + dz * (center + half);
                Quad(m, new Vec3(x0 + nx * off, sillY - len, z0 + nz * off), new Vec3(x1 + nx * off, sillY - len, z1 + nz * off),
                    new Vec3(x1 + nx * off, sillY + 0.05f, z1 + nz * off), new Vec3(x0 + nx * off, sillY + 0.05f, z0 + nz * off), 0f, 1f, 0f, 1f, new Vec3(nx, 0, nz));
            }
        }

        /// <summary>Linge qui sèche sur un balcon : cinq pièces de couleurs accrochées au garde-corps.</summary>
        public static void Laundry(MeshSet set, float ax, float az, float dx, float dz, float center, float y, float nx, float nz, int seed)
        {
            const float depth = 1.25f;
            for (var k = 0; k < 5; k++)
            {
                var m = set.Get(PropBuilder.Umbrella0 + Math.Abs(seed + k) % 3);
                var h = 0.5f + (Math.Abs(seed + k * 3) % 4) * 0.12f;
                Slab(m, ax, az, dx, dz, center - 0.8f + k * 0.34f, 0.28f, y + 0.95f - h, y + 0.95f, nx, nz, depth + 0.04f, depth + 0.02f, true);
            }
        }

        /// <summary>Chaînage d'angle : deux pilastres de béton aux bouts du mur, qui cassent l'arête vive du bâtiment.</summary>
        public static void Quoins(MeshSet set, float ax, float az, float dx, float dz, float len, float top, float nx, float nz)
        {
            var m = set[CitySlot.RoofConcrete];
            Slab(m, ax, az, dx, dz, 0f, 0.32f, 0f, top, nx, nz, 0.08f);
            Slab(m, ax, az, dx, dz, len - 0.32f, 0.32f, 0f, top, nx, nz, 0.08f);
        }

        /// <summary>Soubassement : bande de béton qui déborde en pied de mur.</summary>
        public static void Plinth(MeshSet set, float ax, float az, float dx, float dz, float len, float nx, float nz) =>
            Slab(set[CitySlot.RoofConcrete], ax, az, dx, dz, 0f, len, 0f, 0.8f, nx, nz, 0.1f);

        /// <summary>Cordon d'étage : fine saillie à la hauteur du plancher du niveau <paramref name="y"/>.</summary>
        public static void Cordon(MeshSet set, float ax, float az, float dx, float dz, float len, float y, float nx, float nz) =>
            Slab(set[CitySlot.RoofConcrete], ax, az, dx, dz, 0f, len, y - 0.2f, y + 0.12f, nx, nz, 0.3f, 0f, true); // dalle d'étage débordante

        /// <summary>Appui et linteau d'une fenêtre dont le bord gauche est à <paramref name="from"/> et la largeur <paramref name="width"/>.</summary>
        public static void WindowFrame(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float sillY, float topY,
            float nx, float nz)
        {
            var m = set[CitySlot.RoofConcrete];
            Slab(m, ax, az, dx, dz, from - 0.1f, width + 0.2f, sillY - 0.1f, sillY, nx, nz, 0.14f, 0f, true);
            Slab(m, ax, az, dx, dz, from - 0.08f, width + 0.16f, topY, topY + 0.1f, nx, nz, 0.1f);
        }

        /// <summary>
        /// Embrasure : montants et traverses saillants autour d'une fenêtre, qui donnent l'impression d'une ouverture en creux
        /// (ombre portée sur le crépi, arête nette) au lieu d'une image collée sur un mur plat.
        /// </summary>
        public static void Reveal(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float y0, float y1,
            float nx, float nz)
        {
            var m = set[CitySlot.RoofConcrete];
            const float jamb = 0.07f;
            Slab(m, ax, az, dx, dz, from - jamb, jamb, y0, y1, nx, nz, 0.1f);
            Slab(m, ax, az, dx, dz, from + width, jamb, y0, y1, nx, nz, 0.1f);
        }

        /// <summary>Grille de protection en fer devant une fenêtre ou une porte du rez-de-chaussée : cadre et barreaux verticaux.</summary>
        public static void Grille(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float y0, float y1,
            float nx, float nz)
        {
            var m = set[CitySlot.Lamp];
            const float depth = 0.14f;
            Slab(m, ax, az, dx, dz, from, width, y1 - 0.04f, y1, nx, nz, depth, 0.06f, true);
            Slab(m, ax, az, dx, dz, from, width, y0, y0 + 0.04f, nx, nz, depth, 0.06f, true);
            var bars = Math.Max(2, (int)(width / 0.18f));
            for (var i = 0; i <= bars; i++)
                Slab(m, ax, az, dx, dz, from + (width - 0.03f) * i / bars, 0.03f, y0, y1, nx, nz, depth, 0.1f);
        }

        /// <summary>Volet de bois à demi ouvert sur un côté de la fenêtre (pris dans le matériau de rive).</summary>
        public static void Shutter(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float y0, float y1,
            float nx, float nz, bool left)
        {
            var m = set.Get(PropBuilder.Stall);
            var w = width * 0.5f;
            Slab(m, ax, az, dx, dz, left ? from - w * 0.8f : from + width - w * 0.2f, w, y0, y1, nx, nz, 0.12f, 0f, true);
        }

        /// <summary>Climatiseur en caisson sous une fenêtre : boîtier clair et grille sombre, avec une goutte de rouille dessous.</summary>
        public static void AirCon(MeshSet set, float ax, float az, float dx, float dz, float center, float y,
            float nx, float nz)
        {
            Slab(set[CitySlot.RoofConcrete], ax, az, dx, dz, center - 0.4f, 0.8f, y, y + 0.5f, nx, nz, 0.36f, 0f, true);
            Slab(set[CitySlot.Lamp], ax, az, dx, dz, center - 0.3f, 0.6f, y + 0.08f, y + 0.4f, nx, nz, 0.37f, 0.35f);
        }

        /// <summary>Antenne parabolique sur un bras fixé au mur : bras, disque incliné (pavé fin) et tête de réception.</summary>
        public static void Dish(MeshSet set, float ax, float az, float dx, float dz, float center, float y, float nx, float nz)
        {
            var m = set[CitySlot.RoofConcrete];
            Slab(set[CitySlot.Lamp], ax, az, dx, dz, center - 0.03f, 0.06f, y, y + 0.1f, nx, nz, 0.5f);
            Slab(m, ax, az, dx, dz, center - 0.32f, 0.64f, y + 0.1f, y + 0.72f, nx, nz, 0.62f, 0.5f);
            Slab(set[CitySlot.Lamp], ax, az, dx, dz, center - 0.02f, 0.04f, y + 0.4f, y + 0.46f, nx, nz, 0.95f, 0.62f);
        }

        /// <summary>Marche et encadrement de porte : perron de béton et deux pilastres.</summary>
        public static void DoorSurround(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float y, float top,
            float nx, float nz)
        {
            var m = set[CitySlot.RoofConcrete];
            Slab(m, ax, az, dx, dz, from - 0.3f, width + 0.6f, y, y + 0.16f, nx, nz, 0.55f, 0f, true);
            Slab(m, ax, az, dx, dz, from - 0.14f, 0.14f, y + 0.16f, top, nx, nz, 0.12f);
            Slab(m, ax, az, dx, dz, from + width, 0.14f, y + 0.16f, top, nx, nz, 0.12f);
        }

        /// <summary>
        /// Balcon d'étage : dalle (dans <paramref name="set"/>, visible de loin), garde-corps ajouré devant et aux deux bouts
        /// (dans <paramref name="fine"/>, dessiné de près seulement).
        /// </summary>
        public static void Balcony(MeshSet set, MeshSet fine, float ax, float az, float dx, float dz, float center, float width, float y,
            float nx, float nz)
        {
            const float depth = 1.25f;
            var from = center - width / 2f;
            Slab(set[CitySlot.RoofConcrete], ax, az, dx, dz, from, width, y - 0.16f, y, nx, nz, depth, 0f, true);
            // Garde-corps ajouré : main courante et lisse basse en béton clair, barreaux fins en métal sombre.
            var bar = fine[CitySlot.Lamp];
            var cap = fine[CitySlot.RoofConcrete];
            Slab(cap, ax, az, dx, dz, from, width, y + 0.9f, y + 0.97f, nx, nz, depth, depth - 0.1f, true);
            Slab(cap, ax, az, dx, dz, from, width, y, y + 0.12f, nx, nz, depth, depth - 0.08f, true);
            for (var b = 0.05f; b < width - 0.05f; b += 0.2f)
                Slab(bar, ax, az, dx, dz, from + b, 0.035f, y + 0.12f, y + 0.9f, nx, nz, depth - 0.02f, depth - 0.05f, true);
            Slab(cap, ax, az, dx, dz, from, 0.08f, y, y + 0.97f, nx, nz, depth, depth - 0.1f, true);
            Slab(cap, ax, az, dx, dz, from + width - 0.08f, 0.08f, y, y + 0.97f, nx, nz, depth, depth - 0.1f, true);
            // Côtés pleins bas, pour fermer la dalle sur les flancs.
            Slab(cap, ax, az, dx, dz, from, 0.05f, y, y + 0.97f, nx, nz, depth - 0.1f, 0f, true);
            Slab(cap, ax, az, dx, dz, from + width - 0.05f, 0.05f, y, y + 0.97f, nx, nz, depth - 0.1f, 0f, true);
        }

        /// <summary>Auvent incliné au-dessus d'une devanture, de couleur variable (emplacements Umbrella0-2).</summary>
        public static void Awning(MeshSet set, float ax, float az, float dx, float dz, float from, float width, float yTop, int colour,
            float nx, float nz)
        {
            var m = set.Get(PropBuilder.Umbrella0 + ((colour % 3) + 3) % 3);
            const float depth = 1.7f;
            const float drop = 0.55f;
            float x0 = ax + dx * from, z0 = az + dz * from, x1 = ax + dx * (from + width), z1 = az + dz * (from + width);
            var top0 = new Vec3(x0, yTop, z0);
            var top1 = new Vec3(x1, yTop, z1);
            var low0 = new Vec3(x0 + nx * depth, yTop - drop, z0 + nz * depth);
            var low1 = new Vec3(x1 + nx * depth, yTop - drop, z1 + nz * depth);
            var up = new Vec3(nx * 0.4f, 1f, nz * 0.4f);
            var down = new Vec3(-nx * 0.4f, -1f, -nz * 0.4f);
            var w = width / 3f;
            Quad(m, top0, top1, low1, low0, 0f, w, 0f, 0.4f, up);
            Quad(m, top0, top1, low1, low0, 0f, w, 0f, 0.4f, down);
            // Volant tombant devant.
            Quad(m, low0, low1, new Vec3(low1.X, yTop - drop - 0.2f, low1.Z), new Vec3(low0.X, yTop - drop - 0.2f, low0.Z), 0f, w, 0f, 0.2f,
                new Vec3(nx, 0, nz));
        }

        /// <summary>Débord de toit à deux pans : planche de rive sur le tour et faîtière.</summary>
        public static void Fascia(MeshData m, Vec3 a, Vec3 b, float drop)
        {
            var nx = b.Z - a.Z;
            var nz = a.X - b.X;
            var facing = new Vec3(nx, 0, nz);
            Quad(m, new Vec3(a.X, a.Y - drop, a.Z), new Vec3(b.X, b.Y - drop, b.Z), b, a, 0f, (float)Math.Sqrt(nx * nx + nz * nz) / 3f, 0f, 0.1f, facing);
            Quad(m, new Vec3(a.X, a.Y - drop, a.Z), new Vec3(b.X, b.Y - drop, b.Z), b, a, 0f, (float)Math.Sqrt(nx * nx + nz * nz) / 3f, 0f, 0.1f,
                new Vec3(-nx, 0, -nz));
        }

        /// <summary>Citerne d'eau en terrasse (pavé sur trois pieds courts), repère des toits de la ville.</summary>
        public static void WaterTank(MeshSet set, float cx, float cz, float y)
        {
            WorldGeometry.AddBox(set[CitySlot.Lamp], cx, y + 0.35f, cz, 0.12f, 0.7f, 1.0f, 1f, 0f);
            WorldGeometry.AddBox(set[CitySlot.Lamp], cx, y + 1.25f, cz, 1.3f, 1.1f, 1.3f, 1f, 0f);
            WorldGeometry.AddBox(set[CitySlot.RoofConcrete], cx, y + 1.85f, cz, 1.4f, 0.1f, 1.4f, 1f, 0f);
        }
    }
}
