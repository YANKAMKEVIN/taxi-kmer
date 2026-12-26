using System;
using NUnit.Framework;
using TaxiKmer.Core.Ux;

namespace TaxiKmer.Core.Tests
{
    public class SoundCatalogTests
    {
        private static float Peak(float[] d)
        {
            var p = 0f;
            foreach (var v in d) p = Math.Max(p, Math.Abs(v));
            return p;
        }

        private static float Rms(float[] d)
        {
            double sum = 0;
            foreach (var v in d) sum += v * v;
            return (float)Math.Sqrt(sum / d.Length);
        }

        [Test]
        public void Catalog_CoversEveryFamily_WithUniqueNames()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            var families = new System.Collections.Generic.HashSet<SoundFamily>();
            foreach (var s in SoundCatalog.All)
            {
                Assert.IsTrue(names.Add(s.Name), "Nom en double : " + s.Name);
                families.Add(s.Family);
            }
            foreach (SoundFamily f in Enum.GetValues(typeof(SoundFamily))) Assert.IsTrue(families.Contains(f), "Famille sans son : " + f);
            foreach (var needed in new[] { "moteur", "klaxon-taxi", "klaxon-moto", "klaxon-camion", "klaxon-minibus", "rumeur-marche", "marteaux-marche", "pluie", "tonnerre" })
                Assert.IsTrue(names.Contains(needed), "Son attendu absent : " + needed);
        }

        [Test]
        public void EverySound_Exists_HasASaneLength_IsAudible_AndNeverSaturates()
        {
            foreach (var s in SoundCatalog.All)
            {
                var d = s.Make();
                Assert.IsNotNull(d, s.Name);
                var seconds = d.Length / (float)SoundSynth.Rate;
                Assert.GreaterOrEqual(seconds, s.MinSeconds - 0.01f, s.Name + " : trop court");
                Assert.LessOrEqual(seconds, s.MaxSeconds + 0.01f, s.Name + " : trop long");
                var peak = Peak(d);
                Assert.GreaterOrEqual(peak, 0.1f, s.Name + " : inaudible");
                Assert.Less(peak, 0.98f, s.Name + " : sature");
                var rms = Rms(d);
                Assert.GreaterOrEqual(rms, 0.01f, s.Name + " : trop faible en moyenne");
                Assert.LessOrEqual(rms, 0.35f, s.Name + " : trop fort en moyenne");
                foreach (var v in d) Assert.IsTrue(!float.IsNaN(v) && !float.IsInfinity(v), s.Name + " : valeur invalide");
            }
        }

        [Test]
        public void Loops_JoinWithoutAClick_AndOneShots_FadeOut()
        {
            foreach (var s in SoundCatalog.All)
            {
                var d = s.Make();
                var step = 0f;
                for (var i = 1; i < d.Length; i++) step = Math.Max(step, Math.Abs(d[i] - d[i - 1]));
                if (s.Loop)
                {
                    Assert.LessOrEqual(Math.Abs(d[0] - d[d.Length - 1]), step * 1.05f + 1e-4f, s.Name + " : clic au raccord");
                }
                else
                {
                    var tail = 0f;
                    for (var i = d.Length - 100; i < d.Length; i++) tail = Math.Max(tail, Math.Abs(d[i]));
                    Assert.Less(tail, Peak(d) * 0.35f, s.Name + " : ne s'éteint pas");
                }
            }
        }

        [Test]
        public void Synthesis_IsReproducible_ForEverySound()
        {
            foreach (var s in SoundCatalog.All) CollectionAssert.AreEqual(s.Make(), s.Make(), s.Name);
        }

        [Test]
        public void Hornkinds_AreDistinctSounds()
        {
            var taxi = RoadSounds.TaxiHorn();
            Assert.AreNotEqual(RoadSounds.MotoBeep().Length, RoadSounds.TruckHorn().Length);
            Assert.AreNotEqual(RoadSounds.TruckHorn().Length, RoadSounds.MinibusHorn().Length);
            Assert.Greater(taxi.Length, 0);
        }

        [Test]
        public void SoundConfig_ClampsVolumes_AndDefaultsAreSane()
        {
            var c = new SoundConfig();
            foreach (SoundFamily f in Enum.GetValues(typeof(SoundFamily)))
            {
                Assert.GreaterOrEqual(c.Volume(f), 0f);
                Assert.LessOrEqual(c.Volume(f), SoundConfig.MaxVolume);
            }
            c.horn = 9f; c.rain = -3f;
            Assert.AreEqual(SoundConfig.MaxVolume, c.Volume(SoundFamily.Horn));
            Assert.AreEqual(0f, c.Volume(SoundFamily.Rain));
            Assert.Less(c.Volume(SoundFamily.Engine), c.Volume(SoundFamily.Ambience), "Le moteur reste sous l'ambiance par défaut.");
        }
    }
}
