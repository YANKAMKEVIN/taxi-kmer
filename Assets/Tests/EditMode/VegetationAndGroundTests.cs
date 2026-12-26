using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    /// <summary>Lot « visible 3 bis » : feuillage en cartes, habillage du sol, ombres de contact.</summary>
    public class VegetationAndGroundTests
    {
        private static readonly float[] Route = { 0, 0, 0, 400 };

        [Test]
        public void Mango_HasTrunkBranchesAndSeveralLeafMasses_AllCardsHaveUv()
        {
            var set = new MeshSet();
            FoliageBuilder.Mango(set, new Prop { Kind = PropKind.Mango, X = 10, Z = 20, Scale = 1f, Variant = 2 });
            Assert.Greater(set.Get(PropBuilder.Trunk).TriangleCount, 20, "Tronc et trois charpentières");
            Assert.Greater(set[CitySlot.LeafCard].TriangleCount, 80, "Cinq masses de cartes croisées");
            Assert.Greater(set[CitySlot.Shadow].TriangleCount, 0, "Ombre de contact sous le houppier");
            Assert.IsTrue(set[CitySlot.LeafCard].Vertices.Max(v => v.Y) > 4f, "Houppier en hauteur");
            foreach (var kv in set.Slots) Assert.AreEqual(kv.Value.Vertices.Count, kv.Value.Uvs.Count, $"UV ({kv.Key})");
        }

        [Test]
        public void Palm_HasElevenFrondsInTwoSegments()
        {
            var set = new MeshSet();
            FoliageBuilder.Palm(set, new Prop { Kind = PropKind.Palm, X = 0, Z = 0, DirX = 0, DirZ = 1, Scale = 1f });
            Assert.AreEqual(11 * 4, set[CitySlot.FrondCard].TriangleCount, "Onze palmes de quatre triangles");
            Assert.IsTrue(set[CitySlot.FrondCard].Uvs.All(uv => uv.V >= 0f && uv.V <= 1f), "v de 0 (pied) à 1 (pointe) : le vent bouge la pointe");
        }

        [Test]
        public void Card_BottomHasVZero_TopHasVOne()
        {
            var m = new MeshData();
            FoliageBuilder.Card(m, 0, 1, 0, 2, 2, 0.5f);
            var lows = m.Vertices.Select((v, i) => (v, i)).Where(t => t.v.Y < 1f).Select(t => m.Uvs[t.i].V);
            Assert.IsTrue(lows.All(v => v == 0f));
            Assert.AreEqual(2f, m.Vertices.Max(v => v.Y), 1e-4f);
        }

        [Test]
        public void GroundDressing_PlacesGreenAndDecals_Deterministically_AndSkipsOccupied()
        {
            (MeshSet foliage, MeshSet decals) Run(System.Func<float, float, float, bool> occupied)
            {
                var f = new MeshSet();
                var d = new MeshSet();
                GroundDressing.Build((x, z) => f, (x, z) => d, Route, RoadEdges.Constant(3.25f), (x, z) => false, occupied, new GroundDressing.Options(), 3);
                return (f, d);
            }
            var (f1, d1) = Run((x, z, r) => false);
            var (f2, d2) = Run((x, z, r) => false);
            Assert.Greater(f1[CitySlot.GrassCard].TriangleCount, 300, "Touffes des deux côtés");
            Assert.Greater(f1[CitySlot.LeafCard].TriangleCount, 0, "Buissons");
            Assert.Greater(f1[CitySlot.BananaCard].TriangleCount, 0, "Bananiers");
            Assert.Greater(d1[CitySlot.BlotchDark].TriangleCount + d1[CitySlot.BlotchLight].TriangleCount, 10, "Taches de terre");
            Assert.Greater(d1[CitySlot.Tyres].TriangleCount, 0, "Traces de pneus");
            Assert.AreEqual(f1[CitySlot.GrassCard].TriangleCount, f2[CitySlot.GrassCard].TriangleCount, "Même graine, même résultat");
            var (fFull, _) = Run((x, z, r) => true);
            Assert.AreEqual(0, fFull[CitySlot.LeafCard].TriangleCount, "Pas de buisson sur un bâtiment");
            Assert.AreEqual(0, fFull[CitySlot.BananaCard].TriangleCount);
        }

        [Test]
        public void GroundDressing_DensityZero_BuildsNothing()
        {
            var f = new MeshSet();
            GroundDressing.Build((x, z) => f, (x, z) => f, Route, RoadEdges.Constant(3.25f), (x, z) => false, (x, z, r) => false, new GroundDressing.Options { Density = 0f }, 3);
            Assert.AreEqual(0, f.VertexCount);
        }

        [Test]
        public void GroundDecals_StayUnderTheRoads_BlotchesBelowAsphalt()
        {
            var d = new MeshSet();
            GroundDressing.Build((x, z) => new MeshSet(), (x, z) => d, Route, RoadEdges.Constant(3.25f), (x, z) => false, (x, z, r) => false, new GroundDressing.Options(), 3);
            foreach (var slot in new[] { CitySlot.BlotchDark, CitySlot.BlotchLight, CitySlot.BlotchGreen })
                Assert.IsTrue(d[slot].Vertices.All(v => v.Y < 0.03f), slot + " sous la chaussée (0,03)");
        }

        [Test]
        public void Facade_Detailed_HasGrimeAndQuoins()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 2, Roof = RoofKind.Concrete, Detailed = true };
            var set = new MeshSet();
            FacadeBuilder.Build(set, new float[] { -5, -5, 5, -5, 5, 5, -5, 5 }, s, c, (x, z, nx, nz) => true);
            Assert.AreEqual(4 * 2, set[CitySlot.Grime].TriangleCount, "Un bandeau sali par mur");
            Assert.IsTrue(set[CitySlot.Grime].Vertices.Max(v => v.Y) < 1.5f, "Seulement en bas du mur");
        }

        [Test]
        public void ContactShadow_IsFlatAndCentered()
        {
            var set = new MeshSet();
            FoliageBuilder.ContactShadow(set, 5f, 7f, 2f, 0.05f, 1f, 0f, 2f);
            var v = set[CitySlot.Shadow].Vertices;
            Assert.AreEqual(4, v.Count);
            Assert.IsTrue(v.All(p => p.Y == 0.05f));
            Assert.AreEqual(5f, v.Average(p => p.X), 1e-4f);
            Assert.AreEqual(7f, v.Average(p => p.Z), 1e-4f);
        }
    }
}
