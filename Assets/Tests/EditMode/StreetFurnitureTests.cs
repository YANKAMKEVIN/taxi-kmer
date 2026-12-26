using System;
using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class StreetFurnitureTests
    {
        // Route droite vers le nord ; une rue transversale (est-ouest) en z = 100 ; un bâtiment au sud-est.
        private static readonly float[] Route = { 0, 0, 0, 300 };
        private static bool OnRoad(float x, float z, float margin) => Math.Abs(x) < 3.25f + margin || Math.Abs(z - 100f) < 3f + margin;
        private static bool Blocked(float x, float z, float r) => x + r > 12f && x - r < 30f && z + r > 40f && z - r < 70f;

        private static PlazaConfig Config() => new PlazaConfig
        {
            hubs = new[] { new PlazaHub { name = "test", alongMeters = 100f, radius = 45f, stallRows = 8, parasols = 8, billboards = 2, signs = 4, shelters = 1, kiosks = 2, crowd = 30 } },
        };

        [Test]
        public void Plan_PutsFurnitureAroundTheHub_AndNothingOnAnyRoadOrInsideABuilding()
        {
            var plan = StreetFurniture.Plan(Config(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 7);
            Assert.GreaterOrEqual(plan.Items.Count, 15, "Un pôle est garni.");
            Assert.GreaterOrEqual(plan.Crowd.Count, 20);
            foreach (var it in plan.Items.Where(i => i.Kind != FurnitureKind.Billboard && i.Kind != FurnitureKind.RoadSign))
            {
                Assert.IsFalse(OnRoad(it.X, it.Z, 0.5f), $"{it.Kind} sur la chaussée en ({it.X:F1}, {it.Z:F1})");
                Assert.IsFalse(Blocked(it.X, it.Z, 0.5f), $"{it.Kind} dans un bâtiment en ({it.X:F1}, {it.Z:F1})");
            }
            foreach (var p in plan.Crowd)
            {
                Assert.IsFalse(OnRoad(p.X, p.Z, 0.3f), $"personne sur la chaussée en ({p.X:F1}, {p.Z:F1})");
                Assert.IsFalse(Blocked(p.X, p.Z, 0.2f), $"personne dans un bâtiment en ({p.X:F1}, {p.Z:F1})");
            }
        }

        [Test]
        public void Plan_IsReproducible_AndSeedChangesIt()
        {
            var a = StreetFurniture.Plan(Config(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 7);
            var b = StreetFurniture.Plan(Config(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 7);
            var c = StreetFurniture.Plan(Config(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 8);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (var i = 0; i < a.Items.Count; i++) Assert.AreEqual(a.Items[i].X, b.Items[i].X, 1e-4f);
            Assert.IsTrue(a.Items.Count != c.Items.Count || Math.Abs(a.Items[0].X - c.Items[0].X) > 1e-4f);
        }

        [Test]
        public void Plan_NoTwoStallsOverlap()
        {
            var plan = StreetFurniture.Plan(Config(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 21);
            var stalls = plan.Items.Where(i => i.Kind == FurnitureKind.TarpStall).ToList();
            for (var i = 0; i < stalls.Count; i++)
                for (var j = i + 1; j < stalls.Count; j++)
                    Assert.Greater(Math.Sqrt((stalls[i].X - stalls[j].X) * (stalls[i].X - stalls[j].X) + (stalls[i].Z - stalls[j].Z) * (stalls[i].Z - stalls[j].Z)), 2.0, "Deux étals se chevauchent.");
        }

        [Test]
        public void Plan_WithoutHubsOrRoute_IsEmpty()
        {
            Assert.AreEqual(0, StreetFurniture.Plan(new PlazaConfig(), Route, RoadEdges.Constant(3.25f), OnRoad, Blocked, 1).Items.Count);
            Assert.AreEqual(0, StreetFurniture.Plan(Config(), null, RoadEdges.Constant(3.25f), OnRoad, Blocked, 1).Items.Count);
        }

        [Test]
        public void Build_EachKind_FillsMeshesWithTrianglesAndFiniteVertices()
        {
            foreach (FurnitureKind kind in Enum.GetValues(typeof(FurnitureKind)))
            {
                var set = new MeshSet();
                StreetFurnitureBuilder.Build(set, new FurnitureItem { Kind = kind, X = 5, Z = 7, DirX = 1, DirZ = 0, NormalX = 0, NormalZ = 1, Variant = 4, Width = 2.2f });
                var triangles = 0;
                foreach (var kv in set.Slots)
                {
                    var m = kv.Value;
                    triangles += m.Triangles.Count / 3;
                    foreach (var v in m.Vertices) Assert.IsTrue(!float.IsNaN(v.X + v.Y + v.Z) && !float.IsInfinity(v.X + v.Y + v.Z), $"{kind} : sommet invalide");
                }
                Assert.Greater(triangles, 8, $"{kind} : maillage vide");
            }
        }
    }
}
