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
            RainView.Forced = System.Environment.GetEnvironmentVariable("TAXI_PLUIE") == "1";
            RainView.ForcedDry = System.Environment.GetEnvironmentVariable("TAXI_SEC") == "1"; // temps sec imposé : planches avant/après comparables
            PlayerPrefs.DeleteKey(ChaseCamera.PrefKey); // vue extérieure
            var wanted = System.Environment.GetEnvironmentVariable("TAXI_QUALITE"); // Bas, Moyen ou Haut : niveau du jeu (QualityView)
            if (!string.IsNullOrEmpty(wanted)) { var cfg = QualityView.LoadConfig(); for (var qi = 0; qi < cfg.levels.Length; qi++) if (cfg.levels[qi].name == wanted) PlayerPrefs.SetInt(QualityView.PrefKey, qi); }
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
            // TAXI_SANS_POST=1 : même vue sans post-traitement ni occlusion ambiante (pour la planche avec/sans).
            // TAXI_POST_MODE=tonemap|grade|bloom|vignette|ssao|none : un seul effet à la fois ; TAXI_DAYGRADE=1 : étalonnage de plein jour relevé.
            var postMode = System.Environment.GetEnvironmentVariable("TAXI_POST_MODE");
            if (!string.IsNullOrEmpty(postMode)) { TaxiKmer.Core.World.PostFxSwitch.Mode = postMode; yield return null; yield return null; }
            if (System.Environment.GetEnvironmentVariable("TAXI_DAYGRADE") == "1") TaxiKmer.Core.World.ColorGrade.DayGrade = 1f;
            yield return null; yield return null; yield return null;
            if (System.Environment.GetEnvironmentVariable("TAXI_SANS_POST") == "1")
            {
                TaxiKmer.Core.World.PostFxSwitch.Off = true;
                yield return null;
            }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb.GetType().Name == "DayLightView") Debug.Log("[VUES] " + mb.GetType().GetMethod("DebugPost").Invoke(mb, null));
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
            // TAXI_FACADE=1 : les murs à gauche de la route, vus de près (embrasures, grilles, climatiseurs, perrons).
            if (System.Environment.GetEnvironmentVariable("TAXI_FACADE") == "1")
            {
                var fy = t.position + Vector3.up * 1.7f;
                foreach (var (name, side, ahead, dist) in new[] { ("facade_a", -1f, 6f, 3.5f), ("facade_b", -1f, 14f, 4f), ("facade_c", 1f, 10f, 3.5f) })
                {
                    cam.transform.position = fy + t.forward * ahead + t.right * (side * 2f);
                    cam.transform.rotation = Quaternion.LookRotation(t.right * side * dist + t.forward * 0.6f + Vector3.up * 0.05f);
                    yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_" + name + ".png"));
                }
            }
            // TAXI_PERSO=1 : mêmes personnes de face, de profil et en marche sur 4 images (planche avant/après des personnages).
            if (System.Environment.GetEnvironmentVariable("TAXI_PERSO") == "1")
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                Material Paint(Color c) { var m = new Material(lit); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); return m; }
                var basePos = taxi.transform.position + taxi.transform.forward * 7f + Vector3.up * 0.05f;
                // Pantalon + afro, pagne + foulard, boubou + casquette : les trois tenues sur la route dégagée, une à la fois.
                var looks = new[] { 7, 18, 29 };
                for (var n = 0; n < looks.Length; n++)
                {
                    var person = PeopleMeshes.Build(null, "Perso");
                    person.Root.transform.position = basePos;
                    person.Root.transform.rotation = Quaternion.LookRotation(-taxi.transform.forward);
                    PeopleMeshes.Dress(person, 1, looks[n], new[] { new Color(0.2f, 0.45f, 0.85f), new Color(0.85f, 0.75f, 0.2f), new Color(0.9f, 0.9f, 0.88f) }[n], Paint);
                    var c0 = person.Root.transform.position + Vector3.up * 1.0f;
                    var front = person.Root.transform.forward; var side = person.Root.transform.right;
                    cam.transform.position = c0 + front * 3.0f + Vector3.up * 0.15f; cam.transform.LookAt(c0); yield return null; yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_perso" + n + "_face.png"));
                    cam.transform.position = c0 + side * 3.0f + Vector3.up * 0.15f; cam.transform.LookAt(c0); yield return null; yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_perso" + n + "_profil.png"));
                    for (var f = 0; f < 4; f++)
                    {
                        PeopleMeshes.Walk(person, 0.374f, 1.4f); yield return null; yield return null;
                        Shoot(cam, Path.Combine(dir, tag + "_perso" + n + "_marche" + f + ".png"));
                    }
                    Object.Destroy(person.Root);
                }
            }
            // TAXI_LOT16=1 : rendu du monde, lot 16 (crête des collines, bleuté du fond, mont Fébé, terre à grande échelle, coulures de fenêtres).
            if (System.Environment.GetEnvironmentVariable("TAXI_LOT16") == "1")
            {
                var fov0 = cam.fieldOfView;
                var p0 = t.position + Vector3.up * 1.6f;
                var heading = Mathf.Atan2(t.forward.x, t.forward.z) * Mathf.Rad2Deg;
                // Crêtes : quatre caps à 40° de champ, légèrement relevés.
                for (var n = 0; n < 4; n++)
                {
                    cam.fieldOfView = 40f; cam.transform.position = p0; cam.transform.rotation = Quaternion.Euler(-4f, heading + n * 90f, 0f);
                    yield return null; yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_crete" + n + ".png"));
                }
                // Bleuté du fond : télé étroite (14°) sur la ligne de collines, deux caps.
                for (var n = 0; n < 2; n++)
                {
                    cam.fieldOfView = 14f; cam.transform.position = p0 + Vector3.up * 6f; cam.transform.rotation = Quaternion.Euler(-1f, heading + n * 180f, 0f); // 7,6 m : au-dessus des toits voisins
                    yield return null; yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_fond" + n + ".png"));
                }
                // Mont Fébé : angle 1,1 rad (x = cos, z = sin) autour de la caméra.
                cam.fieldOfView = 30f; cam.transform.position = p0 + Vector3.up * 6f;
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(1.1f), 0.06f, Mathf.Sin(1.1f)));
                yield return null; yield return null;
                Shoot(cam, Path.Combine(dir, tag + "_febe.png"));
                // Terre à grande échelle : vue plongeante depuis 70 m.
                cam.fieldOfView = 60f; cam.transform.position = t.position + Vector3.up * 70f - t.forward * 40f;
                cam.transform.rotation = Quaternion.Euler(38f, heading, 0f);
                yield return null; yield return null;
                Shoot(cam, Path.Combine(dir, tag + "_terre.png"));
                cam.fieldOfView = fov0;
                // Fenêtres de près (coulures) : mur le plus proche à gauche, 2,2 m, deux étages.
                foreach (var (name, side, ahead, dist) in new[] { ("fenetre_a", -1f, 9f, 2.4f), ("fenetre_b", -1f, 20f, 2.4f), ("fenetre_c", 1f, 15f, 2.4f) })
                {
                    cam.transform.position = p0 + t.forward * ahead + t.right * (side * 1.2f) + Vector3.up * 1.2f;
                    cam.transform.rotation = Quaternion.LookRotation(t.right * side * dist + t.forward * 0.2f + Vector3.up * 0.25f);
                    yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_" + name + ".png"));
                }
            }
            // TAXI_VIE=1 : la rue vit (dos du kiosque, grill et sa fumée en suite de 4 images espacées de 0,5 s, piéton de près).
            if (System.Environment.GetEnvironmentVariable("TAXI_VIE") == "1")
            {
                var wb = Object.FindFirstObjectByType<TaxiKmer.World.WorldBuilder>();
                if (wb != null)
                {
                    TaxiKmer.Core.World.FurnitureItem? kiosk = null, grill = null;
                    float bestK = float.MaxValue, bestG = float.MaxValue;
                    foreach (var it in wb.PlazaItems)
                    {
                        var d = (new Vector3(it.X, 0f, it.Z) - t.position).sqrMagnitude;
                        if (it.Kind == TaxiKmer.Core.World.FurnitureKind.Kiosk && d < bestK) { bestK = d; kiosk = it; }
                        if (TaxiKmer.Core.World.StreetFurnitureBuilder.HasGrill(it) && d < bestG) { bestG = d; grill = it; }
                    }
                    if (kiosk.HasValue)
                    {
                        var k = kiosk.Value;
                        cam.transform.position = new Vector3(k.X - k.NormalX * 6.5f - k.DirX * 2.5f, 1.8f, k.Z - k.NormalZ * 6.5f - k.DirZ * 2.5f);
                        cam.transform.rotation = Quaternion.LookRotation(new Vector3(k.X - k.NormalX * 1.2f, 1.2f, k.Z - k.NormalZ * 1.2f) - cam.transform.position);
                        yield return null;
                        Shoot(cam, Path.Combine(dir, tag + "_kiosque_dos.png"));
                    }
                    ParticleSystem smoke = null;
                    var bestS = float.MaxValue;
                    foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                        if (ps.name.StartsWith("Fumée")) { var d = (ps.transform.position - t.position).sqrMagnitude; if (d < bestS) { bestS = d; smoke = ps; } }
                    if (smoke != null)
                    {
                        var sp = smoke.transform.position;
                        Debug.Log($"[Vues] fumée la plus proche {sp} à {Mathf.Sqrt(bestS):F0} m");
                        cam.transform.position = sp + new Vector3(3.2f, 1.1f, 0f);
                        cam.transform.rotation = Quaternion.LookRotation(sp + Vector3.up * 0.9f - cam.transform.position);
                        for (var i = 0; i < 4; i++)
                        {
                            yield return new WaitForSecondsRealtime(i == 0 ? 3f : 0.5f);
                            Shoot(cam, Path.Combine(dir, tag + "_seq_" + i + ".png"));
                            Debug.Log($"[Vues] fumée n={smoke.particleCount} play={smoke.isPlaying} ts={Time.timeScale}");
                        }
                    }
                }
                var taxiRb = t.GetComponent<Rigidbody>();
                if (taxiRb != null)
                {
                    for (var i = 0; i < 12; i++) { taxiRb.linearVelocity = t.forward * 10f; yield return new WaitForSecondsRealtime(0.12f); }
                    cam.transform.position = t.position - t.forward * 6.5f + t.right * 2.2f + Vector3.up * 1.4f;
                    cam.transform.rotation = Quaternion.LookRotation(t.position - t.forward * 2.2f + Vector3.up * 0.5f - cam.transform.position);
                    yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_roule.png"));
                }
                var ped = Object.FindObjectsByType<PedestrianMarker>(FindObjectsSortMode.None);
                PedestrianMarker nearest = null;
                var bestP = 2500f;
                foreach (var p in ped) { var d = (p.transform.position - t.position).sqrMagnitude; if (d < bestP) { bestP = d; nearest = p; } }
                if (nearest != null)
                {
                    for (var i = 0; i < 2; i++)
                    {
                        var pp = nearest.transform.position;
                        cam.transform.position = pp + Vector3.up * 1.2f + Vector3.Cross(Vector3.up, nearest.transform.forward).normalized * 3f;
                        cam.transform.rotation = Quaternion.LookRotation(pp + Vector3.up * 0.9f - cam.transform.position);
                        yield return null;
                        Shoot(cam, Path.Combine(dir, tag + "_pieton_" + i + ".png"));
                        foreach (var tr in nearest.GetComponentsInChildren<Transform>())
                            if (tr.name.StartsWith("Jambe")) Debug.Log($"[Vues] piéton t={Time.time:F2} {tr.name} x={tr.localEulerAngles.x:F1} pos={pp}");
                        yield return new WaitForSecondsRealtime(0.4f);
                    }
                }
            }
            // TAXI_VIE2=1 : ce qui était codé mais jamais vu (client qui appelle, linge, échappement, oiseaux).
            if (System.Environment.GetEnvironmentVariable("TAXI_VIE2") == "1")
            {
                // Oiseaux : le taxi est remis dans la vue de conduite d'origine, caméra tournée un peu vers le ciel.
                foreach (var bird in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (bird.name.StartsWith("Oiseau ")) { var d = (bird.position - t.position).magnitude; Debug.Log($"[Vues] oiseau {bird.name} à {d:F0} m, hauteur {bird.position.y:F0}"); }
                // Client qui appelle : un bras « Bras qui appelle » actif.
                Transform arm = null;
                var bestA = float.MaxValue;
                foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                    if (tr.name == "Bras qui appelle" && tr.gameObject.scene.IsValid() && tr.gameObject.activeInHierarchy)
                    { var d = (tr.position - t.position).sqrMagnitude; if (d < bestA) { bestA = d; arm = tr; } }
                Debug.Log(arm != null ? $"[Vues] client qui appelle à {Mathf.Sqrt(bestA):F0} m (réel)" : "[Vues] aucun client n'appelle en ce moment");
                if (arm == null)
                    foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                        if (tr.name == "Bras qui appelle" && tr.gameObject.scene.IsValid())
                        { var d = (tr.position - t.position).sqrMagnitude; if (d < bestA) { bestA = d; arm = tr; } }
                if (arm != null)
                {
                    var wasActive = arm.gameObject.activeSelf;
                    arm.gameObject.SetActive(true); // si personne n'appelait, on force l'affichage : preuve de la géométrie seulement
                    var body = arm.parent.position + Vector3.up * 1.2f;
                    for (var i = 0; i < 3; i++)
                    {
                        var toTaxi = t.position - arm.parent.position; toTaxi.y = 0f;
                        cam.transform.position = body + toTaxi.normalized * 2.4f + Vector3.up * 0.35f;
                        cam.transform.rotation = Quaternion.LookRotation(body - cam.transform.position);
                        yield return new WaitForSecondsRealtime(i == 0 ? 0.2f : 0.18f);
                        Shoot(cam, Path.Combine(dir, tag + "_appel_" + i + ".png"));
                    }
                    arm.gameObject.SetActive(wasActive);
                }
                // Linge : même point de vue deux fois, 0,4 s d'écart (facade_a).
                var ly = t.position + Vector3.up * 1.7f;
                for (var i = 0; i < 2; i++)
                {
                    cam.transform.position = ly + t.forward * 6f - t.right * 2f;
                    cam.transform.rotation = Quaternion.LookRotation(-t.right * 3.5f + t.forward * 0.6f + Vector3.up * 0.9f);
                    yield return new WaitForSecondsRealtime(i == 0 ? 0.1f : 0.4f);
                    Shoot(cam, Path.Combine(dir, tag + "_linge_" + i + ".png"));
                }
                // Braises : très près du fût.
                var smk = Resources.FindObjectsOfTypeAll<ParticleSystem>();
                ParticleSystem near = null; var bestE = float.MaxValue;
                foreach (var ps in smk) if (ps.name.StartsWith("Fumée") && ps.gameObject.scene.IsValid()) { var d = (ps.transform.position - t.position).sqrMagnitude; if (d < bestE) { bestE = d; near = ps; } }
                if (near != null)
                {
                    var sp = near.transform.position;
                    cam.transform.position = sp + new Vector3(1.6f, 0.9f, 0f);
                    cam.transform.rotation = Quaternion.LookRotation(sp - cam.transform.position);
                    yield return new WaitForSecondsRealtime(1.5f);
                    Shoot(cam, Path.Combine(dir, tag + "_braises.png"));
                }
                // Échappement : départ arrêté, vu de derrière, bas.
                var rb = t.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector3.zero;
                    var p0 = t.position;
                    for (var i = 0; i < 8; i++) { rb.linearVelocity = t.forward * (2f + i * 1.2f); yield return new WaitForSecondsRealtime(0.1f); }
                    cam.transform.position = t.position - t.forward * 3.2f + t.right * 1.4f + Vector3.up * 0.7f;
                    cam.transform.rotation = Quaternion.LookRotation(t.position - t.forward * 2.2f + Vector3.up * 0.4f - cam.transform.position);
                    yield return null;
                    Shoot(cam, Path.Combine(dir, tag + "_echappement.png"));
                }
                // Oiseaux en vue de conduite : retour à la caméra de poursuite.
                if (chase != null) chase.enabled = true;
                yield return new WaitForSecondsRealtime(1.2f);
                cam.transform.rotation = Quaternion.Euler(-4f, cam.transform.eulerAngles.y, 0f);
                yield return null;
                Shoot(cam, Path.Combine(dir, tag + "_oiseaux.png"));
                if (chase != null) chase.enabled = false;
            }
            // TAXI_VITRINE=1 : prise du trafic de près (minibus, taxi, berline, mototaxi alignés devant le taxi), à la volée.
            if (System.Environment.GetEnvironmentVariable("TAXI_VITRINE") == "1")
            {
                var view = Object.FindFirstObjectByType<TrafficView>();
                var sim = view.City.Traffic;
                var simConfig = (TaxiKmer.Core.Traffic.TrafficConfig)typeof(TaxiKmer.Core.Traffic.TrafficSim).GetField("_config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sim);
                simConfig.minSpawnGapMeters = 4f; // vitrine : véhicules serrés pour la prise de vue
                var kinds = new[] { "Moto", "Minibus", "Taxi", "Car", "Moto", "Car" };
                var spawned = new System.Collections.Generic.List<TaxiKmer.Core.Traffic.TrafficVehicle>();
                var spawnedNames = new System.Collections.Generic.List<string>();
                var shotMoto = false;
                var shotBus = false;
                for (var i = 0; i < kinds.Length; i++)
                {
                    if (!System.Enum.TryParse<TaxiKmer.Core.Traffic.VehicleKind>(kinds[i], out var kind)) kind = TaxiKmer.Core.Traffic.VehicleKind.Car;
                    var v = sim.TrySpawn(0, 95f + i * 8.5f, kind);
                    if (v != null) { spawned.Add(v); spawnedNames.Add(kinds[i]); }
                }
                Time.timeScale = 0f; // les véhicules restent où on les a posés
                yield return null;
                yield return null;
                if (spawned.Count > 0)
                {
                    float cx = 0f, cz = 0f;
                    foreach (var v in spawned) { cx += v.X; cz += v.Z; }
                    cx /= spawned.Count; cz /= spawned.Count;
                    var f = new Vector3(spawned[0].DirX, 0f, spawned[0].DirZ);
                    var r = new Vector3(f.z, 0f, -f.x);
                    var focus = new Vector3(cx, 1.0f, cz);
                    var cam2 = Camera.main;
                    var chase2 = cam2.GetComponent<ChaseCamera>();
                    if (chase2 != null) chase2.enabled = false;
                    cam2.transform.position = focus - f * 17f + r * 5.5f + Vector3.up * 2.0f;
                    cam2.transform.rotation = Quaternion.LookRotation(focus - cam2.transform.position);
                    Shoot(cam2, Path.Combine(dir, tag + "_trafic.png"));
                    cam2.transform.position = focus + f * 15f - r * 4.5f + Vector3.up * 1.7f;
                    cam2.transform.rotation = Quaternion.LookRotation(focus - cam2.transform.position);
                    Shoot(cam2, Path.Combine(dir, tag + "_trafic_face.png"));
                    foreach (var v in spawned)
                    {
                        var isBus = spawnedNames[spawned.IndexOf(v)] == "Minibus" && v.Kind != TaxiKmer.Core.Traffic.VehicleKind.Moto;
                        if (v.Kind != TaxiKmer.Core.Traffic.VehicleKind.Moto && !isBus) continue;
                        if (v.Kind == TaxiKmer.Core.Traffic.VehicleKind.Moto ? shotMoto : shotBus) continue;
                        if (v.Kind == TaxiKmer.Core.Traffic.VehicleKind.Moto) shotMoto = true; else shotBus = true;
                        var vf = new Vector3(v.DirX, 0f, v.DirZ);
                        var vr = new Vector3(vf.z, 0f, -vf.x);
                        var at = new Vector3(v.X, 0.9f, v.Z);
                        var d = v.Kind == TaxiKmer.Core.Traffic.VehicleKind.Moto ? 3.3f : 6.5f;
                        cam2.transform.position = at - vr * d * 0.8f + vf * d * 0.7f + Vector3.up * 0.7f;
                        cam2.transform.rotation = Quaternion.LookRotation(at - cam2.transform.position);
                        Shoot(cam2, Path.Combine(dir, tag + (v.Kind == TaxiKmer.Core.Traffic.VehicleKind.Moto ? "_moto.png" : "_minibus.png")));
                    }
                }
                Time.timeScale = 1f;
            }
            // TAXI_PLAZA=<m> : le pôle (carrefour, marché) à cette distance le long de l'itinéraire, vu de près puis de haut.
            if (float.TryParse(System.Environment.GetEnvironmentVariable("TAXI_PLAZA"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var hubAlong))
            {
                var street = Object.FindFirstObjectByType<StreetView>();
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var xz = (float[])typeof(StreetView).GetField("_xz", flags).GetValue(street);
                var cum = (float[])typeof(StreetView).GetField("_cum", flags).GetValue(street);
                TaxiKmer.Core.World.WorldGeometry.SampleAlong(xz, cum, hubAlong, out var hx, out var hz, out var hdx, out var hdz);
                var centre = new Vector3(hx, 1.0f, hz);
                var fwd = new Vector3(hdx, 0f, hdz);
                var right = new Vector3(hdz, 0f, -hdx);
                var camP = Camera.main;
                var chaseP = camP.GetComponent<ChaseCamera>();
                if (chaseP != null) chaseP.enabled = false;
                camP.transform.position = centre - fwd * 20f + right * 2f + Vector3.up * 2.6f;
                camP.transform.rotation = Quaternion.LookRotation(centre + fwd * 10f - camP.transform.position);
                yield return null;
                Shoot(camP, Path.Combine(dir, tag + "_plaza_rue.png"));
                camP.transform.position = centre - right * 16f - fwd * 8f + Vector3.up * 3.2f;
                camP.transform.rotation = Quaternion.LookRotation(centre - camP.transform.position + Vector3.down * 0.6f);
                yield return null;
                Shoot(camP, Path.Combine(dir, tag + "_plaza_cote.png"));
                camP.transform.position = centre + Vector3.up * 38f - fwd * 6f;
                camP.transform.rotation = Quaternion.LookRotation(centre - camP.transform.position, fwd);
                yield return null;
                Shoot(camP, Path.Combine(dir, tag + "_plaza_haut.png"));
            }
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
