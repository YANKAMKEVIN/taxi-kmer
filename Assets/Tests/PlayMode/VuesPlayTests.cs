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
            var chase0 = cam.GetComponent<ChaseCamera>();
            if (chase0 != null) chase0.enabled = false;
            cam.transform.rotation = Quaternion.Euler(-28f, cam.transform.eulerAngles.y, 0f);
            yield return null;
            var nuages = GameObject.Find("Nuages");
            Debug.Log("[Vues] nuages=" + (nuages != null) + (nuages != null ? " actif=" + nuages.activeInHierarchy + " pos=" + nuages.transform.position + " echelle=" + nuages.transform.localScale + " visible=" + nuages.GetComponent<MeshRenderer>().isVisible + " far=" + cam.farClipPlane + " qualite=" + UnityEngine.QualitySettings.names[UnityEngine.QualitySettings.GetQualityLevel()] : ""));
            Shoot(cam, Path.Combine(dir, tag + "_ciel.png")); // vérification des nuages : caméra relevée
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
            // TAXI_ROUTE_M : une prise de plus en roulant, sur la route à cette distance (m) du départ, caméra de poursuite.
            if (float.TryParse(System.Environment.GetEnvironmentVariable("TAXI_ROUTE_M"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var along))
            {
                var street = Object.FindFirstObjectByType<StreetView>();
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var xz = (float[])typeof(StreetView).GetField("_xz", flags).GetValue(street);
                var cum = (float[])typeof(StreetView).GetField("_cum", flags).GetValue(street);
                TaxiKmer.Core.World.WorldGeometry.SampleAlong(xz, cum, along, out var px, out var pz, out var dx, out var dz);
                // Une file à droite de l'axe, cap le long de la route.
                var rb = taxi.GetComponent<Rigidbody>();
                var pos = new Vector3(px + dz * 1.8f, 0.6f, pz - dx * 1.8f);
                rb.position = pos;
                rb.rotation = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
                rb.linearVelocity = new Vector3(dx, 0f, dz) * 8f;
                if (chase != null) chase.enabled = true;
                yield return new WaitForSeconds(2.5f);
                cam.transform.position = taxi.transform.position - taxi.transform.forward * 7f + taxi.transform.right * 1.2f + Vector3.up * 2.6f;
                cam.transform.rotation = Quaternion.LookRotation(taxi.transform.position + taxi.transform.forward * 12f + Vector3.up * 0.5f - cam.transform.position);
                if (chase != null) chase.enabled = false;
                yield return null;
                Shoot(cam, Path.Combine(dir, tag + "_route.png"));
            }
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
