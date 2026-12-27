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
            RestoreScale();
        }

        private static float s_scale = -1f, s_shadow = -1f;
        // L'assemblage de tests ne référence pas URP : échelle de rendu de l'asset courant par réflexion.
        private static System.Reflection.PropertyInfo ScaleProperty() => QualitySettings.renderPipeline.GetType().GetProperty("renderScale");
        private static void RestoreScale()
        {
            if (s_shadow >= 0f) { QualitySettings.renderPipeline.GetType().GetProperty("shadowDistance").SetValue(QualitySettings.renderPipeline, s_shadow); s_shadow = -1f; }
            if (s_scale < 0f) return;
            ScaleProperty().SetValue(QualitySettings.renderPipeline, s_scale);
            s_scale = -1f;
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
            // TAXI_NIVEAUX : liste de niveaux, chacun avec un mode d'effets facultatif (« Moyen:none ») ; un niveau peut être répété
            // (« Moyen,Moyen,Moyen » = trois séries dans le même lancement, donc dans les mêmes conditions de charge du Mac).
            foreach (var spec in (System.Environment.GetEnvironmentVariable("TAXI_NIVEAUX") ?? "Bas,Moyen,Haut").Split(','))
            {
                var level = spec.Split(':')[0];
                var postMode = spec.Contains(":") && spec.Split(':')[1] != "" ? spec.Split(':')[1] : System.Environment.GetEnvironmentVariable("TAXI_POST_MODE");
                var cfg = QualityView.LoadConfig();
                var gameLevel = System.Array.FindIndex(cfg.levels, l => l.name == level);
                Assert.GreaterOrEqual(gameLevel, 0, "niveau " + level);
                PlayerPrefs.SetInt(QualityView.PrefKey, gameLevel);
                SaveService.DirectoryForTests = Path.Combine(Path.GetTempPath(), "taxikmer-perf-" + System.Guid.NewGuid());
                StreetView.TitleDone = true;
                SetRain(rain);
                TaxiKmer.Core.World.PostFxSwitch.Mode = postMode;
                SetStatic("ForcedDry", !rain);
                SceneManager.LoadScene("Monde");
                yield return null;
                yield return new WaitForSeconds(1f);
                var view = Object.FindFirstObjectByType<StreetView>();
                view.gameObject.AddComponent<Autopilot>();
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 1000; // sans limite : on mesure le coût, pas la cadence visée
                // Expérience facultative (3e champ, « Moyen::Objets de rue+ombres ») : objets désactivés par leur nom, « ombres » (soleil sans
                // ombres portées), « particules » (systèmes arrêtés) : pour attribuer le coût, jamais pour une mesure de référence.
                var exp = spec.Split(':').Length > 2 ? spec.Split(':')[2] : "";
                foreach (var what in exp.Split('+'))
                {
                    if (what == "") continue;
                    if (what == "ombres") { foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.shadows = LightShadows.None; continue; }
                    if (what == "echelle") // rendu à 40 % de la résolution : si le temps chute, le coût est dans les pixels (remis en fin de série)
                    {
                        if (s_scale < 0f) s_scale = (float)ScaleProperty().GetValue(QualitySettings.renderPipeline);
                        ScaleProperty().SetValue(QualitySettings.renderPipeline, 0.4f); continue;
                    }
                    if (what.StartsWith("so=")) // ce groupe ne projette plus d'ombre
                    {
                        var g = GameObject.Find(what.Substring(3));
                        if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                        else sb.AppendLine($"[{spec}] objet introuvable : {what}");
                        continue;
                    }
                    if (what.StartsWith("sd=")) // distance des ombres (m), remise en fin de série
                    {
                        var prop = QualitySettings.renderPipeline.GetType().GetProperty("shadowDistance");
                        if (s_shadow < 0f) s_shadow = (float)prop.GetValue(QualitySettings.renderPipeline);
                        prop.SetValue(QualitySettings.renderPipeline, float.Parse(what.Substring(3), System.Globalization.CultureInfo.InvariantCulture)); continue;
                    }
                    if (what == "trafic" || what == "trafic-foule") // véhicules et piétons (et la foule) retirés de l'image
                    {
                        var tv = Object.FindFirstObjectByType<TrafficView>();
                        tv.enabled = false;
                        foreach (Transform child in tv.transform)
                            if (child.GetComponent<TrafficVehicleMarker>() != null || child.GetComponent<PedestrianMarker>() != null || (what == "trafic-foule" && child.name == "Foule")) child.gameObject.SetActive(false);
                        continue;
                    }
                    if (what == "particules") { foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.gameObject.SetActive(false); continue; }
                    var target = GameObject.Find(what);
                    if (target != null) target.SetActive(false); else sb.AppendLine($"[{spec}] objet introuvable : {what}");
                }
                yield return new WaitForSeconds(8f);
                var visGroups = new Dictionary<string, long>(); var visSamples = 0;
                var matGroups = new Dictionary<string, long>(); var matCounts = new List<long>(); var variantCounts = new List<long>();
                var detail = System.Environment.GetEnvironmentVariable("TAXI_DETAIL") == "1"; // recensement fin : « objet < parent », 60 premiers
                var dt = new List<float>(); var renders = new List<float>(); var subs = new List<long>(); var subGroups = new Dictionary<string, long>(); var vis = new List<long>(); var tr = new List<long>(); var parts = new List<int>();
                var frames = new List<float>(); // image entière seule (sans recompter le rendu) : médiane et 10e centile, moins sensibles à la charge du Mac
                var rt = new RenderTexture(1280, 720, 24);
                var px = new Texture2D(1, 1);
                var sw = new System.Diagnostics.Stopwatch();
                var t0 = Time.realtimeSinceStartup;
                var systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
                var frame = 0;
                var duree = float.TryParse(System.Environment.GetEnvironmentVariable("TAXI_DUREE"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var du) ? du : 60f; // essais d'attribution : plus court
                // Compteurs du moteur (s'ils répondent en mode lot) : appels de dessin, changements de passe, lots, triangles et sommets réels.
                var counters = new[] { "Draw Calls Count", "SetPass Calls Count", "Batches Count", "Triangles Count", "Vertices Count", "Shadow Casters Count" };
                var recs = counters.Select(c => Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, c)).ToArray();
                var recSum = new double[recs.Length]; var recN = 0;
                while (Time.realtimeSinceStartup - t0 < duree)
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
                    frames.Add(Time.unscaledDeltaTime * 1000f);
                    for (var ri = 0; ri < recs.Length; ri++) recSum[ri] += recs[ri].Valid ? recs[ri].LastValue : 0; recN++;
                    renders.Add(render);
                    if (frame % 30 == 0)
                    {
                        systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
                        long n = 0, ntri = 0, nsub = 0;
                        var frameMats = new HashSet<int>(); var frameVariants = new HashSet<string>();
                        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                        {
                            if (!r.isVisible) continue;
                            var mf = r.GetComponent<MeshFilter>();
                            if (mf == null || mf.sharedMesh == null) continue;
                            var gname = new string(r.gameObject.name.Where(c => !char.IsDigit(c)).ToArray()).Trim();
                            if (detail && r.transform.parent != null) gname += " < " + new string(r.transform.parent.name.Where(c => !char.IsDigit(c)).ToArray()).Trim();
                            visGroups[gname] = visGroups.TryGetValue(gname, out var gv) ? gv + 1 : 1;
                            // Sous-maillages dessinés (un par matériau) : plus proche du nombre d'appels de dessin que le nombre d'objets.
                            var sm = System.Math.Min(mf.sharedMesh.subMeshCount, r.sharedMaterials.Length); nsub += sm;
                            var parent = r.transform.parent != null ? new string(r.transform.parent.name.Where(c => !char.IsDigit(c)).ToArray()).Trim() : "(racine)";
                            subGroups[parent] = subGroups.TryGetValue(parent, out var sg) ? sg + sm : sm;
                            // Matériaux vus : par instance (ce qui casse les lots) et par variante de shader (ce qui change la passe).
                            var mats = r.sharedMaterials;
                            for (var mi = 0; mi < sm; mi++)
                            {
                                var m = mats[mi]; if (m == null) continue;
                                frameMats.Add(m.GetInstanceID());
                                var variant = m.shader.name + " {" + string.Join(",", m.shaderKeywords.OrderBy(k => k)) + "} q" + m.renderQueue + (r.HasPropertyBlock() ? " +bloc" : "");
                                frameVariants.Add(variant);
                                var mk = new string(m.name.Where(c => !char.IsDigit(c)).ToArray()).Trim() + " | " + variant;
                                matGroups[mk] = matGroups.TryGetValue(mk, out var mg) ? mg + 1 : 1;
                            }
                            n++; for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) ntri += mf.sharedMesh.GetIndexCount(i) / 3;
                        }
                        vis.Add(n); tr.Add(ntri); subs.Add(nsub); visSamples++;
                        matCounts.Add(frameMats.Count); variantCounts.Add(frameVariants.Count);
                        var pc = 0; foreach (var s in systems) if (s != null) pc += s.particleCount;
                        parts.Add(pc);
                    }
                }
                RestoreScale();
                Object.Destroy(rt);
                dt.Sort();
                frames.Sort(); renders.Sort();
                sb.AppendLine($"[{spec}] image_p10={frames[(int)(frames.Count * 0.10)]:0.00} image_p50={frames[frames.Count / 2]:0.00} rendu_p10={renders[(int)(renders.Count * 0.10)]:0.00} rendu_p50={renders[renders.Count / 2]:0.00}");
                sb.AppendLine($"[{spec}] images={dt.Count} ms_moy={dt.Average():0.00} ms_p95={dt[(int)(dt.Count * 0.95)]:0.00} rendu_seul_moy={renders.Average():0.00} " +
                    $"objets_visibles_moy={vis.Average():0} sous_maillages_visibles_moy={subs.Average():0} tris_visibles_moy={tr.Average():0} particules_moy={parts.Average():0} particules_max={parts.Max()} systemes={systems.Length}");
                sb.AppendLine($"[{level}] visibles par nom (moyenne par image) : " + string.Join(" ; ", visGroups.OrderByDescending(kv => kv.Value).Take(detail ? 60 : 14).Select(kv => $"{kv.Key}={kv.Value / (double)System.Math.Max(1, visSamples):0.0}")));
                sb.AppendLine($"[{spec}] sous-maillages visibles par parent (moyenne par image) : " + string.Join(" ; ", subGroups.OrderByDescending(kv => kv.Value).Take(16).Select(kv => $"{kv.Key}={kv.Value / (double)System.Math.Max(1, visSamples):0.0}")));
                sb.AppendLine($"[{level}] compteurs du moteur (moyenne par image) : " + string.Join(" ; ", counters.Select((c, ri) => $"{c}={(recs[ri].Valid ? (recSum[ri] / System.Math.Max(1, recN)).ToString("0") : "indisponible")}")));
                sb.AppendLine($"[{level}] materiaux_visibles_moy={matCounts.Average():0} variantes_visibles_moy={variantCounts.Average():0} ; sous-maillages par matériau : " + string.Join(" ; ", matGroups.OrderByDescending(kv => kv.Value).Take(detail ? 80 : 12).Select(kv => $"{kv.Key}={kv.Value / (double)System.Math.Max(1, visSamples):0.0}")));
                foreach (var rec in recs) rec.Dispose();
                // Plus gros groupes de triangles de la scène (géométrie active, à l'instant de la mesure).
                var groups = new Dictionary<string, long>();
                var counts = new Dictionary<string, int>(); var rendus = 0;
                long total = 0;
                foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    long n = 0; for (var i = 0; i < mf.sharedMesh.subMeshCount; i++) n += mf.sharedMesh.GetIndexCount(i) / 3;
                    var name = new string(mr.gameObject.name.Where(c => !char.IsDigit(c)).ToArray()).Trim();
                    groups[name] = groups.TryGetValue(name, out var g) ? g + n : n; total += n;
                    counts[name] = counts.TryGetValue(name, out var gc) ? gc + 1 : 1; rendus++;
                }
                sb.AppendLine($"[{level}] triangles_scene={total} rendus_scene={rendus} ; " + string.Join(" ; ", groups.OrderByDescending(kv => kv.Value).Take(10).Select(kv => $"{kv.Key}={kv.Value} ({counts[kv.Key]} objets)")));
                sb.AppendLine($"[{level}] rendus de la scène par nom : " + string.Join(" ; ", counts.OrderByDescending(kv => kv.Value).Take(25).Select(kv => $"{kv.Key}={kv.Value}")));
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
