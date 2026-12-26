using System.Collections;
using System.IO;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>Une partie sous la pluie : le son de la pluie monte, le tonnerre se joue, la pluie et le sol mouillé existent, sans aucune erreur.</summary>
    public class PluiePlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator SousLaPluie_SonsEtImagesSansErreur()
        {
            SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-pluie-" + System.Guid.NewGuid());
            StreetView.TitleDone = true;
            RainView.Forced = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(6f);
            var street = Object.FindFirstObjectByType<StreetView>();
            Assert.IsNotNull(street.Ambience, "l'ambiance sonore existe");
            street.Ambience.ThunderSoon(0.1f);
            yield return new WaitForSeconds(4f);
            Assert.Greater(street.Ambience.RainLevel, 0.9f, "le son de la pluie est monté");
            Assert.GreaterOrEqual(street.Ambience.Thunders, 1, "un coup de tonnerre a été joué");
            var rain = Object.FindFirstObjectByType<RainView>();
            Assert.IsNotNull(rain);
            Assert.Greater(rain.Level, 0.9f, "la pluie visible est montée");
            var drops = GameObject.Find("Traînées de pluie").GetComponent<ParticleSystem>();
            Assert.Greater(drops.particleCount, 100, "des gouttes tombent");
            RainView.Forced = false;
        }

        [TearDown]
        public void Reset()
        {
            RainView.Forced = false;
            StreetView.TitleDone = false;
            SaveService.DirectoryForTests = null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            var empty = SceneManager.CreateScene("Vide " + System.Guid.NewGuid());
            SceneManager.SetActiveScene(empty);
            var monde = SceneManager.GetSceneByName("Monde");
            if (monde.isLoaded) yield return SceneManager.UnloadSceneAsync(monde);
        }
    }
}
