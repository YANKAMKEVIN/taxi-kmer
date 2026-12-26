using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class HorizonRidgeTests
    {
        [Test]
        public void Height_StaysWithinBounds_AndVaries()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (var i = 0; i < 720; i++)
            {
                var h = HorizonRidge.Height(i * 0.00872665f, 20f, 60f, 3);
                Assert.That(h, Is.InRange(20f, 60f));
                lo = System.Math.Min(lo, h); hi = System.Math.Max(hi, h);
            }
            Assert.Greater(hi - lo, 12f, "Une crête qui ondule, pas un mur plat");
        }

        [Test]
        public void Build_ClosesTheRing_WithFiniteVerticesAtTheRadius()
        {
            var m = new MeshData();
            HorizonRidge.Build(m, 300f, -10f, 20f, 60f, 64, 1);
            Assert.AreEqual(64 * 2, m.Vertices.Count);
            Assert.AreEqual(64 * 2, m.TriangleCount);
            var before = m.TriangleCount;
            HorizonRidge.AddPeak(m, 300f, 1f, 0.1f, 120f, -10f);
            Assert.Greater(m.TriangleCount, before, "Le mont ajoute des faces");
            foreach (var v in m.Vertices) Assert.IsTrue(float.IsFinite(v.Y));
            m = new MeshData();
            HorizonRidge.Build(m, 300f, -10f, 20f, 60f, 64, 1);
            foreach (var v in m.Vertices)
            {
                Assert.IsTrue(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z));
                Assert.AreEqual(300f, System.Math.Sqrt(v.X * v.X + v.Z * v.Z), 0.01f);
            }
        }

        [Test]
        public void Seed_ChangesTheSkyline()
        {
            Assert.AreNotEqual(HorizonRidge.Height(1f, 0f, 100f, 1), HorizonRidge.Height(1f, 0f, 100f, 2));
        }
    }
}
