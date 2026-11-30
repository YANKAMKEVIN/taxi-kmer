using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class CockpitBuilderTests
    {
        [Test]
        public void Cockpit_InsideTheBody_DriverOnTheLeft_WheelInFront()
        {
            var set = CockpitBuilder.Build();
            var all = set.Slots.SelectMany(kv => kv.Value.Vertices).ToList();
            Assert.LessOrEqual(all.Max(v => System.Math.Abs(v.X)), 0.9f, "Dans la largeur du taxi");
            Assert.LessOrEqual(all.Max(v => v.Y), 1.5f, "Sous le toit");
            Assert.Less(CockpitBuilder.DriverEye.X, 0f, "Chauffeur à gauche (on roule à droite au Cameroun)");
            Assert.Greater(CockpitBuilder.WheelCenter.Z, CockpitBuilder.DriverEye.Z, "Volant devant le chauffeur");
            Assert.AreEqual(CockpitBuilder.DriverEye.X, CockpitBuilder.WheelCenter.X, 1e-4f, "Volant en face du chauffeur");
            Assert.Greater(set.Get(CockpitBuilder.Seat).TriangleCount, 0);
            Assert.Greater(CockpitBuilder.Wheel().TriangleCount, 40, "Jante, moyeu, branches");
        }

        [Test]
        public void Beam_HasFourSides_AndSkipsZeroLength()
        {
            var m = new MeshData();
            CockpitBuilder.Beam(m, new Vec3(0, 0, 0), new Vec3(0, 1, 1), 0.1f);
            Assert.AreEqual(8, m.TriangleCount);
            CockpitBuilder.Beam(m, new Vec3(1, 1, 1), new Vec3(1, 1, 1), 0.1f);
            Assert.AreEqual(8, m.TriangleCount);
        }
    }
}
