using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>
    /// Coût de la scène sur le Mac, par niveau de qualité (<c>-testFilter Perf</c>, à la main, jamais par la CI) : 60 s de pilote
    /// automatique avec trafic, après 8 s de chauffe ; temps d'image moyen et au 95e centile, appels de dessin, triangles, passes de
    /// matériau, particules vivantes, et les plus gros groupes de triangles de la scène. Variables : TAXI_PLUIE=1 (pluie forcée),
    /// TAXI_TAG (nom du rapport). Ce N'EST PAS une mesure de téléphone : le Mac et son GPU sont bien plus rapides ; seule la comparaison
    /// entre niveaux et entre versions compte. Rapport : Logs/mesure/perf_&lt;tag&gt;.txt.
    /// </summary>
    public class PerfPlayTests
    {
        [UnityTearDown]
        public IEnumerator Unload()
        {
            var empty = SceneManager.CreateScene("Vide " + System.Guid.NewGuid());
            SceneManager.SetActiveScene(empty);
            var monde = SceneManager.GetSceneByName("Monde");
            if (monde.isLoaded) yield return SceneManager.UnloadSceneAsync(monde);
            StreetView.TitleDone = false;
            SaveService.DirectoryForTests = null;
            SetRain(false);
            TaxiKmer.Core.World.PostFxSwitch.Mode = null;
            SetStatic("ForcedDry", false);
        }

        private static void SetStatic(string name, bool on)
        {
            var t = typeof(StreetView).Assembly.GetType("TaxiKmer.Driving.RainView");
            t?.GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.SetValue(null, on);
        }

        private static void SetRain(bool on)
        {
            var t = typeof(StreetView).Assembly.GetType("TaxiKmer.Driving.RainView");
            var f = t?.GetField("Forced", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            f?.SetValue(null, on);
        }

        [UnityTest, Explicit("Mesure à la demande"), Timeout(1500000), Category("Perf")]
        public IEnumerator Cout_ParNiveauDeQualite()
        {
            var tag = System.Environment.GetEnvironmentVariable("TAXI_TAG") ?? "perf";
            var rain = System.Environment.GetEnvironmentVariable("TAXI_PLUIE") == "1";
            var sb = new StringBuilder();
            sb.AppendLine($"# {tag} ; pluie={rain} ; Mac, pas téléphone");
            foreach (var level in (System.Environment.GetEnvironmentVariable("TAXI_NIVEAUX") ?? "Bas,Moyen,Haut").Split(','))
            {
                var cfg = QualityView.LoadConfig();
                var gameLevel = System.Array.FindIndex(cfg.levels, l => l.name == level);
                Assert.GreaterOrEqual(gameLevel, 0, "niveau " + level);
                PlayerPrefs.SetInt(QualityView.PrefKey, gameLevel);
                SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-perf-" + System.Guid.NewGuid());
                StreetView.TitleDone = true;
                SetRain(rain);
                TaxiKmer.Core.World.PostFxSwitch.Mode = System.Environment.GetEnvironmentVariable("TAXI_POST_MODE");
                SetStatic("ForcedDry", !rain);
                SceneManager.LoadScene("Monde");
                yield return null;
                yield return new WaitForSeconds(1f);
                var view = Object.FindFirstObjectByType<StreetView>();
                view.gameObject.AddComponent<Autopilot>();
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 1000; // sans limite : on mesure le coût, pas la cadence visée
                yield return new WaitForSeconds(8f);
                var visGroups = new Dictionary<string, long>(); var visSamples = 0;
                var dt = new List<float>(); var vis = new List<long>(); var tr = new List<long>(); var parts = new List<int>();
                var rt = new RenderTexture(1280, 720, 24);
                var px = new Texture2D(1, 1);
                var sw = new System.Diagnostics.Stopwatch();
                var t0 = Time.realtimeSinceStartup;
                var systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
                var frame = 0;
                while (Time.realtimeSinceStartup - t0 < 60f)
                {
                    yield return null;
                    frame++;
                    var cam = Camera.main;
                    float render = 0f;
                    if (cam != null)
                    {
                        // Le rendu en lot sans fenêtre ne dessine rien tout seul : on rend nous-mêmes, puis on relit un pixel
                        // pour attendre la fin du travail du GPU. Temps d'image = simulation + rendu synchrone.
                        sw.Restart();
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        px.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                        RenderTexture.active = null;
                        cam.targetTexture = null;
                        render = (float)sw.Elapsed.TotalMilliseconds;
                    }
                    dt.Add(Time.unscaledDeltaTime * 1000f + render);
                    if (frame % 30 == 0)
                    {
                        systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
                        long n = 0, ntri = 0;
                        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                        {
                            if (!r.isVisible) continue;
                            var mf = r.GetComponent<MeshFilter>();
                            if (mf == null || mf.sharedMesh == null) continue;
                            var gname = new string(r.gameObject.name.Where(c => !char.IsDigit(c)).ToArray()).Trim();
                            visGroups[gname] = visGroups.TryGetValue(gname, out var gv) ? gv + 1 : 1;
                            n++; for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) ntri += mf.sharedMesh.GetIndexCount(i) / 3;
                        }
                        vis.Add(n); tr.Add(ntri); visSamples++;
                        var pc = 0; foreach (var s in systems) if (s != null) pc += s.particleCount;
                        parts.Add(pc);
                    }
                }
                Object.Destroy(rt);
                dt.Sort();
                double Mean(IEnumerable<long> v) => v.Count() == 0 ? 0 : v.Average();
                sb.AppendLine($"[{level}] images={dt.Count} ms_moy={dt.Average():0.00} ms_p95={dt[(int)(dt.Count * 0.95)]:0.00} " +
                    $"objets_visibles_moy={vis.Average():0} tris_visibles_moy={tr.Average():0} particules_moy={parts.Average():0} particules_max={parts.Max()} systemes={systems.Length}");
                sb.AppendLine($"[{level}] visibles par nom (moyenne par image) : " + string.Join(" ; ", visGroups.OrderByDescending(kv => kv.Value).Take(14).Select(kv => $"{kv.Key}={kv.Value / (double)System.Math.Max(1, visSamples):0.0}")));
                // Plus gros groupes de triangles de la scène (géométrie active, à l'instant de la mesure).
                var groups = new Dictionary<string, long>();
                long total = 0;
                foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    long n = 0; for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) n += mf.sharedMesh.GetIndexCount(i) / 3;
                    var name = new string(mr.gameObject.name.Where(c => !char.IsDigit(c)).ToArray()).Trim();
                    groups[name] = groups.TryGetValue(name, out var g) ? g + n : n; total += n;
                }
                sb.AppendLine($"[{level}] triangles_scene={total} ; " + string.Join(" ; ", groups.OrderByDescending(kv => kv.Value).Take(10).Select(kv => $"{kv.Key}={kv.Value}")));
                var vide = SceneManager.CreateScene("Vide " + System.Guid.NewGuid());
                SceneManager.SetActiveScene(vide);
                var monde = SceneManager.GetSceneByName("Monde");
                if (monde.isLoaded) yield return SceneManager.UnloadSceneAsync(monde);
                StreetView.TitleDone = false;
            }
            var outDir = Path.Combine(Application.dataPath, "..", "Logs", "mesure");
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "perf_" + tag + ".txt"), sb.ToString());
            Assert.Pass();
        }
    }
}
