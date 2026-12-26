using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class MarketGoodsTests
    {
        [TestCase(0, CitySlot.GoodsRed)]
        [TestCase(1, CitySlot.GoodsGreen)]
        [TestCase(2, CitySlot.GoodsOrange)]
        [TestCase(3, CitySlot.GoodsOrange)]
        public void ChaqueSorte_DessineDansSaCouleur(int kind, CitySlot slot)
        {
            var set = new MeshSet();
            MarketGoods.OnTable(set, kind, 3, 10f, 0.835f, 20f, 1f, 0f);
            Assert.Greater(set[slot].TriangleCount, 10, "des formes dans le matériau " + slot);
        }

        [Test]
        public void LesTissus_UtilisentLesCouleursDesParasols()
        {
            var set = new MeshSet();
            MarketGoods.OnTable(set, 4, 0, 0f, 0.8f, 0f, 1f, 0f);
            var triangles = 0;
            for (var s = PropBuilder.Umbrella0; s < PropBuilder.Umbrella0 + 3; s++) triangles += set.Get(s).TriangleCount;
            Assert.Greater(triangles, 20);
        }

        [Test]
        public void TousLesObjets_RestentPetitsEtLegers()
        {
            for (var kind = 0; kind < MarketGoods.Kinds; kind++)
            {
                var set = new MeshSet();
                MarketGoods.OnTable(set, kind, 5, 100f, 1f, 200f, 0f, 1f);
                var total = 0;
                for (var slot = 0; slot < 46; slot++)
                {
                    var m = set.Get(slot);
                    total += m.TriangleCount;
                    foreach (var v in m.Vertices)
                    {
                        Assert.That(System.Math.Abs(v.X - 100f), Is.LessThan(0.5f), "sorte " + kind);
                        Assert.That(System.Math.Abs(v.Z - 200f), Is.LessThan(0.5f), "sorte " + kind);
                        Assert.That(v.Y, Is.InRange(0.99f, 1.4f), "sorte " + kind);
                    }
                }
                Assert.Less(total, 400, "budget de triangles par objet, sorte " + kind);
            }
        }

        [Test]
        public void SacDeRiz_PoseAuSol_EtSEmpile()
        {
            var one = new MeshSet(); MarketGoods.RiceSack(one, 0f, 0f, 1f, 0f, 0);
            var two = new MeshSet(); MarketGoods.RiceSack(two, 0f, 0f, 1f, 0f, 1);
            Assert.Greater(two[CitySlot.GoodsBeige].TriangleCount, one[CitySlot.GoodsBeige].TriangleCount);
            foreach (var v in one[CitySlot.GoodsBeige].Vertices) Assert.GreaterOrEqual(v.Y, -0.001f);
        }
    }
}
