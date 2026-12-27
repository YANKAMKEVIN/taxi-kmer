using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    /// <summary>Lot « visible 3 » : reliefs de façade et usure de la chaussée.</summary>
    public class VolumeAndWearTests
    {
        private static readonly float[] Square = { -5, -5, 5, -5, 5, 5, -5, 5 };

        [Test]
        public void Slab_ProtrudesOutwardOnly_AndEveryVertexHasUv()
        {
            var m = new MeshData();
            FacadeDetails.Slab(m, 0, 0, 1, 0, 0, 4, 0, 1, 0, -1, 0.3f); // mur le long de +x, normale vers -z
            Assert.IsTrue(m.Vertices.All(v => v.Z <= 1e-4f && v.Z >= -0.3f - 1e-4f), "Entre le mur et sa saillie");
            Assert.AreEqual(m.Vertices.Count, m.Uvs.Count);
            Assert.AreEqual(8, m.TriangleCount, "Face avant, dessus et deux flancs, sans dessous");
        }

        [Test]
        public void Facade_Detailed_GetsPlinthCordonsSillsAndAwning()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 2, Wall = 1, Roof = RoofKind.Concrete, Shop = true, Detailed = true, Window = 3, Sign = 2, Door = 5 };
            var plain = new MeshSet();
            FacadeBuilder.Build(plain, Square, new BuildingStyle { Levels = 2, Roof = RoofKind.Concrete, Detailed = false }, c, (x, z, nx, nz) => nz < -0.5f);
            var set = new MeshSet();
            FacadeBuilder.Build(set, Square, s, c, (x, z, nx, nz) => nz < -0.5f);
            Assert.Greater(set[CitySlot.RoofConcrete].TriangleCount, plain[CitySlot.RoofConcrete].TriangleCount + 20, "Soubassement, cordons, appuis, acrotère");
            Assert.Greater(set.Get(PropBuilder.Umbrella0 + 2).TriangleCount, 0, "Auvent de boutique (couleur selon l'enseigne)");
            foreach (var kv in set.Slots) Assert.AreEqual(kv.Value.Vertices.Count, kv.Value.Uvs.Count, $"UV ({kv.Key})");
        }

        [Test]
        public void Facade_FineDetails_GoToTheirOwnSet_AndNothingIsLost()
        {
            // Lot 13 : appuis, embrasures, grilles, volets, climatiseurs et garde-corps vont dans un maillage à part (dessiné de près).
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 3, Wall = 1, Roof = RoofKind.Concrete, Detailed = true, Window = 3, Sign = 2, Door = 5 };
            var whole = new MeshSet();
            FacadeBuilder.Build(whole, Square, s, c, (x, z, nx, nz) => true);
            var shell = new MeshSet(); var fine = new MeshSet();
            FacadeBuilder.Build(shell, Square, s, c, (x, z, nx, nz) => true, fine);
            int Total(MeshSet set) => set.Slots.Sum(kv => kv.Value.TriangleCount);
            Assert.AreEqual(Total(whole), Total(shell) + Total(fine), "Les mêmes triangles, répartis en deux maillages");
            Assert.Greater(Total(fine), Total(whole) / 4, "Les détails fins pèsent lourd : c'est ce qu'on ne dessine plus au loin");
            Assert.Greater(fine[CitySlot.Lamp].TriangleCount, 0, "Barreaux des grilles et des garde-corps");
            Assert.AreEqual(whole.Get((int)CitySlot.Wall0 + 1).TriangleCount, shell.Get((int)CitySlot.Wall0 + 1).TriangleCount, "Les murs restent dans le gros œuvre");
            Assert.AreEqual(whole[CitySlot.Windows].TriangleCount, shell[CitySlot.Windows].TriangleCount, "Les fenêtres (images) restent visibles de loin");
            Assert.AreEqual(0, fine[CitySlot.Windows].TriangleCount);
            foreach (var kv in fine.Slots) Assert.AreEqual(kv.Value.Vertices.Count, kv.Value.Uvs.Count, $"UV ({kv.Key})");
        }

        [Test]
        public void Facade_TinGable_Detailed_HasFasciaBoards()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 1, Roof = RoofKind.TinGable, Detailed = true };
            var set = new MeshSet();
            FacadeBuilder.Build(set, Square, s, c, (x, z, nx, nz) => true);
            Assert.Greater(set[CitySlot.RoofConcrete].TriangleCount, 0, "Planches de rive et faîtière");
        }

        [Test]
        public void RoadWear_FollowsTheRoadEdge_AndIsDeterministic()
        {
            var route = new float[] { 0, 0, 0, 300 };
            MeshSet Run()
            {
                var set = new MeshSet();
                RoadWear.Build((x, z) => set, route, RoadEdges.Constant(3.25f), (x, z) => false, 5);
                return set;
            }
            var a = Run();
            var b = Run();
            Assert.Greater(a[CitySlot.Patch].TriangleCount, 100, "Caniveaux des deux côtés");
            Assert.Greater(a[CitySlot.RoadDirt].TriangleCount, 50, "Terre rouge sur le bord du goudron");
            Assert.AreEqual(a[CitySlot.Pothole].TriangleCount, b[CitySlot.Pothole].TriangleCount, "Même graine, même résultat");
            // Tout reste sur la chaussée ou à son bord, à plat juste au-dessus du goudron.
            foreach (var slot in new[] { CitySlot.Patch, CitySlot.RoadDirt, CitySlot.Pothole })
            {
                Assert.IsTrue(a[slot].Vertices.All(v => System.Math.Abs(v.X) <= 3.25f + 0.2f), slot + " dans la chaussée");
                Assert.IsTrue(a[slot].Vertices.All(v => v.Y > 0.05f && v.Y < 0.12f), slot + " à plat");
            }
        }

        [Test]
        public void RoadWear_SkipsJunctions()
        {
            var route = new float[] { 0, 0, 0, 300 };
            var set = new MeshSet();
            RoadWear.Build((x, z) => set, route, RoadEdges.Constant(3.25f), (x, z) => z > 100f && z < 200f, 5);
            Assert.IsFalse(set[CitySlot.Patch].Vertices.Any(v => v.Z > 104f && v.Z < 196f), "Rien au carrefour");
        }
    }
}
