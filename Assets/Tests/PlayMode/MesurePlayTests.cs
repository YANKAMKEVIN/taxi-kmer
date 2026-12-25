using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>
    /// Mesure sur le Mac (sans téléphone) : le pilote automatique conduit 30 s et sonde la mémoire allouée par section de
    /// <see cref="StreetView"/> (<see cref="AllocProbe"/>). Explicite : lancé à la main, pas par la CI
    /// (<c>-testFilter Mesure</c>). Rapport dans <c>Logs/mesure/allocations.txt</c> ; les chiffres de l'éditeur sont plus
    /// gros que ceux du téléphone, seul le classement des sections compte.
    /// </summary>
    public class MesurePlayTests
    {
        [UnityTest, Explicit("Mesure à la demande"), Timeout(300000), Category("Mesure")]
        public IEnumerator Allocations_ParSectionDeStreetView()
        {
            var dir = Path.Combine(Path.GetTempPath(), "taxikmer-mesure-" + System.Guid.NewGuid());
            SaveService.DirectoryForTests = dir;
            StreetView.TitleDone = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(1f);
            var view = Object.FindFirstObjectByType<StreetView>();
            view.gameObject.AddComponent<Autopilot>();
            yield return new WaitForSeconds(8f); // chauffe
            AllocProbe.Reset();
            AllocProbe.Enabled = true;
            var frames = 0;
            var gcStart = System.GC.CollectionCount(0);
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f)
            {
                frames++;
                yield return null;
            }
            AllocProbe.Enabled = false;
            var sb = new StringBuilder();
            sb.AppendLine($"{frames} images en 30 s, {System.GC.CollectionCount(0) - gcStart} ramassages");
            sb.AppendLine(AllocProbe.Report().Replace(" ; ", "\n"));
            var outDir = Path.Combine(Application.dataPath, "..", "Logs", "mesure");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "allocations.txt"), sb.ToString());
            SaveService.DirectoryForTests = null;
            StreetView.TitleDone = false;
            Assert.Greater(frames, 100);
        }
    }
}
