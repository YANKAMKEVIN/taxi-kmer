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

        /// <summary>Lot 14, même parcours : appels de dessin et changements de passe du moteur (valeurs atteintes plus 15 %).</summary>
        public const int DrawCallBudget = 785, SetPassBudget = 36; // mesuré par ce test : 682 appels, 31 changements

        [Test]
        public void FilesDeRendu_UneParVariante_EtMateriauxDuProjetDejaRanges()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var flat = new Material(lit);
            var scanned = new Material(lit); scanned.EnableKeyword("_NORMALMAP");
            var textured = new Material(lit); textured.EnableKeyword("_NORMALMAP"); textured.EnableKeyword("_METALLICSPECGLOSSMAP");
            Assert.AreEqual(TaxiKmer.World.RenderOrder.Flat, TaxiKmer.World.RenderOrder.QueueFor(flat));
            Assert.AreEqual(TaxiKmer.World.RenderOrder.Scanned, TaxiKmer.World.RenderOrder.QueueFor(scanned));
            Assert.AreEqual(TaxiKmer.World.RenderOrder.Textured, TaxiKmer.World.RenderOrder.QueueFor(textured));
            Assert.IsTrue(TaxiKmer.World.RenderOrder.Stamp(flat), "un matériau créé par le code est rangé");
            Assert.AreEqual(TaxiKmer.World.RenderOrder.Flat, flat.renderQueue);
            Assert.IsFalse(TaxiKmer.World.RenderOrder.Stamp(flat), "déjà rangé : plus rien à écrire");
            var transparent = new Material(lit) { renderQueue = 3000 };
            Assert.AreEqual(-1, TaxiKmer.World.RenderOrder.QueueFor(transparent), "transparent : file d'origine");
            // Les matériaux enregistrés doivent déjà porter leur file (sinon le jeu les réécrit en mémoire et l'éditeur les enregistre) :
            // relancer TaxiKmer.EditorTools.RenderOrderSetup.Run après l'ajout d'un matériau.
            foreach (var m in Resources.LoadAll<Material>("Art"))
            {
                var q = TaxiKmer.World.RenderOrder.QueueFor(m);
                if (q >= 0) Assert.AreEqual(q, m.renderQueue, "file de rendu de " + m.name);
            }
            foreach (var m in new[] { flat, scanned, textured, transparent }) Object.DestroyImmediate(m);
        }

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
            // Compteurs du moteur sur les mêmes rendus : appels de dessin et changements de passe (lot 14).
            var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            var passes = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            double drawSum = 0, passSum = 0; var counted = 0;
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
                yield return null; // les compteurs se lisent à l'image suivante
                if (draws.Valid && passes.Valid && draws.LastValue > 0) { drawSum += draws.LastValue; passSum += passes.LastValue; counted++; }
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
            draws.Dispose(); passes.Dispose();
            if (counted > 5)
            {
                Debug.Log($"[TaxiKmer] Moteur à Moyen : {drawSum / counted:0} appels de dessin (budget {DrawCallBudget}), {passSum / counted:0} changements de passe (budget {SetPassBudget}), {counted} échantillons.");
                Assert.LessOrEqual(drawSum / counted, DrawCallBudget, "appels de dessin en moyenne à Moyen");
                Assert.LessOrEqual(passSum / counted, SetPassBudget, "changements de passe en moyenne à Moyen : une variante de shader s'entremêle-t-elle avec les autres (World.RenderOrder) ?");
            }
            else Debug.Log("[TaxiKmer] Compteurs du moteur indisponibles ici : budgets d'appels et de passes non vérifiés.");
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

        /// <summary>
        /// Lot 14 : suites d'images en approchant un véhicule, un passant et une façade, pour voir si les changements de version au
        /// loin « sautent » à l'œil. Temps figé, caméra à hauteur d'yeux dans l'axe de la route. À chaque seuil, deux prises au même
        /// endroit : la version qu'on a en arrivant de loin et celle qu'on a en arrivant de près (les seuils ont un écart aller/retour),
        /// ou, pour les façades, le jeu tel quel et tous les détails forcés. Sortie : Logs/approche/, planche par
        /// tools/art/planche_approche.py. TAXI_QUALITE : niveau (Moyen par défaut).
        /// </summary>
        [UnityTest, Explicit("Planche à la demande"), Timeout(600000), Category("Lod")]
        public IEnumerator Lod_Approche_SuiteDImages()
        {
            yield return LoadMoyen("approche");
            var wanted = System.Environment.GetEnvironmentVariable("TAXI_QUALITE");
            if (!string.IsNullOrEmpty(wanted))
            {
                var cfg = QualityView.LoadConfig();
                var qi = System.Array.FindIndex(cfg.levels, l => l.name == wanted);
                Assert.GreaterOrEqual(qi, 0, "niveau " + wanted);
                Object.FindFirstObjectByType<QualityView>().Apply(qi, false);
            }
            var view = Object.FindFirstObjectByType<StreetView>();
            view.gameObject.AddComponent<Autopilot>();
            view.Street.Shift.Clock.Advance(750f); // plein jour
            var traffic = Object.FindFirstObjectByType<TrafficView>();
            var world = Object.FindFirstObjectByType<TaxiKmer.World.WorldBuilder>();
            var dir = Path.Combine(Application.dataPath, "..", "Logs", "approche");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(14f);
            var cam = Camera.main;
            Time.timeScale = 0f;
            var chase = cam.GetComponent<ChaseCamera>();
            if (chase != null) chase.enabled = false;
            var report = new System.Text.StringBuilder();

            var route = world.Data.route.xz;
            var cum = TaxiKmer.Core.World.WorldGeometry.CumulativeLengths(route);

            // Œil posé sur l'itinéraire, à d mètres à vol d'oiseau de la cible, en revenant vers le départ ; décalé de « lateral » mètres
            // du même côté que la cible (hors du muret central). La cible est visée : elle tombe au centre de l'image.
            Vector3 Eye(Vector3 target, float d, float lateral)
            {
                TaxiKmer.Core.World.WorldGeometry.Project(route, cum, target.x, target.z, out var sT, out _);
                var back = sT > 320f ? -1f : 1f; // toujours du même côté de la cible, quelle que soit la distance
                var s = sT; var eye = target;
                for (var k = 0; k < 600; k++)
                {
                    s += back;
                    if (s < 1f || s > cum[cum.Length - 1] - 1f) break;
                    TaxiKmer.Core.World.WorldGeometry.SampleAlong(route, cum, s, out var ex, out var ez, out var dx, out var dz);
                    var normal = new Vector3(dz, 0f, -dx);
                    var sideSign = Vector3.Dot(target - new Vector3(ex, 0f, ez), normal) >= 0f ? 1f : -1f;
                    eye = new Vector3(ex, 0f, ez) + normal * (sideSign * lateral);
                    if (Vector3.Distance(eye, new Vector3(target.x, 0f, target.z)) >= d) break;
                }
                return eye + Vector3.up * 1.6f;
            }
            IEnumerator Place(Vector3 target, float d, float lateral, float lookHeight, int frames)
            {
                cam.transform.position = Eye(target, d, lateral);
                cam.transform.rotation = Quaternion.LookRotation(target + Vector3.up * lookHeight - cam.transform.position);
                for (var i = 0; i < frames; i++) yield return null;
            }
            // Nombre de distances d'où la cible est cachée par un mur ou un autre véhicule (collisionneurs) : on garde la cible la plus dégagée.
            int Hidden(Transform t, float lateral, float lookHeight, params float[] distances)
            {
                var n = 0;
                foreach (var d in distances)
                {
                    var eye = Eye(t.position, d, lateral);
                    var to = t.position + Vector3.up * lookHeight;
                    foreach (var hit in Physics.RaycastAll(eye, (to - eye).normalized, Vector3.Distance(eye, to) - 0.5f))
                        if (!hit.transform.IsChildOf(t)) { n++; break; }
                }
                return n;
            }
            float Lane(Vector3 p)
            {
                TaxiKmer.Core.World.WorldGeometry.Project(route, cum, p.x, p.z, out var sV, out _);
                TaxiKmer.Core.World.WorldGeometry.SampleAlong(route, cum, sV, out var rx, out var rz, out _, out _);
                return Vector3.Distance(new Vector3(rx, 0f, rz), new Vector3(p.x, 0f, p.z));
            }

            // 1. Véhicule du trafic. Seuils : maillage simplifié au-delà de 95 m (retour sous 88 m), rendu unique au-delà de 45 m (retour sous 40 m).
            {
                Transform car = null; var best = int.MaxValue;
                foreach (Transform child in traffic.transform)
                {
                    if (!child.gameObject.activeInHierarchy || (child.name != "Voiture" && child.name != "Taxi concurrent") || child.Find("Véhicule lointain") == null) continue;
                    if (Vector3.Distance(child.position, cam.transform.position) > 300f) continue;
                    var hidden = Hidden(child, Lane(child.position), 0.7f, 150f, 91f, 60f, 42f, 25f);
                    if (hidden < best) { best = hidden; car = child; }
                }
                Assert.IsNotNull(car, "un véhicule du trafic à moins de 300 m");
                var p = car.position;
                var lane = Lane(p); // même voie que le véhicule
                report.AppendLine($"véhicule choisi : {car.name}, caché depuis {best} distance(s) sur 5");
                foreach (var (from, d, name) in new[] { (300f, 150f, "veh_150"), (300f, 100f, "veh_100"), (300f, 91f, "veh_091_de_loin"), (15f, 91f, "veh_091_de_pres"),
                    (15f, 60f, "veh_060"), (60f, 42f, "veh_042_de_loin"), (15f, 42f, "veh_042_de_pres"), (15f, 25f, "veh_025") })
                {
                    yield return Place(p, from, lane, 0.7f, 3);
                    yield return Place(p, d, lane, 0.7f, 3);
                    Shoot(cam, Path.Combine(dir, name + ".png"));
                    var single = car.Find("Véhicule lointain");
                    report.AppendLine($"{name} : {car.name} à {Vector3.Distance(cam.transform.position, p):0} m, rendu unique={(single != null && single.GetComponent<MeshRenderer>().enabled)}, triangles={(single != null ? single.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3 : 0)}");
                }
            }

            // 2. Passant de la foule. Seuil : silhouette simplifiée au-delà de 60 m (retour sous 54 m) ; la foule revoit sa distance toutes les 20 images.
            {
                Transform person = null; var best = int.MaxValue;
                var foule = traffic.transform.Find("Foule");
                // Le passant le plus dégagé (le moins caché par les murs) à moins de 300 m.
                if (foule != null)
                    foreach (Transform child in foule)
                    {
                        if (!child.gameObject.activeInHierarchy || child.name != "Passant" || Vector3.Distance(child.position, cam.transform.position) > 300f) continue;
                        var hidden = Hidden(child, 3.5f, 0.95f, 100f, 57f, 30f);
                        if (hidden < best) { best = hidden; person = child; }
                    }
                if (person != null)
                {
                    var p = person.position;
                    foreach (var (from, d, name) in new[] { (200f, 100f, "pas_100"), (200f, 57f, "pas_057_de_loin"), (15f, 57f, "pas_057_de_pres"), (15f, 30f, "pas_030") })
                    {
                        yield return Place(p, from, 3.5f, 0.95f, 24);
                        yield return Place(p, d, 3.5f, 0.95f, 24);
                        Shoot(cam, Path.Combine(dir, name + ".png"));
                        var mf = person.GetComponentInChildren<MeshFilter>();
                        report.AppendLine($"{name} : à {Vector3.Distance(cam.transform.position, p):0} m, triangles du premier maillage={(mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0)}");
                    }
                }
                else report.AppendLine("passant : aucun à moins de 300 m");
            }

            // 3. Façade : détails fins coupés au-delà de la distance du niveau (110 m à Moyen), par cases de 50 m. À chaque distance, le jeu
            // tel quel puis tous les détails forcés (ce qu'on verrait sans la coupe).
            {
                var taxi = Object.FindFirstObjectByType<TaxiCar>().transform.position;
                TaxiKmer.Core.World.WorldGeometry.Project(route, cum, taxi.x, taxi.z, out var along, out _);
                TaxiKmer.Core.World.WorldGeometry.SampleAlong(route, cum, Mathf.Min(along + 200f, cum[cum.Length - 1] - 5f), out var ax, out var az, out _, out _);
                var ahead = new Vector3(ax, 0f, az);
                var details = GameObject.Find("Détails des façades");
                Assert.IsNotNull(details, "détails des façades");
                MeshRenderer cell = null; var best = float.MaxValue;
                foreach (var r in details.GetComponentsInChildren<MeshRenderer>())
                {
                    var c = r.bounds.center; c.y = 0f;
                    var dd = (c - ahead).sqrMagnitude;
                    if (dd < best) { best = dd; cell = r; }
                }
                var target = cell.bounds.center;
                var limit = cam.layerCullDistances[TaxiKmer.Core.World.WorldLayers.FineDetail];
                foreach (var d in new[] { 150f, limit + 12f, limit + 2f, limit - 2f, limit - 12f, 60f })
                {
                    yield return Place(new Vector3(target.x, 0f, target.z), d, 3.5f, target.y, 2);
                    var real = Vector3.Distance(cam.transform.position, target);
                    var name = $"fac_{Mathf.RoundToInt(d):000}";
                    Shoot(cam, Path.Combine(dir, name + "_jeu.png"));
                    var visible = cell.isVisible;
                    var distances = cam.layerCullDistances;
                    cam.layerCullDistances = new float[32];
                    yield return null;
                    Shoot(cam, Path.Combine(dir, name + "_tout.png"));
                    cam.layerCullDistances = distances;
                    report.AppendLine($"{name} : distance réelle {real:0.0} m (limite {limit:0} m), case dessinée par le jeu={visible}");
                }
            }
            Time.timeScale = 1f;
            File.WriteAllText(Path.Combine(dir, "rapport.txt"), report.ToString());
            Debug.Log("[TaxiKmer] Suites d'approche :\n" + report);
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
