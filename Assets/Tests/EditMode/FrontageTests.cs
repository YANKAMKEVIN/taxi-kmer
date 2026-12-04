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
            var road = new RoadsideConfig();
            var items = Frontage.Plan(c, road, Route, (x, z) => false, (x, z, r) => z > 200f && z < 260f, (x, z) => z > 400f && z < 430f, 3);
            Assert.Greater(items.Count, 40, "Une rangée serrée de chaque côté");
            Assert.IsTrue(items.Any(i => i.X > 0) && items.Any(i => i.X < 0), "Des deux côtés");
            Assert.IsFalse(items.Any(i => i.Z > 200f && i.Z < 260f), "Pas sur un bâtiment existant");
            Assert.IsFalse(items.Any(i => i.Z > 400f && i.Z < 430f), "Carrefour dégagé");
            Assert.IsTrue(items.All(i => System.Math.Abs(i.X) >= road.singleOffset + c.setback - 0.01f), "En retrait, derrière les arbres et les étals");
            Assert.IsTrue(items.All(i => i.NormalX * -i.X > 0f), "Face avant tournée vers la route");
            foreach (var k in new[] { FrontageKind.Kiosk, FrontageKind.Container, FrontageKind.Wall })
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
    }
}
