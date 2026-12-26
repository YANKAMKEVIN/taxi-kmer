using NUnit.Framework;
using TaxiKmer.Core.Ux;

namespace TaxiKmer.Core.Tests
{
    public class ScreenFitTests
    {
        // Hauteur 1080 : 16:9 = 1920 de large, 19,5:9 = 2340, 4:3 = 1440.
        [TestCase(1920f), TestCase(2340f), TestCase(1440f)]
        public void ClampCenter_KeepsEveryBubbleInsideTheScreen(float screenW)
        {
            const float margin = 16f;
            foreach (var width in new[] { 300f, 520f, 780f })
                for (var x = -200f; x <= screenW + 200f; x += 37f)
                {
                    var c = ScreenFit.ClampCenter(x, width, screenW, margin);
                    Assert.GreaterOrEqual(c - width / 2f, margin - 0.001f, $"x={x} w={width} sort à gauche");
                    Assert.LessOrEqual(c + width / 2f, screenW - margin + 0.001f, $"x={x} w={width} sort à droite");
                }
        }

        [Test]
        public void ClampCenter_LeavesAnInsideElementAlone_AndCentersAnOversizedOne()
        {
            Assert.AreEqual(500f, ScreenFit.ClampCenter(500f, 200f, 1920f, 16f), 0.001f);
            Assert.AreEqual(100f, ScreenFit.ClampCenter(100f, 100f, 400f, 16f), 0.001f);
            Assert.AreEqual(200f, ScreenFit.ClampCenter(10f, 500f, 400f, 16f), 0.001f);
        }
    }
}
