using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Maillages du mobilier de rue (<see cref="StreetFurniture"/>) dans les emplacements du monde habillé : étal bâché sur
    /// quatre perches (marchandise, caisses), parasol, billboard sur deux poteaux (enseigne de l'atlas, deux faces),
    /// panneau de signalisation, abribus en tôle, kiosque. Repère local : u le long de la façade, w vers l'avant.
    /// </summary>
    public static class StreetFurnitureBuilder
    {
        public static void Build(MeshSet set, FurnitureItem f)
        {
            switch (f.Kind)
            {
                case FurnitureKind.TarpStall: TarpStall(set, f); break;
                case FurnitureKind.Parasol:
                    PropBuilder.Build(set, new Prop { Kind = PropKind.Stall, X = f.X, Z = f.Z, DirX = f.DirX, DirZ = f.DirZ, Scale = 1f, Variant = f.Variant % 3 }, new RoadsideConfig());
                    break;
                case FurnitureKind.Billboard: Billboard(set, f); break;
                case FurnitureKind.RoadSign: RoadSign(set, f); break;
                case FurnitureKind.Shelter: Shelter(set, f); break;
                case FurnitureKind.Kiosk:
                    // Le kiosque de Frontage a sa face avant en (X, Z) et s'étend vers l'arrière : on décale du demi-profondeur.
                    Frontage.Build(set, new FrontageItem
                    {
                        Kind = FrontageKind.Kiosk, X = f.X + f.NormalX * 1.2f, Z = f.Z + f.NormalZ * 1.2f, DirX = f.DirX, DirZ = f.DirZ,
                        NormalX = f.NormalX, NormalZ = f.NormalZ, Width = 2.6f, Variant = f.Variant,
                    });
                    break;
            }
        }

        /// <summary>
        /// Sol d'un lieu de marché (décalques, posés sous les routes) : terre foncée et piétinée sous chaque étal, flaque devant
        /// une fois sur trois, rigole sombre le long de la rangée, dalle de ciment devant kiosques et abris.
        /// </summary>
        public static void BuildGround(MeshSet decals, FurnitureItem f)
        {
            var y = 0.012f + (f.Variant % 5) * 0.0012f;
            // Ombre de contact sous chaque élément : le pied sombre qui l'ancre au sol.
            var (ox, oz) = At(f, 0f, 0.2f);
            switch (f.Kind)
            {
                case FurnitureKind.TarpStall: Patch(decals[CitySlot.Shadow], ox, oz, 3.6f, 3.0f, f, y + 0.002f); Patch(decals[CitySlot.Shadow], ox, oz, 2.4f, 2.0f, f, y + 0.0025f); break;
                case FurnitureKind.Kiosk: Patch(decals[CitySlot.Shadow], ox, oz, 4.4f, 4.4f, f, y + 0.002f); Patch(decals[CitySlot.Shadow], ox, oz, 3.2f, 3.2f, f, y + 0.0025f); break;
                case FurnitureKind.Shelter: Patch(decals[CitySlot.Shadow], ox, oz, 4.2f, 3.2f, f, y + 0.002f); break;
                case FurnitureKind.Parasol: Patch(decals[CitySlot.Shadow], f.X, f.Z, 3.2f, 3.2f, f, y + 0.002f); break;
                case FurnitureKind.Billboard: case FurnitureKind.RoadSign: Patch(decals[CitySlot.Shadow], f.X, f.Z, 1.6f, 1.6f, f, y + 0.002f); break;
            }
            switch (f.Kind)
            {
                case FurnitureKind.TarpStall:
                {
                    var (bx, bz) = At(f, 0f, 0.5f);
                    Patch(decals[CitySlot.BlotchDark], bx, bz, 3.8f + (f.Variant % 3) * 0.4f, 3.2f, f, y);
                    var (gx, gz) = At(f, 0f, -1.1f);
                    Patch(decals[CitySlot.BlotchDark], gx, gz, 4.6f, 0.45f, f, y + 0.0005f); // rigole devant la rangée
                    if (f.Variant % 3 == 0)
                    {
                        var (px, pz) = At(f, 0.4f, 1.9f);
                        Patch(decals[CitySlot.Puddle], px, pz, 1.7f + (f.Variant % 4) * 0.2f, 1.0f, f, y + 0.001f);
                    }
                    break;
                }
                case FurnitureKind.Kiosk:
                case FurnitureKind.Shelter:
                {
                    var (sx, sz) = At(f, 0f, 0.4f);
                    WorldGeometry.AddBox(decals[CitySlot.RoofConcrete], sx, 0.025f, sz, 3.4f, 0.05f, 2.6f, f.DirX, f.DirZ);
                    break;
                }
            }
        }

        private static void Patch(MeshData m, float cx, float cz, float w, float l, FurnitureItem f, float y)
        {
            Vec3 P(float u, float v) => new Vec3(cx + f.DirX * u + f.NormalX * v, y, cz + f.DirZ * u + f.NormalZ * v);
            var ia = m.AddVertex(P(-w / 2, -l / 2), 0f, 0f);
            var ib = m.AddVertex(P(w / 2, -l / 2), 1f, 0f);
            var ic = m.AddVertex(P(w / 2, l / 2), 1f, 1f);
            var id = m.AddVertex(P(-w / 2, l / 2), 0f, 1f);
            var up = new Vec3(0, 1, 0);
            m.AddTriangle(ia, ib, ic, up);
            m.AddTriangle(ia, ic, id, up);
        }

        private static (float x, float z) At(FurnitureItem f, float u, float w) => (f.X + f.DirX * u + f.NormalX * w, f.Z + f.DirZ * u + f.NormalZ * w);

        private static void Post(MeshData m, FurnitureItem f, float u, float w, float h, float thick = 0.07f)
        {
            var (x, z) = At(f, u, w);
            WorldGeometry.AddBox(m, x, h / 2f, z, thick, h, thick, f.DirX, f.DirZ);
        }

        /// <summary>Un étal sur trois tient un grill (soya, poisson braisé) : fût de braises posé à côté de la table.</summary>
        public static bool HasGrill(FurnitureItem f) => f.Kind == FurnitureKind.TarpStall && f.Variant % 3 == 1;

        /// <summary>Position au sol du fût de braises d'un étal à grill (la fumée s'élève de là).</summary>
        public static (float x, float z) GrillSpot(FurnitureItem f) => At(f, f.Variant % 2 == 0 ? -1.3f : 1.3f, 0.75f);

        private static void TarpStall(MeshSet set, FurnitureItem f)
        {
            if (HasGrill(f))
            {
                var (gx, gz) = GrillSpot(f);
                WorldGeometry.AddBox(set[CitySlot.RoofTin], gx, 0.25f, gz, 0.6f, 0.5f, 0.45f, f.DirX, f.DirZ);          // fût de tôle
                WorldGeometry.AddBox(set[CitySlot.RoofRust], gx, 0.53f, gz, 0.5f, 0.05f, 0.36f, f.DirX, f.DirZ);   // braises (orange)
                WorldGeometry.AddBox(set[CitySlot.Lamp], gx, 0.62f, gz, 0.5f, 0.02f, 0.06f, f.DirX, f.DirZ);           // brochettes
            }
            var wood = set.Get(PropBuilder.Stall);
            // Table et ses pieds, caisses dessous.
            var (tx, tz) = At(f, 0f, 0.15f);
            WorldGeometry.AddBox(wood, tx, 0.8f, tz, 0.95f, 0.07f, 2.1f, f.DirX, f.DirZ);
            foreach (var su in new[] { -0.95f, 0.95f })
                foreach (var sw in new[] { -0.3f, 0.6f })
                {
                    var (lx, lz) = At(f, su, sw);
                    WorldGeometry.AddBox(wood, lx, 0.38f, lz, 0.06f, 0.76f, 0.06f, f.DirX, f.DirZ);
                }
            // Sacs et caisses empilés à côté de l'étal, sur le sol.
            var side = f.Variant % 2 == 0 ? 1.35f : -1.35f;
            var (sx, sz) = At(f, side, 0.1f);
            MarketGoods.RiceSack(set, sx, sz, f.DirX, f.DirZ, 1);            // deux sacs de riz l'un sur l'autre
            var (sx2, sz2) = At(f, side + 0.14f, 0.52f);
            MarketGoods.RiceSack(set, sx2, sz2, f.DirX, f.DirZ, 0);
            var (cx, cz) = At(f, -0.5f + (f.Variant % 3) * 0.5f, 0.1f);
            WorldGeometry.AddBox(wood, cx, 0.22f, cz, 0.5f, 0.4f, 0.6f, f.DirX, f.DirZ);
            // Marchandise : tas serrés de hauteurs variées, sur toute la table.
            for (var k = 0; k < 5; k++)
            {
                var (gx, gz) = At(f, -0.84f + k * 0.42f, 0.18f + ((k + f.Variant) % 2) * 0.1f);
                var kind = k % 2 == 0 ? f.Variant % MarketGoods.Kinds : (f.Variant + 2) % MarketGoods.Kinds; // chaque étal a sa spécialité
                MarketGoods.OnTable(set, kind, f.Variant * 7 + k, gx, 0.835f, gz, f.DirX, f.DirZ);
            }
            // Quatre perches : l'arrière plus haut que l'avant, la bâche penche vers les clients.
            const float hb = 2.65f, hf = 2.05f;
            Post(wood, f, -1.15f, -0.85f, hb); Post(wood, f, 1.15f, -0.85f, hb);
            Post(wood, f, -1.15f, 1.0f, hf); Post(wood, f, 1.15f, 1.0f, hf);
            // Bâche : bande de rectangles qui ondulent, double face, couleur d'un des trois parasols (la variante > 2 : tôle).
            var tarp = f.Variant >= 3 ? set.Get((int)CitySlot.RoofTin) : set.Get(PropBuilder.Umbrella0 + f.Variant % 3);
            const int cols = 5;
            for (var i = 0; i < cols; i++)
            {
                float u0 = -1.35f + 2.7f * i / cols, u1 = -1.35f + 2.7f * (i + 1) / cols;
                var sag0 = 0.05f * (float)Math.Sin(i * 2.1f + f.Variant); var sag1 = 0.05f * (float)Math.Sin((i + 1) * 2.1f + f.Variant);
                var (bx0, bz0) = At(f, u0, -1.0f); var (bx1, bz1) = At(f, u1, -1.0f);
                var (fx0, fz0) = At(f, u0, 1.35f); var (fx1, fz1) = At(f, u1, 1.35f);
                var a = new Vec3(bx0, hb + 0.05f + sag0, bz0); var b = new Vec3(bx1, hb + 0.05f + sag1, bz1);
                var c1 = new Vec3(fx1, hf - 0.02f + sag1, fz1); var d1 = new Vec3(fx0, hf - 0.02f + sag0, fz0);
                foreach (var up in new[] { 1f, -1f })
                {
                    var ia = tarp.AddVertex(a, 0f, 1f); var ib = tarp.AddVertex(b, 1f, 1f);
                    var ic = tarp.AddVertex(c1, 1f, 0f); var id = tarp.AddVertex(d1, 0f, 0f);
                    tarp.AddTriangle(ia, ib, ic, new Vec3(0f, up, 0f));
                    tarp.AddTriangle(ia, ic, id, new Vec3(0f, up, 0f));
                }
            }
        }

        private static void Billboard(MeshSet set, FurnitureItem f)
        {
            var pole = set.Get(PropBuilder.Pole);
            var hw = f.Width / 2f;
            foreach (var u in new[] { -hw + 0.4f, hw - 0.4f }) Post(pole, f, u, 0f, 4.2f, 0.2f);
            // Caisson (dos et cadre) et deux faces d'enseigne tirées de l'atlas.
            var (bx, bz) = At(f, 0f, 0f);
            WorldGeometry.AddBox(pole, bx, 3.5f, bz, 0.16f, 1.2f, f.Width, f.DirX, f.DirZ);
            var signs = set[CitySlot.Signs];
            var (lx, lz) = At(f, -hw, 0.09f);
            FacadeBuilder.AtlasQuad(signs, lx, lz, f.DirX, f.DirZ, 0.05f, f.Width - 0.1f, 2.96f, 4.04f, f.NormalX, f.NormalZ, f.Variant % 16, 2, 8);
            var (rx, rz) = At(f, hw, -0.09f);
            FacadeBuilder.AtlasQuad(signs, rx, rz, -f.DirX, -f.DirZ, 0.05f, f.Width - 0.1f, 2.96f, 4.04f, -f.NormalX, -f.NormalZ, (f.Variant + 5) % 16, 2, 8);
        }

        private static void RoadSign(MeshSet set, FurnitureItem f)
        {
            var pole = set.Get(PropBuilder.Pole);
            Post(pole, f, 0f, 0f, 2.5f, 0.07f);
            var colour = set.Get(PropBuilder.Umbrella0 + f.Variant % 3);
            var tin = set.Get((int)CitySlot.RoofTin);
            var white = set.Get((int)CitySlot.RoofConcrete);
            // Plaque colorée devant, tôle grise derrière (jamais une face vide vue de dos), liseré blanc et barre de texte.
            var (fx, fz) = At(f, 0f, 0.045f);
            WorldGeometry.AddBox(colour, fx, 2.2f, fz, 0.02f, 0.62f, 0.62f, f.DirX, f.DirZ);
            var (bx, bz) = At(f, 0f, 0.0f);
            WorldGeometry.AddBox(tin, bx, 2.2f, bz, 0.05f, 0.6f, 0.6f, f.DirX, f.DirZ);
            var (wx, wz) = At(f, 0f, 0.06f);
            WorldGeometry.AddBox(white, wx, 2.2f, wz, 0.01f, 0.46f, 0.46f, f.DirX, f.DirZ);
            WorldGeometry.AddBox(colour, wx + f.NormalX * 0.01f, 2.2f, wz + f.NormalZ * 0.01f, 0.01f, 0.1f, 0.34f, f.DirX, f.DirZ);
            // Contre-plaque de fixation et petit panonceau (une fois sur deux), tôle derrière.
            WorldGeometry.AddBox(tin, bx - f.NormalX * 0.04f, 2.2f, bz - f.NormalZ * 0.04f, 0.02f, 0.1f, 0.5f, f.DirX, f.DirZ);
            if (f.Variant % 2 == 0)
            {
                var (sx, sz) = At(f, 0f, 0.04f);
                WorldGeometry.AddBox(tin, sx - f.NormalX * 0.02f, 1.72f, sz - f.NormalZ * 0.02f, 0.04f, 0.22f, 0.52f, f.DirX, f.DirZ);
                WorldGeometry.AddBox(white, sx + f.NormalX * 0.01f, 1.72f, sz + f.NormalZ * 0.01f, 0.012f, 0.18f, 0.48f, f.DirX, f.DirZ);
            }
        }

        private static void Shelter(MeshSet set, FurnitureItem f)
        {
            var wood = set.Get(PropBuilder.Stall);
            var tin = set.Get((int)CitySlot.RoofTin);
            var wall = set.Get((int)CitySlot.Wall0 + f.Variant % 8);
            const float hw = 1.8f, hd = 0.9f;
            foreach (var u in new[] { -hw, hw })
                foreach (var w in new[] { -hd, hd }) Post(wood, f, u, w, w < 0 ? 2.6f : 2.3f, 0.1f);
            // Toit en tôle qui penche vers l'avant, mur du fond, banc.
            var (rx, rz) = At(f, 0f, 0f);
            WorldGeometry.AddBox(tin, rx, 2.5f, rz, 2.2f, 0.07f, 3.9f, f.DirX, f.DirZ);
            var (wx, wz) = At(f, 0f, -hd);
            WorldGeometry.AddBox(wall, wx, 1.35f, wz, 0.12f, 2.1f, 3.6f, f.DirX, f.DirZ);
            var (bx, bz) = At(f, 0f, -hd + 0.45f);
            WorldGeometry.AddBox(wood, bx, 0.5f, bz, 0.4f, 0.07f, 3.0f, f.DirX, f.DirZ);
            foreach (var u in new[] { -1.3f, 1.3f }) { var (lx, lz) = At(f, u, -hd + 0.45f); WorldGeometry.AddBox(wood, lx, 0.24f, lz, 0.35f, 0.48f, 0.07f, f.DirX, f.DirZ); }
        }
    }
}
