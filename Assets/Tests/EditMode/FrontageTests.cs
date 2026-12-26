using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class FrontageTests
    {
        private static readonly float[] Route = { 0, 0, 0, 500 }; // 500 m vers le nord

        [Test]
        public void Plan_LinesBothSides_FacesTheRoad_AvoidsBuildingsAndJunctions()
        {
            var c = new FrontageConfig();
            var items = Frontage.Plan(c, Route, RoadEdges.Constant(3.25f), (x, z, r) => z > 200f && z < 260f, (x, z) => z > 400f && z < 430f, 3);
            Assert.Greater(items.Count, 40, "Une rangée serrée de chaque côté");
            Assert.IsTrue(items.Any(i => i.X > 0) && items.Any(i => i.X < 0), "Des deux côtés");
            Assert.IsFalse(items.Any(i => i.Z > 200f && i.Z < 260f), "Pas sur un bâtiment existant");
            Assert.IsFalse(items.Any(i => i.Z > 400f && i.Z < 430f), "Carrefour dégagé");
            Assert.IsTrue(items.All(i => System.Math.Abs(System.Math.Abs(i.X) - (3.25f + c.setback)) < 0.01f), "Juste derrière le trottoir");
            Assert.IsTrue(items.All(i => i.NormalX * -i.X > 0f), "Face avant tournée vers la route");
            foreach (var k in new[] { FrontageKind.Kiosk, FrontageKind.Container, FrontageKind.Wall, FrontageKind.Building })
                Assert.IsTrue(items.Any(i => i.Kind == k), k.ToString());
        }

        [Test]
        public void Build_SignsReadTheRightWay_OnBothSides()
        {
            // La droite du spectateur (qui regarde la face avant) doit suivre le sens croissant des coordonnées de texture.
            foreach (var side in new[] { -1f, 1f })
            {
                var f = new FrontageItem { Kind = FrontageKind.Kiosk, X = 10f * side, Z = 0f, DirX = 0f, DirZ = 1f, NormalX = -side, NormalZ = 0f, Width = 2.6f, Variant = 1 };
                var set = new MeshSet();
                Frontage.Build(set, f);
                var signs = set[CitySlot.Signs];
                Assert.AreEqual(4, signs.Vertices.Count);
                // Sommets 0 (u petit) et 1 (u grand) : 1 doit être à droite du spectateur.
                var (rx, rz) = (-f.NormalZ, f.NormalX);
                var a = signs.Vertices[0];
                var b = signs.Vertices[1];
                Assert.Less(signs.Uvs[0].U, signs.Uvs[1].U);
                Assert.Greater((b.X - a.X) * rx + (b.Z - a.Z) * rz, 0f, $"Côté {side} : enseigne à l'endroit");
                Assert.Greater(set[CitySlot.Wall0 + 1].TriangleCount, 0, "Murs du kiosque");
            }
        }
    
        [Test]
        public void Build_WithPhotoAtlas_ShopsAndWallsGetPhotos_KiosksStayDrawn()
        {
            var c = new FrontageConfig();
            var style = new CityStyleConfig();
            FrontageItem Item(FrontageKind k, float w) => new FrontageItem { Kind = k, X = 10f, Z = 0f, DirX = 0f, DirZ = 1f, NormalX = -1f, NormalZ = 0f, Width = w, Variant = 2 };
            int Photos(FrontageItem f, CityStyleConfig st)
            {
                var set = new MeshSet();
                Frontage.Build(set, f, c, st);
                return set[CitySlot.Facades].TriangleCount;
            }
            Assert.AreEqual(2, Photos(Item(FrontageKind.Container, 6.1f), style), "Petite boutique : une image");
            Assert.Greater(Photos(Item(FrontageKind.Wall, 12f), style), 2, "Long mur : image répétée");
            Assert.AreEqual(0, Photos(Item(FrontageKind.Kiosk, 2.6f), style), "Kiosque dessiné");
            Assert.AreEqual(0, Photos(Item(FrontageKind.Container, 6.1f), null), "Sans atlas : rien de photo");
            var shop = new MeshSet();
            Frontage.Build(shop, Item(FrontageKind.Container, 6.1f), c, style);
            Assert.IsTrue(shop[CitySlot.Facades].Vertices.All(v => v.X < 10f), "Devant la face côté route");
        }
    
        [Test]
        public void Plan_SkipsWhereABuildingStandsBehindTheFrontLine()
        {
            var c = new FrontageConfig();
            // Bâtiment collé derrière la ligne des devantures, côté est (x de 6,5 à 12), de z 100 à 140.
            bool Blocked(float x, float z, float r) => x + r > 6.5f && x - r < 12f && z + r > 100f && z - r < 140f;
            var items = Frontage.Plan(c, Route, RoadEdges.Constant(3.25f), Blocked, (x, z) => false, 3);
            Assert.IsFalse(items.Any(i => i.X > 0 && i.Z > 101f && i.Z < 139f), "Rien devant un bâtiment déjà au bord du trottoir");
            Assert.IsTrue(items.Any(i => i.X < 0 && i.Z > 101f && i.Z < 139f), "L'autre côté reste bordé");
        }

        [Test]
        public void Sidewalk_BothSides_CurbAtTheAsphaltEdge_GapAtJunctions()
        {
            var c = new FrontageConfig();
            var set = new MeshSet();
            Sidewalk.Build((x, z) => set, c, Route, RoadEdges.Constant(3.25f), (x, z) => z > 200f && z < 230f);
            var paving = set[CitySlot.Sidewalk];
            var curb = set[CitySlot.Median];
            Assert.Greater(paving.TriangleCount, 400, "Dalles des deux côtés sur 500 m");
            Assert.IsTrue(paving.Vertices.Any(v => v.X > 0) && paving.Vertices.Any(v => v.X < 0), "Des deux côtés");
            Assert.AreEqual(3.25f, curb.Vertices.Min(v => System.Math.Abs(v.X)), 1e-3f, "Bordure au bord du goudron");
            Assert.AreEqual(3.25f + c.sidewalkWidth, paving.Vertices.Max(v => System.Math.Abs(v.X)), 1e-3f, "Jusqu'aux devantures");
            Assert.AreEqual(c.curbHeight, curb.Vertices.Max(v => v.Y), 1e-4f);
            Assert.IsFalse(paving.Vertices.Any(v => v.Z > 202f && v.Z < 228f), "Interrompu au carrefour");
            foreach (var kv in set.Slots) Assert.AreEqual(kv.Value.Vertices.Count, kv.Value.Uvs.Count);
        }

        [Test]
        public void RoadEdges_FindsBothCarriageways_AcrossTheMedian()
        {
            // Itinéraire au centre d'une chaussée de 6,5 m ; à gauche (x < 0), terre-plein de 2 m puis une seconde chaussée.
            bool OnAsphalt(float x, float z) => (x > -3.25f && x < 3.25f) || (x < -5.25f && x > -11.75f);
            var edges = RoadEdges.Measure(Route, OnAsphalt);
            Assert.AreEqual(3.25f, edges.At(250f, 1f), 0.5f, "À droite : le bord de la chaussée");
            Assert.AreEqual(11.75f, edges.At(250f, -1f), 0.5f, "À gauche : au-delà de la seconde chaussée");
            Assert.IsTrue(edges.OnRoad(Route, WorldGeometry.CumulativeLengths(Route), -8f, 250f), "Sur la chaussée d'en face");
            Assert.IsFalse(edges.OnRoad(Route, WorldGeometry.CumulativeLengths(Route), 5f, 250f), "Sur le trottoir");
            // Une rue latérale goudronnée (pic isolé) ne déplace pas le bord.
            bool WithSideRoad(float x, float z) => OnAsphalt(x, z) || (z > 299f && z < 301f && x > 0f);
            Assert.AreEqual(3.25f, RoadEdges.Measure(Route, WithSideRoad).At(300f, 1f), 0.5f);
        }
    
        [Test]
        public void Building_PhotoFrontAtItsLevels_WidthFollowsTheImage()
        {
            var c = new FrontageConfig();
            var style = new CityStyleConfig();
            var items = Frontage.Plan(c, Route, RoadEdges.Constant(3.25f), (x, z, r) => false, (x, z) => false, 3);
            var b = items.First(i => i.Kind == FrontageKind.Building && i.X > 0);
            Assert.AreEqual(b.Levels * c.levelHeight * c.facadeAspect, b.Width, 1e-3f, "Largeur aux proportions de la photo");
            var set = new MeshSet();
            Frontage.Build(set, b, c, style);
            var photo = set[CitySlot.Facades];
            Assert.Greater(photo.TriangleCount, 0, "Façade photo côté route");
            Assert.IsTrue(photo.Vertices.All(v => v.X < b.X), "Sur la face qui regarde la route (à l'ouest)");
            Assert.AreEqual(b.Levels * c.levelHeight + style.parapetHeight, photo.Vertices.Max(v => v.Y), 1e-3f, "Sur toute la hauteur");
            Assert.Greater(set[CitySlot.RoofConcrete].TriangleCount, 0, "Dalle béton");
            Assert.IsTrue(items.Where(i => i.Kind == FrontageKind.Building).All(i => i.Levels >= 1 && i.Levels <= 4));
        }

        [Test]
        public void Plan_NeverLetsAnItemFootprintReachTheRoad_EvenInATightBend()
        {
            // Virage à angle droit : le mur large de la face intérieure retombait sur la chaussée par son bout.
            var bend = new float[] { 0, 0, 0, 60, 40, 60 };
            var edges = RoadEdges.Constant(3.25f);
            var c = new FrontageConfig { gapMin = 0.6f, gapMax = 3.5f };
            var cum = WorldGeometry.CumulativeLengths(bend);
            for (var seed = 1; seed <= 25; seed++)
            {
                var items = Frontage.Plan(c, bend, edges, (x, z, r) => false, (x, z) => false, seed);
                foreach (var it in items)
                    for (var t = -it.Width / 2f; t <= it.Width / 2f; t += 1f)
                    {
                        float px = it.X + it.DirX * t, pz = it.Z + it.DirZ * t;
                        Assert.IsFalse(edges.OnRoad(bend, cum, px, pz, 0.3f), $"graine {seed} : {it.Kind} de {it.Width:F1} m posé sur la chaussée en ({px:F1}, {pz:F1})");
                    }
            }
        }
    }
}
