using System.Collections;
using System.IO;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>
    /// Captures avant/après de direction artistique, à la main (<c>-testFilter Vues</c>, jamais par la CI) : le taxi posé
    /// au départ, une vue de conduite (caméra du jeu) et une vue 3/4 du taxi, au format téléphone paysage. Étiquette du
    /// jeu de captures dans la variable d'environnement TAXI_VUES (« avant », « apres »), sortie dans Logs/vues/.
    /// </summary>
    public class VuesPlayTests
    {
        [UnityTest, Explicit("Captures à la demande"), Timeout(300000), Category("Vues")]
        public IEnumerator Captures_ConduiteEtTroisQuarts()
        {
            var tag = System.Environment.GetEnvironmentVariable("TAXI_VUES") ?? "vue";
            var dir = Path.Combine(Application.dataPath, "..", "Logs", "vues");
            Directory.CreateDirectory(dir);
            SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-vues-" + System.Guid.NewGuid());
            StreetView.TitleDone = true;
            PlayerPrefs.DeleteKey(ChaseCamera.PrefKey); // vue extérieure
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(6f);
            // TAXI_AVANCE : secondes réelles de journée à faire passer avant la prise (750 s ≈ 11 h, plein jour).
            var advance = float.TryParse(System.Environment.GetEnvironmentVariable("TAXI_AVANCE"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 0f;
            if (advance > 0f) Object.FindFirstObjectByType<StreetView>().Street.Shift.Clock.Advance(advance);
            yield return new WaitForSeconds(1f);
            var taxi = Object.FindFirstObjectByType<TaxiCar>();
            var cam = Camera.main;
            Shoot(cam, Path.Combine(dir, tag + "_conduite.png"));
            // 3/4 avant gauche, à hauteur d'yeux, le taxi seul au premier plan.
            var chase = cam.GetComponent<ChaseCamera>();
            if (chase != null) chase.enabled = false;
            var t = taxi.transform;
            cam.transform.position = t.position + t.right * -3.6f + t.forward * 4.4f + Vector3.up * 1.5f;
            cam.transform.rotation = Quaternion.LookRotation(t.position + Vector3.up * 0.7f - cam.transform.position);
            yield return null;
            Shoot(cam, Path.Combine(dir, tag + "_trois_quarts.png"));
            cam.transform.position = t.position + t.right * 5.2f + t.forward * -3.2f + Vector3.up * 1.3f;
            cam.transform.rotation = Quaternion.LookRotation(t.position + Vector3.up * 0.7f - cam.transform.position);
            yield return null;
            Shoot(cam, Path.Combine(dir, tag + "_arriere_droit.png"));
            SaveService.DirectoryForTests = null;
            StreetView.TitleDone = false;
            Assert.IsTrue(File.Exists(Path.Combine(dir, tag + "_conduite.png")));
        }

        private static void Shoot(Camera cam, string path)
        {
            const int w = 1560, h = 720;
            var rt = RenderTexture.GetTemporary(w, h, 24);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false; // le monde seul
            var aspect = cam.aspect;
            cam.aspect = w / (float)h;
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;
            cam.ResetAspect();
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = true;
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
