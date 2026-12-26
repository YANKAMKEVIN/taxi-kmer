using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class PersonLookTests
    {
        [Test]
        public void TousLesLooks_DonnentDesValeursValides()
        {
            for (var look = -50; look < 5000; look++)
            {
                var o = PersonLook.Outfit(look);
                Assert.That(o, Is.InRange(0, PersonLook.Outfits - 1));
                Assert.That(PersonLook.Hairstyle(look, o), Is.InRange(0, PersonLook.Hairstyles - 1));
            }
        }

        [Test]
        public void PassagerDeMoto_NaJamaisDePagneNiDeBoubou()
        {
            for (var look = 0; look < 600; look++) Assert.AreEqual(0, PersonLook.Outfit(look * 3 + 1));
        }

        [Test]
        public void TousLesChoix_SeRencontrentSurUneFoule()
        {
            var outfits = new bool[PersonLook.Outfits];
            var hairs = new bool[PersonLook.Hairstyles];
            for (var look = 0; look < 400; look++)
            {
                var o = PersonLook.Outfit(look);
                outfits[o] = true; hairs[PersonLook.Hairstyle(look, o)] = true;
            }
            foreach (var b in outfits) Assert.IsTrue(b);
            foreach (var b in hairs) Assert.IsTrue(b);
        }

        [Test]
        public void FoulardAvecPagne_CasquetteSansPagne()
        {
            for (var look = 0; look < 600; look++)
            {
                var o = PersonLook.Outfit(look);
                var h = PersonLook.Hairstyle(look, o);
                if (h == 4) Assert.AreEqual(1, o);
                if (h == 2) Assert.AreNotEqual(1, o);
            }
        }
    }
}
