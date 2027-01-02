using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.World
{
    /// <summary>Réglages du front de rue (frontage.json) ; distances en mètres, valeurs par défaut de Claude (04/12).</summary>
    [Serializable]
    public class FrontageConfig
    {
        /// <summary>Recul de la façade avant par rapport au bord du goudron : juste derrière le trottoir.</summary>
        public float setback = 2.9f;
        /// <summary>Trottoir : largeur depuis le bord du goudron (bordure comprise), bordure en béton, pas des tronçons.</summary>
        public float sidewalkWidth = 2.6f;
        public float curbWidth = 0.25f;
        public float curbHeight = 0.15f;
        public float sidewalkStep = 2f;
        /// <summary>Espace libre entre deux éléments, au hasard entre ces bornes.</summary>
        public float gapMin = 1.5f;
        public float gapMax = 7f;
        /// <summary>Parts des kiosques en tôle, des petites boutiques, des immeubles et des murs de clôture (le reste).</summary>
        public float kioskShare = 0.25f;
        public float containerShare = 0.2f;
        public float buildingShare = 0.35f;
        /// <summary>
        /// Immeubles du front de rue (façade photo au bon nombre de niveaux) : poids des niveaux (R+0 à R+3), profondeur (m).
        /// Leur largeur suit les proportions de l'image (niveaux × hauteur d'un niveau × largeur/hauteur de l'image).
        /// </summary>
        public float[] buildingLevels = { 0.15f, 0.35f, 0.3f, 0.2f };
        public float buildingDepth = 7f;
        public float levelHeight = 3f;
        public float facadeAspect = 2f;
        /// <summary>Pas d'élément à moins de … m d'une autre rue (carrefours dégagés).</summary>
        public float junctionClearance = 10f;
        /// <summary>Cases de l'atlas des façades photo (<see cref="CityStyleConfig"/>) : petites boutiques d'un niveau à la
        /// place des conteneurs, et murs de clôture. Vide : éléments dessinés.</summary>
        public int[] shopFacades = { 3, 5, 6, 17, 18 };
        public int[] wallFacades = { 8 };
        /// <summary>Hauteur (m) des petites boutiques à façade photo.</summary>
        public float shopHeight = 3f;
    }

    public enum FrontageKind { Kiosk, Container, Wall, Building }

    /// <summary>Un élément du front de rue : position du milieu de sa face avant, direction de la route, largeur.</summary>
    public struct FrontageItem
    {
        public FrontageKind Kind;
        public float X, Z;
        /// <summary>Le long de la route (unitaire) ; la face avant regarde la route.</summary>
        public float DirX, DirZ;
        /// <summary>Normale de la face avant (vers la route).</summary>
        public float NormalX, NormalZ;
        public float Width;
        public int Variant;
        /// <summary>Niveaux d'un immeuble (<see cref="FrontageKind.Building"/>).</summary>
        public int Levels;
    }

    /// <summary>
    /// Front de rue le long de l'itinéraire (Kevin, 30/11 : « l'environnement ne ressemble à rien », de grands vides de terre
    /// entre la route et les immeubles) : kiosques en tôle, conteneurs aménagés en boutiques, murs de clôture avec portail,
    /// alignés face à la route comme le long de la RN1. Rien là où un bâtiment existe déjà ni dans les carrefours.
    /// Placement reproductible et maillages ; logique pure.
    /// </summary>
    public static class Frontage
    {
        /// <param name="blocked">Un bâtiment occupe-t-il le disque (x, z, rayon) ?</param>
        public static List<FrontageItem> Plan(FrontageConfig c, float[] route, RoadEdges edges,
            Func<float, float, float, bool> blocked, Func<float, float, bool> nearOtherRoad, int seed)
        {
            var items = new List<FrontageItem>();
            if (route == null || route.Length < 4) return items;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var rnd = new Random(seed);
            foreach (var side in new[] { -1f, 1f })
            {
                var d = (float)rnd.NextDouble() * 5f;
                while (d < length)
                {
                    var roll = rnd.NextDouble();
                    var kind = roll < c.kioskShare ? FrontageKind.Kiosk
                        : roll < c.kioskShare + c.containerShare ? FrontageKind.Container
                        : roll < c.kioskShare + c.containerShare + c.buildingShare ? FrontageKind.Building
                        : FrontageKind.Wall;
                    var levels = kind == FrontageKind.Building ? 1 + CityStyle.Pick(c.buildingLevels, rnd.NextDouble()) : 0;
                    var width = kind == FrontageKind.Kiosk ? 2.6f : kind == FrontageKind.Container ? 6.1f
                        : kind == FrontageKind.Building ? levels * c.levelHeight * c.facadeAspect
                        : 6f + (float)rnd.NextDouble() * 8f;
                    var mid = d + width / 2f;
                    WorldGeometry.SampleAlong(route, cum, mid, out var cx, out var cz, out var dx, out var dz);
                    var offset = edges.At(mid, side) + c.setback;
                    // Droite de la route : (dz, -dx) ; la face avant regarde vers la route (normale opposée au côté).
                    float rx = dz * side, rz = -dx * side;
                    var x = cx + rx * offset;
                    var z = cz + rz * offset;
                    // Dans un virage serré, le point décalé peut retomber sur la route plus loin : on vérifie toute la route
                    // (vu le 04/12 : un mur en travers de la chaussée au départ).
                    WorldGeometry.Project(route, cum, x, z, out _, out var clearance);
                    // Emprise (de la face avant jusqu'à sa profondeur) libre de tout bâtiment : sondée tous les 2 m.
                    var depth = kind == FrontageKind.Wall ? 0.3f : kind == FrontageKind.Building ? c.buildingDepth : 3f;
                    var free = clearance >= offset - 0.5f && !nearOtherRoad(x, z);
                    // Toute l'emprise (avant et arrière, tous les mètres) hors de la chaussée : dans un virage, le bout d'un mur
                    // large ou d'un conteneur retombe sur le goudron alors que son milieu en est loin (arrêtait l'autopilote).
                    for (var t = -width / 2f; free && t <= width / 2f + 1e-3f; t += 1f)
                        free = !edges.OnRoad(route, cum, x + dx * t, z + dz * t, 0.6f) &&
                               !edges.OnRoad(route, cum, x + dx * t + rx * depth, z + dz * t + rz * depth, 0.6f);
                    for (var t = -width / 2f; free && t <= width / 2f + 1e-3f; t += Math.Max(1f, Math.Min(2f, width / 2f)))
                        free = !blocked(x + dx * t + rx * depth / 2f, z + dz * t + rz * depth / 2f, depth / 2f + 0.4f);
                    var variant = rnd.Next(16);
                    if (free)
                        items.Add(new FrontageItem
                        {
                            Kind = kind, X = x, Z = z, DirX = dx, DirZ = dz, NormalX = -rx, NormalZ = -rz, Width = width,
                            Variant = variant, Levels = levels,
                        });
                    d += width + c.gapMin + (float)rnd.NextDouble() * (c.gapMax - c.gapMin);
                }
            }
            return items;
        }

        /// <summary>Maillage d'un élément dans les emplacements du monde habillé (<see cref="CitySlot"/>).</summary>
        /// <param name="style">Atlas des façades photo ; sans lui (ou sans cases dans <paramref name="c"/>), éléments dessinés.</param>
        public static void Build(MeshSet set, FrontageItem f, FrontageConfig c = null, CityStyleConfig style = null)
        {
            var shops = style != null ? c?.shopFacades : null;
            var fences = style != null ? c?.wallFacades : null;
            switch (f.Kind)
            {
                case FrontageKind.Kiosk: Kiosk(set, f); break;
                case FrontageKind.Building: Building(set, f, c ?? new FrontageConfig(), style ?? new CityStyleConfig(), style != null); break;
                case FrontageKind.Container when shops != null && shops.Length > 0:
                    PhotoShop(set, f, shops[f.Variant % shops.Length], c.shopHeight, style);
                    break;
                case FrontageKind.Container: Container(set, f); break;
                default:
                    Wall(set, f, fences != null && fences.Length > 0 ? fences[f.Variant % fences.Length] : -1, style);
                    break;
            }
        }

        /// <summary>
        /// Immeuble aligné sur le trottoir, habillé comme les autres (<see cref="FacadeBuilder"/>) : façade photo au bon
        /// nombre de niveaux côté route, fenêtres sur les flancs, dalle béton.
        /// </summary>
        private static void Building(MeshSet set, FrontageItem f, FrontageConfig c, CityStyleConfig style, bool photo)
        {
            float bx = -f.NormalX * c.buildingDepth, bz = -f.NormalZ * c.buildingDepth; // vers l'arrière
            var (ax, az) = FrontLeft(f);
            var (rx, rz) = ViewerRight(f);
            // Coins : avant gauche, avant droit, arrière droit, arrière gauche (vus de la route).
            var xz = new[]
            {
                ax, az, ax + rx * f.Width, az + rz * f.Width,
                ax + rx * f.Width + bx, az + rz * f.Width + bz, ax + bx, az + bz,
            };
            var cell = photo ? CityStyle.FacadeFor(style, f.Levels, f.Variant) : -1;
            var s = new BuildingStyle
            {
                Levels = f.Levels, Wall = f.Variant % 8, Roof = RoofKind.Concrete, Detailed = true, Shop = true,
                Window = f.Variant % 12, Sign = f.Variant, Door = 12 + f.Variant % 2, HasFacade = cell >= 0, Facade = cell,
            };
            // Le mur côté route est celui dont la normale extérieure suit celle de la face avant.
            FacadeBuilder.Build(set, xz, s, style, (x, z, nx, nz) => nx * f.NormalX + nz * f.NormalZ > 0.7f);
        }

        /// <summary>Petite boutique d'un niveau (call-box, pharmacie, maquis…) : façade photo, murs crépis, toit en tôle.</summary>
        private static void PhotoShop(MeshSet set, FrontageItem f, int cell, float height, CityStyleConfig style)
        {
            const float depth = 3f;
            Box(set.Get((int)CitySlot.Wall0 + f.Variant % 8), f, f.Width, depth, height);
            var (ax, az) = FrontLeft(f);
            var (rx, rz) = ViewerRight(f);
            FacadeBuilder.PhotoQuads(set[CitySlot.Facades], ax, az, rx, rz, f.Width, 0f, height, f.NormalX, f.NormalZ, cell, style);
            Lean(set[f.Variant % 3 == 0 ? CitySlot.RoofRust : CitySlot.RoofTin], f, f.Width + 0.3f, depth + 0.6f, height + 0.25f, height - 0.05f);
        }

        /// <summary>Arrière et flancs d'un kiosque : tôle clouée, porte de service, fenêtre grillagée, caisses contre le mur.</summary>
        private static void KioskBack(MeshSet set, FrontageItem f, float depth)
        {
            var (rx, rz) = ViewerRight(f);
            var tin = set[CitySlot.RoofTin];
            float bx = f.X + rx * f.Width / 2f - f.NormalX * depth, bz = f.Z + rz * f.Width / 2f - f.NormalZ * depth;
            float dx = -rx, dz = -rz, nx = -f.NormalX, nz = -f.NormalZ;
            FacadeDetails.Slab(tin, bx, bz, dx, dz, 0.15f, f.Width - 0.3f, 0.3f, 2.2f, nx, nz, 0.05f);
            FacadeDetails.Slab(set[CitySlot.Lamp], bx, bz, dx, dz, 0.35f, 0.85f, 0.05f, 1.95f, nx, nz, 0.08f);
            FacadeDetails.Slab(set[CitySlot.RoofConcrete], bx, bz, dx, dz, 0.25f, 1.05f, 0f, 0.12f, nx, nz, 0.5f, 0f, true);
            FacadeDetails.Grille(set, bx, bz, dx, dz, f.Width - 1.2f, 0.7f, 1.2f, 1.9f, nx, nz);
            FacadeDetails.Slab(set.Get(PropBuilder.Stall), bx, bz, dx, dz, f.Width - 1.1f, 0.9f, 0f, 0.5f, nx, nz, 0.5f, 0.1f, true);
            FacadeDetails.Slab(set.Get(PropBuilder.Stall), bx, bz, dx, dz, f.Width - 0.9f, 0.7f, 0.5f, 0.9f, nx, nz, 0.45f, 0.15f, true);
            // Dos moins sobre : poignée et cadenas sur la porte, tuyau de descente, bouteille de gaz, rayure de rouille sous le toit.
            FacadeDetails.Slab(set[CitySlot.Lamp], bx, bz, dx, dz, 1.0f, 0.1f, 0.95f, 1.05f, nx, nz, 0.12f);
            FacadeDetails.Slab(set[CitySlot.RoofRust], bx, bz, dx, dz, 1.0f, 0.1f, 0.8f, 0.92f, nx, nz, 0.13f);
            FacadeDetails.Slab(set[CitySlot.Lamp], bx, bz, dx, dz, 0.05f, 0.1f, 0f, 2.2f, nx, nz, 0.1f);
            FacadeDetails.Slab(set[CitySlot.RoofRust], bx, bz, dx, dz, 0.15f, f.Width - 0.3f, 2.05f, 2.2f, nx, nz, 0.07f);
            FacadeDetails.Slab(set[CitySlot.RoofRust], bx, bz, dx, dz, f.Width - 0.45f, 0.28f, 0f, 0.75f, nx, nz, 0.3f, 0.25f, true);
            FacadeDetails.FootShadow(set, bx, bz, dx, dz, f.Width, nx, nz);
            foreach (var sgn in new[] { -1f, 1f })
            {
                float sx = f.X + rx * sgn * f.Width / 2f, sz = f.Z + rz * sgn * f.Width / 2f;
                FacadeDetails.Slab(tin, sx, sz, -f.NormalX, -f.NormalZ, 0.15f, depth - 0.3f, 0.3f, 2.15f, rx * sgn, rz * sgn, 0.08f);
                FacadeDetails.Slab(set[CitySlot.Lamp], sx, sz, -f.NormalX, -f.NormalZ, 0.5f, 0.12f, 0.3f, 2.15f, rx * sgn, rz * sgn, 0.12f);
                FacadeDetails.Slab(set[CitySlot.Lamp], sx, sz, -f.NormalX, -f.NormalZ, depth - 0.6f, 0.12f, 0.3f, 2.15f, rx * sgn, rz * sgn, 0.12f);
            }
        }

        private static void Kiosk(MeshSet set, FrontageItem f)
        {
            const float depth = 2.4f, height = 2.5f;
            var walls = set.Get((int)CitySlot.Wall0 + f.Variant % 8);
            Box(walls, f, f.Width, depth, height);
            // Devanture ouverte (case de boutique de l'atlas) et enseigne au-dessus, face à la route.
            var (ax, az) = FrontLeft(f);
            var (rx, rz) = ViewerRight(f);
            FacadeBuilder.AtlasQuad(set[CitySlot.Windows], ax, az, rx, rz, 0.2f, f.Width - 0.4f, 0.05f, 1.9f, f.NormalX, f.NormalZ, 14 + f.Variant % 2, 4, 4);
            FacadeBuilder.AtlasQuad(set[CitySlot.Signs], ax, az, rx, rz, 0.1f, f.Width - 0.2f, 1.98f, 2.45f, f.NormalX, f.NormalZ, f.Variant, 2, 8);
            // Toit en tôle, un pan qui penche vers l'arrière et déborde devant.
            Lean(set[f.Variant % 3 == 0 ? CitySlot.RoofRust : CitySlot.RoofTin], f, f.Width + 0.3f, depth + 0.6f, height + 0.25f, height - 0.05f);
            KioskBack(set, f, depth);
        }

        private static void Container(MeshSet set, FrontageItem f)
        {
            const float depth = 2.44f, height = 2.6f;
            // Conteneur peint (tôle ondulée, teinte par variante de mur) ; on l'habille de tôle pour les flancs.
            var body = set[f.Variant % 2 == 0 ? CitySlot.RoofTin : CitySlot.RoofRust];
            Box(body, f, f.Width, depth, height);
            var (ax, az) = FrontLeft(f);
            var (rx, rz) = ViewerRight(f);
            // Deux portes de boutique ouvertes et une enseigne.
            FacadeBuilder.AtlasQuad(set[CitySlot.Windows], ax, az, rx, rz, 0.3f, 2.6f, 0.05f, 2.2f, f.NormalX, f.NormalZ, 14, 4, 4);
            FacadeBuilder.AtlasQuad(set[CitySlot.Windows], ax, az, rx, rz, 3.2f, 2.6f, 0.05f, 2.2f, f.NormalX, f.NormalZ, 15, 4, 4);
            FacadeBuilder.AtlasQuad(set[CitySlot.Signs], ax, az, rx, rz, 0.5f, f.Width - 1f, 2.25f, 2.55f, f.NormalX, f.NormalZ, (f.Variant + 5) % 16, 2, 8);
        }

        private static void Wall(MeshSet set, FrontageItem f, int photo, CityStyleConfig style)
        {
            const float thickness = 0.25f, height = 2.2f;
            var walls = set.Get((int)CitySlot.Wall0 + (f.Variant + 3) % 8);
            Box(walls, f, f.Width, thickness, height);
            // Chaperon en béton et, une fois sur deux, un portail métallique (case de porte de l'atlas, élargie).
            Box(set[CitySlot.Median], f, f.Width + 0.1f, thickness + 0.1f, 0.12f, height);
            if (photo >= 0)
            {
                // Mur de clôture photo (portail et inscriptions compris) sur la face côté route.
                var (px, pz) = FrontLeft(f);
                var (qx, qz) = ViewerRight(f);
                FacadeBuilder.PhotoQuads(set[CitySlot.Facades], px, pz, qx, qz, f.Width, 0f, height, f.NormalX, f.NormalZ, photo, style);
            }
            else if (f.Variant % 2 == 0)
            {
                var (ax, az) = FrontLeft(f, thickness);
                var (rx, rz) = ViewerRight(f);
                FacadeBuilder.AtlasQuad(set[CitySlot.Windows], ax, az, rx, rz, f.Width / 2f - 1.5f, 3f, 0f, 2.1f, f.NormalX, f.NormalZ, 12 + f.Variant / 2 % 2, 4, 4);
            }
        }

        /// <summary>
        /// Coin gauche de la face avant vu de la route, et le sens « vers la droite » du spectateur : les enseignes se lisent
        /// dans le bon sens des deux côtés de la route (le long de la route, elles seraient à l'envers d'un côté).
        /// </summary>
        private static (float, float) FrontLeft(FrontageItem f, float depth = 0f)
        {
            var (rx, rz) = ViewerRight(f);
            return (f.X - rx * f.Width / 2f, f.Z - rz * f.Width / 2f);
        }

        /// <summary>Droite du spectateur qui regarde la face avant (il regarde selon -normale).</summary>
        internal static (float, float) ViewerRight(FrontageItem f) => (-f.NormalZ, f.NormalX);

        /// <summary>Volume posé au sol : face avant sur la ligne (X, Z), le reste en arrière ; faces texturées au mètre.</summary>
        private static void Box(MeshData m, FrontageItem f, float width, float depth, float height, float y0 = 0f)
        {
            float bx = -f.NormalX, bz = -f.NormalZ; // vers l'arrière
            var hw = width / 2f;
            Vec3 P(float along, float back, float y) => new Vec3(f.X + f.DirX * along + bx * back, y, f.Z + f.DirZ * along + bz * back);
            var corners = new[] { P(-hw, 0f, 0f), P(hw, 0f, 0f), P(hw, depth, 0f), P(-hw, depth, 0f) };
            var center = P(0f, depth / 2f, 0f);
            var u = 0f;
            for (var i = 0; i < 4; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % 4];
                var len = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));
                float nx = (a.X + b.X) / 2f - center.X, nz = (a.Z + b.Z) / 2f - center.Z;
                var nl = (float)Math.Sqrt(nx * nx + nz * nz);
                FacadeBuilder.WallQuad(m, a.X, a.Z, b.X, b.Z, y0, y0 + height, u / FacadeBuilder.WallTile, (u + len) / FacadeBuilder.WallTile,
                    nl > 0f ? nx / nl : 0f, nl > 0f ? nz / nl : 0f, 0f);
                u += len;
            }
            var t0 = m.AddVertex(new Vec3(corners[0].X, y0 + height, corners[0].Z));
            var t1 = m.AddVertex(new Vec3(corners[1].X, y0 + height, corners[1].Z));
            var t2 = m.AddVertex(new Vec3(corners[2].X, y0 + height, corners[2].Z));
            var t3 = m.AddVertex(new Vec3(corners[3].X, y0 + height, corners[3].Z));
            m.AddTriangle(t0, t1, t2, new Vec3(0, 1, 0));
            m.AddTriangle(t0, t2, t3, new Vec3(0, 1, 0));
        }

        /// <summary>Toit à un pan : haut devant (yFront), bas derrière (yBack), qui déborde de 0,3 m devant.</summary>
        private static void Lean(MeshData m, FrontageItem f, float width, float depth, float yFront, float yBack)
        {
            float bx = -f.NormalX, bz = -f.NormalZ;
            var hw = width / 2f;
            Vec3 P(float along, float back, float y) => new Vec3(f.X + f.DirX * along + bx * back, y, f.Z + f.DirZ * along + bz * back);
            var a = m.AddVertex(P(-hw, -0.3f, yFront), 0f, 0f);
            var b = m.AddVertex(P(hw, -0.3f, yFront), width / 2f, 0f);
            var c = m.AddVertex(P(hw, depth - 0.3f, yBack), width / 2f, depth / 1.5f);
            var d = m.AddVertex(P(-hw, depth - 0.3f, yBack), 0f, depth / 1.5f);
            m.AddTriangle(a, b, c, new Vec3(0, 1, 0));
            m.AddTriangle(a, c, d, new Vec3(0, 1, 0));
            // Dessous (vu de la route quand on s'approche).
            var a2 = m.AddVertex(P(-hw, -0.3f, yFront), 0f, 0f);
            var b2 = m.AddVertex(P(hw, -0.3f, yFront), width / 2f, 0f);
            var c2 = m.AddVertex(P(hw, depth - 0.3f, yBack), width / 2f, depth / 1.5f);
            var d2 = m.AddVertex(P(-hw, depth - 0.3f, yBack), 0f, depth / 1.5f);
            m.AddTriangle(a2, b2, c2, new Vec3(0, -1, 0));
            m.AddTriangle(a2, c2, d2, new Vec3(0, -1, 0));
        }
    }
}
