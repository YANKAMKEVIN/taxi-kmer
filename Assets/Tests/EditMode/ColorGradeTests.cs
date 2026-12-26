using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.EditModeTests
{
    public class ColorGradeTests
    {
        private static DayLightState Sun(float elevation) => new DayLightState { Elevation = elevation };

        [Test]
        public void PleinJour_EstNeutre_EtFranc()
        {
            var g = ColorGrade.At(Sun(70f));
            Assert.AreEqual(4f + 6f * ColorGrade.DayGrade, g.Temperature, 0.01f);
            Assert.AreEqual(1f, g.Filter.R, 0.01f);
            Assert.AreEqual(1f, g.Filter.B, 0.01f);
        }

        [Test]
        public void PleinJour_EstPlusLumineux_QueSansEtalonnage()
        {
            var g = ColorGrade.At(Sun(70f));
            Assert.GreaterOrEqual(g.Exposure, 0f, "jamais plus sombre");
            Assert.Greater(g.Saturation, 13f);
            Assert.LessOrEqual(g.Vignette, 0.18f);
            Assert.Greater(g.Filter.R + g.Filter.G + g.Filter.B, 2.95f, "le filtre n'assombrit pas");
        }

        [Test]
        public void PleinJour_OmbresBleuViolet_LumieresJauneChaud()
        {
            var g = ColorGrade.At(Sun(70f));
            Assert.GreaterOrEqual(g.Shadows.B, g.Shadows.R);
            Assert.GreaterOrEqual(g.Highlights.R, g.Highlights.B);
            var night = ColorGrade.At(Sun(-20f));
            Assert.LessOrEqual(night.Exposure, g.Exposure);
        }

        [Test]
        public void SoleilBas_EstPlusChaud_QuePleinJour()
        {
            var noon = ColorGrade.At(Sun(70f));
            var evening = ColorGrade.At(Sun(8f));
            Assert.Greater(evening.Temperature, noon.Temperature + 10f);
            Assert.Less(evening.Filter.B, noon.Filter.B, "le bleu baisse : teinte orangée");
            Assert.Greater(evening.Contrast, noon.Contrast);
        }

        [Test]
        public void Nuit_EstFroide_EtDesaturee()
        {
            var noon = ColorGrade.At(Sun(70f));
            var night = ColorGrade.At(Sun(-20f));
            Assert.Less(night.Temperature, 0f);
            Assert.Less(night.Saturation, noon.Saturation - 20f);
            Assert.Greater(night.Vignette, noon.Vignette);
        }

        [Test]
        public void Continu_SansSaut_SurToutLeJour()
        {
            var prev = ColorGrade.At(Sun(-30f));
            for (var e = -29f; e <= 80f; e += 1f)
            {
                var g = ColorGrade.At(Sun(e));
                Assert.Less(System.Math.Abs(g.Temperature - prev.Temperature), 6f, "pas de saut de chaleur à " + e + "°");
                Assert.Less(System.Math.Abs(g.Saturation - prev.Saturation), 6f, "pas de saut de saturation à " + e + "°");
                prev = g;
            }
        }
    }
}
