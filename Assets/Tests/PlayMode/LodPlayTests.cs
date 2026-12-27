using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>
    /// Allègement du lot 13 : budget d'objets visibles au niveau Moyen (CI), et planche de près « pièces détaillées / fusionné »
    /// (à la demande, <c>-testFilter Lod_Planche</c>, sortie dans Logs/lod/, assemblée par tools/art/planche_lod.py).
    /// </summary>
    public class LodPlayTests
    {
        /// <summary>
        /// Objets visibles en moyenne sur le parcours de mesure au niveau Moyen, par temps sec : valeur atteinte au lot 13 (227) plus 15 %.
        /// Si ce test échoue, un ajout a multiplié les rendus (pièces non fusionnées, décor par objet) : fusionner, ou relever le budget
        /// en connaissance de cause avec une mesure (docs/tech/mesures-lot13.md).
        /// </summary>
        public const int VisibleObjectBudget = 261;

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.timeScale = 1f;
            var empty = SceneManager.CreateScene("Vide " + System.Guid.NewGuid());
            SceneManager.SetActiveScene(empty);
            var monde = SceneManager.GetSceneByName("Monde");
            if (monde.isLoaded) yield return SceneManager.UnloadSceneAsync(monde);
            StreetView.TitleDone = false;
            SaveService.DirectoryForTests = null;
            RainView.ForcedDry = false;
        }

        private static IEnumerator LoadMoyen(string tag)
        {
            var cfg = QualityView.LoadConfig();
            var moyen = System.Array.FindIndex(cfg.levels, l => l.name == "Moyen");
            Assert.GreaterOrEqual(moyen, 0, "niveau Moyen");
            PlayerPrefs.SetInt(QualityView.PrefKey, moyen);
            SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-" + tag + "-" + System.Guid.NewGuid());
            StreetView.TitleDone = true;
            RainView.ForcedDry = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(1f);
        }

        private static int CountVisible()
        {
            var n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.isVisible && r.GetComponent<MeshFilter>() != null) n++;
            return n;
        }

        [Test]
        public void Simplification_ReduitLesTriangles_EtGardeLaForme()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var source = go.GetComponent<MeshFilter>().sharedMesh;
            var low = MeshSimplify.Cluster(source, 0.25f, sub => false); // la sphère a une coordonnée de texture par sommet : on ne les garde pas
            Object.DestroyImmediate(go);
            Assert.AreNotSame(source, low);
            Assert.Less(low.triangles.Length, source.triangles.Length / 2, "au moins deux fois moins de triangles");
            Assert.Greater(low.triangles.Length, 0);
            Assert.That(low.bounds.size.x, Is.EqualTo(source.bounds.size.x).Within(0.25f), "même encombrement, à une case près");
            Assert.That(low.bounds.size.y, Is.EqualTo(source.bounds.size.y).Within(0.25f));
            Assert.AreSame(source, MeshSimplify.Cluster(source, 0.0001f, sub => false), "gain négligeable : le maillage d'origine est gardé");
            Object.DestroyImmediate(low);
        }

        [Test]
        public void Palette_MemeCouleurMemeCase_CouleursDifferentesCasesDifferentes()
        {
            var red = new Color(0.91f, 0.12f, 0.13f); var blue = new Color(0.11f, 0.12f, 0.93f);
            Assert.AreEqual(PaletteAtlas.Cell(red), PaletteAtlas.Cell(red));
            Assert.AreNotEqual(PaletteAtlas.Cell(red), PaletteAtlas.Cell(blue));
            var uv = PaletteAtlas.Uv(red);
            Assert.That(uv.x, Is.InRange(0f, 1f));
            Assert.AreEqual((PaletteAtlas.Cell(red) + 0.5f) / PaletteAtlas.Size, uv.x, 1e-5f, "centre de la case");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Moyen_ObjetsVisibles_SousLeBudget()
        {
            yield return LoadMoyen("budget");
            Object.FindFirstObjectByType<StreetView>().gameObject.AddComponent<Autopilot>();
            yield return new WaitForSeconds(8f);
            var rt = new RenderTexture(640, 360, 24);
            long total = 0; var samples = 0; var max = 0;
            var t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 30f)
            {
                for (var i = 0; i < 20; i++) yield return null;
                var cam = Camera.main;
                if (cam == null) continue;
                // Sans fenêtre, rien n'est dessiné tout seul : on rend nous-mêmes pour que « isVisible » reflète la caméra du jeu.
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                var n = CountVisible();
                total += n; samples++; max = Mathf.Max(max, n);
            }
            // Chaque véhicule du trafic montre soit ses pièces, soit son rendu unique, jamais les deux ni aucun.
            int vehicles = 0, far = 0;
            foreach (var marker in Object.FindObjectsByType<TrafficVehicleMarker>(FindObjectsSortMode.None))
            {
                var single = marker.transform.Find("Véhicule lointain");
                var body = marker.transform.Find("Carrosserie");
                if (single == null || body == null) continue;
                vehicles++;
                var singleOn = single.GetComponent<MeshRenderer>().enabled;
                Assert.AreNotEqual(singleOn, body.GetComponent<MeshRenderer>().enabled, marker.name + " : pièces ou rendu unique, l'un des deux");
                if (singleOn) far++;
                Assert.AreEqual(1, marker.transform.Find("Décor") != null ? marker.transform.Find("Décor").GetComponentsInChildren<MeshRenderer>().Length : 1, marker.name + " : décor en un seul rendu");
            }
            Assert.Greater(vehicles, 0, "véhicules du trafic avec rendu lointain");
            Debug.Log($"[TaxiKmer] Véhicules du trafic : {vehicles}, dont {far} en rendu unique.");
            Object.Destroy(rt);
            Assert.Greater(samples, 10, "échantillons");
            var mean = total / (float)samples;
            Debug.Log($"[TaxiKmer] Objets visibles à Moyen : moyenne {mean:0}, maximum {max} ({samples} échantillons), budget {VisibleObjectBudget}.");
            Assert.LessOrEqual(mean, VisibleObjectBudget, $"objets visibles en moyenne à Moyen (maximum {max})");
        }

        /// <summary>
        /// Pour chaque sujet proche du taxi (taxi concurrent, voiture, minibus, mototaxi, piéton, passant de la foule) : même image,
        /// même caméra à quelques mètres, d'abord en pièces détaillées puis en version fusionnée. Le temps est figé pendant les prises.
        /// </summary>
        [UnityTest, Explicit("Planche à la demande"), Timeout(600000), Category("Lod")]
        public IEnumerator Lod_Planche_PiecesContreFusion()
        {
            yield return LoadMoyen("lod");
            var view = Object.FindFirstObjectByType<StreetView>();
            view.gameObject.AddComponent<Autopilot>();
            var traffic = Object.FindFirstObjectByType<TrafficView>();
            var dir = Path.Combine(Application.dataPath, "..", "Logs", "lod");
            Directory.CreateDirectory(dir);
            var wanted = new List<string> { "Taxi concurrent", "Voiture", "Minibus", "Mototaxi", "Piéton", "Passant" };
            var done = new List<string>();
            var advance = float.TryParse(System.Environment.GetEnvironmentVariable("TAXI_AVANCE"), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var a) ? a : 750f; // plein jour
            view.Street.Shift.Clock.Advance(advance);
            var t0 = Time.realtimeSinceStartup;
            while (done.Count < wanted.Count && Time.realtimeSinceStartup - t0 < 240f)
            {
                yield return new WaitForSeconds(2f);
                var cam = Camera.main;
                if (cam == null) continue;
                foreach (var name in wanted)
                {
                    if (done.Contains(name)) continue;
                    Transform best = null; var bestD = 60f;
                    foreach (Transform child in traffic.transform)
                        Consider(child, name, cam.transform.position, ref best, ref bestD);
                    var foule = traffic.transform.Find("Foule");
                    if (foule != null) foreach (Transform child in foule) Consider(child, name, cam.transform.position, ref best, ref bestD);
                    if (best == null) continue;
                    // Prise : temps figé, caméra du jeu débranchée, 3/4 avant à hauteur d'yeux.
                    Time.timeScale = 0f;
                    var chase = cam.GetComponent<ChaseCamera>();
                    if (chase != null) chase.enabled = false;
                    var pos0 = cam.transform.position; var rot0 = cam.transform.rotation;
                    var person = name == "Piéton" || name == "Passant";
                    var dist = name == "Minibus" ? 7.5f : person ? 2.6f : name == "Mototaxi" ? 3.6f : 6f;
                    var eye = best.position + (best.forward * 0.8f + best.right * -0.6f).normalized * dist + Vector3.up * (person ? 1.45f : 1.5f);
                    cam.transform.position = eye;
                    cam.transform.rotation = Quaternion.LookRotation(best.position + Vector3.up * (person ? 0.95f : 0.75f) - eye);
                    var file = name.ToLowerInvariant().Replace(' ', '_').Replace("é", "e");
                    foreach (var (forced, suffix) in new[] { (false, "pieces"), (true, "fusion") })
                    {
                        traffic.ForcedLod = forced;
                        yield return null; yield return null; // LateUpdate applique l'état forcé
                        Shoot(cam, Path.Combine(dir, $"{file}_{suffix}.png"));
                    }
                    traffic.ForcedLod = null;
                    cam.transform.SetPositionAndRotation(pos0, rot0);
                    if (chase != null) chase.enabled = true;
                    Time.timeScale = 1f;
                    done.Add(name);
                    yield return null;
                }
            }
            // Vue de conduite, même image : tout détaillé à toute distance (comme avant le lot 13 : pièces, détails de façade sans limite)
            // puis l'état du jeu (fusions selon la distance, détails de façade de près seulement).
            {
                yield return new WaitForSeconds(3f);
                var cam = Camera.main;
                Time.timeScale = 0f;
                var distances = cam.layerCullDistances;
                cam.layerCullDistances = new float[32];
                traffic.ForcedLod = false;
                yield return null; yield return null;
                Shoot(cam, Path.Combine(dir, "rue_pieces.png"));
                cam.layerCullDistances = distances;
                traffic.ForcedLod = null;
                yield return null; yield return null;
                // La foule ne revoit sa distance que toutes les 20 images.
                for (var i = 0; i < 24; i++) yield return null;
                Shoot(cam, Path.Combine(dir, "rue_fusion.png"));
                Time.timeScale = 1f;
            }
            Debug.Log("[TaxiKmer] Planche des fusions : " + string.Join(", ", done));
            Assert.GreaterOrEqual(done.Count, 4, "sujets photographiés : " + string.Join(", ", done));
        }

        private static void Consider(Transform t, string name, Vector3 from, ref Transform best, ref float bestD)
        {
            if (!t.gameObject.activeInHierarchy || t.name != name) return;
            var d = Vector3.Distance(t.position, from);
            if (d < bestD) { bestD = d; best = t; }
        }

        private static void Shoot(Camera cam, string path)
        {
            const int w = 1280, h = 720;
            var rt = RenderTexture.GetTemporary(w, h, 24);
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false;
            cam.aspect = w / (float)h;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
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
