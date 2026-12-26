using System.Collections;
using System.IO;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>Captures de l'interface complète (titre, conduite, bilan) à la main : <c>-testFilter UiVues</c>, étiquette TAXI_VUES.</summary>
    public class UiVuesPlayTests
    {
        [UnityTest, Explicit("Captures à la demande"), Timeout(300000), Category("UiVues")]
        public IEnumerator Captures_Titre_Conduite_Bilan()
        {
            var tag = System.Environment.GetEnvironmentVariable("TAXI_VUES") ?? "ui";
            var dir = Path.Combine(Application.dataPath, "..", "Logs", "vues");
            Directory.CreateDirectory(dir);
            SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-ui-" + System.Guid.NewGuid());
            Debug.Log("[UiVues] start");
            // Écran titre : le temps y est en pause, donc attentes en temps réel.
            StreetView.TitleDone = false;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSecondsRealtime(3f);
            yield return Grab(Path.Combine(dir, tag + "_titre.png"));
            StreetView.TitleDone = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSecondsRealtime(4f);
            var view = Object.FindFirstObjectByType<StreetView>();
            view.Street.Shift.Clock.Advance(300f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Grab(Path.Combine(dir, tag + "_conduite_hud.png"));
            var ledger = view.Street.Shift.Ledger;
            ledger.AddFare(7400);
            ledger.AddDistance(52000f);
            view.Street.Shift.Clock.Advance(1e6f);
            yield return new WaitForSecondsRealtime(7f);
            yield return Grab(Path.Combine(dir, tag + "_bilan.png"));
            // Pause et réglages d'une journée neuve.
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSecondsRealtime(4f);
            view = Object.FindFirstObjectByType<StreetView>();
            var menu = (TaxiKmer.Core.Ux.GameMenu)typeof(StreetView).GetField("_menu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(view);
            menu.Pause();
            yield return new WaitForSecondsRealtime(1f);
            yield return Grab(Path.Combine(dir, tag + "_pause.png"));
            menu.OpenSettings();
            yield return new WaitForSecondsRealtime(1f);
            yield return Grab(Path.Combine(dir, tag + "_reglages.png"));
            SaveService.DirectoryForTests = null;
            StreetView.TitleDone = false;
        }

        /// <summary>Monde et interface ensemble : les canevas passent un instant en « caméra d'écran » pour être rendus dans la texture.</summary>
        private static IEnumerator Grab(string path)
        {
            yield return null;
            int w = Screen.width, h = Screen.height; // taille réelle de l'écran : les interfaces se calent sur Screen.height
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var modes = new System.Collections.Generic.List<(Canvas c, RenderMode m, Camera cam, float d)>();
            foreach (var c in canvases)
            {
                if (!c.isRootCanvas) continue;
                modes.Add((c, c.renderMode, c.worldCamera, c.planeDistance));
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = cam;
                c.planeDistance = cam.nearClipPlane + 0.5f;
            }
            var rt = RenderTexture.GetTemporary(w, h, 24);
            var aspect = cam.aspect;
            cam.aspect = w / (float)h;
            var previous = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = previous;
            cam.ResetAspect();
            foreach (var (c, m, wc, d) in modes) { c.renderMode = m; c.worldCamera = wc; c.planeDistance = d; }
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
