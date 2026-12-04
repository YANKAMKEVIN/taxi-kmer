using System.IO;
using TaxiKmer.Core.World;
using TaxiKmer.Driving;
using TaxiKmer.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TaxiKmer.EditorTools
{
    /// <summary>
    /// Captures de contrôle du monde, sans téléphone : vue de dessus et quelques vues à hauteur de taxi le long
    /// de l'itinéraire. Sortie : build/snapshots/*.png. En ligne de commande (sans -nographics, il faut le GPU) :
    /// Unity -batchmode -projectPath . -executeMethod TaxiKmer.EditorTools.WorldSnapshots.Run -quit
    /// </summary>
    public static class WorldSnapshots
    {
        private const string OutDir = "build/snapshots";

        [MenuItem("Taxi Kmer/Captures du monde")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(WorldSceneSetup.ScenePath, OpenSceneMode.Single);
            var builder = Object.FindFirstObjectByType<WorldBuilder>();
            builder.BuildNow();
            var cam = Camera.main;
            var chase = cam.GetComponent<ChaseCamera>();
            if (chase != null) chase.enabled = false;
            Directory.CreateDirectory(OutDir);

            var xz = builder.Data.route.xz;
            var cum = WorldGeometry.CumulativeLengths(xz);
            var total = cum[cum.Length - 1];

            var fog = RenderSettings.fog;
            RenderSettings.fog = false;
            // Vues de dessus (~170 m de côté) en trois points du trajet.
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 300f;
            foreach (var f in new[] { 0.1f, 0.5f, 0.9f })
            {
                WorldGeometry.SampleAlong(xz, cum, total * f, out var px, out var pz, out _, out _);
                cam.transform.SetPositionAndRotation(new Vector3(px, 150f, pz), Quaternion.Euler(90f, 0f, 0f));
                Capture(cam, $"00-dessus-{Mathf.RoundToInt(total * f)}m");
            }
            RenderSettings.fog = fog;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 800f;

            // Vues à hauteur de taxi : 5 points répartis sur l'itinéraire.
            for (var k = 0; k < 5; k++)
            {
                var d = total * (0.05f + 0.9f * k / 4f);
                WorldGeometry.SampleAlong(xz, cum, d - 12f, out var cx, out var cz, out _, out _);
                WorldGeometry.SampleAlong(xz, cum, d + 25f, out var tx, out var tz, out _, out _);
                var pos = new Vector3(cx, 5f, cz);
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(tx, 1.5f, tz) - pos, Vector3.up));
                Capture(cam, $"{k + 1:00}-{Mathf.RoundToInt(d)}m");
            }
            // Vues de côté depuis la chaussée, vers les façades (à droite puis à gauche), à hauteur de chauffeur.
            for (var k = 0; k < 4; k++)
            {
                var d = total * (0.08f + 0.84f * k / 3f);
                WorldGeometry.SampleAlong(xz, cum, d, out var cx, out var cz, out var dx, out var dz);
                var forward = new Vector3(dx, 0f, dz);
                var right = new Vector3(dz, 0f, -dx);
                var pos = new Vector3(cx, 1.6f, cz);
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward + right * 1.2f, Vector3.up));
                Capture(cam, $"2{k}-cote-droit-{Mathf.RoundToInt(d)}m");
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(forward - right * 1.2f, Vector3.up));
                Capture(cam, $"3{k}-cote-gauche-{Mathf.RoundToInt(d)}m");
            }
            // Taxi au départ (dispensaire de Messassi), vu de derrière comme en jeu.
            var taxi = Object.FindFirstObjectByType<TaxiCar>();
            if (taxi != null)
            {
                taxi.PlaceOnRoute(taxi.startDistance);
                var t = taxi.transform;
                var pivot = t.position + Vector3.up * 1.4f;
                var pos = pivot - t.forward * 7f + Vector3.up * 1.5f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pivot - pos, Vector3.up));
                Capture(cam, "10-taxi-depart");
                pos = t.position + t.forward * 5f + t.right * 3f + Vector3.up * 1.6f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(t.position + Vector3.up * 0.8f - pos, Vector3.up));
                Capture(cam, "11-taxi-avant");
            }
            Debug.Log("[TaxiKmer] Captures écrites dans " + OutDir);
        }

        private static void Capture(Camera cam, string name)
        {
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
