using System.Collections;
using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.Rides;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>
    /// La vraie scène Monde : monde construit, taxi au départ, clients au bord de la route, et une course complète
    /// (klaxon, montée, trajet, descente, paiement) jouée en déplaçant le taxi. Toute erreur dans la console fait échouer.
    /// </summary>
    public class MondeScenePlayTests
    {
        private string _saveDir;

        [SetUp]
        public void IsolateSaves()
        {
            // Les tests n'écrivent jamais dans la vraie sauvegarde de l'éditeur.
            _saveDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "taxikmer-tests-" + System.Guid.NewGuid());
            SaveService.DirectoryForTests = _saveDir;
            // Écran titre à chaque test : le jeu y est figé, le temps ne court pas pendant les attentes. Sans cela, la valeur
            // laissée par le test précédent (« Jour suivant ») faisait courir la journée et rendait la course complète
            // instable (le passager posé à la main repartait).
            StreetView.TitleDone = false;
        }

        [TearDown]
        public void CleanSaves()
        {
            SaveService.DirectoryForTests = null;
            SaveService.ConfigForTests = null;
            StreetView.TitleDone = false;
            if (System.IO.Directory.Exists(_saveDir)) System.IO.Directory.Delete(_saveDir, true);
        }

        [UnityTearDown]
        public IEnumerator UnloadMonde()
        {
            // Scène vide pour les tests suivants (le taxi d'essai ne doit pas apparaître dans les bâtiments).
            var empty = SceneManager.CreateScene("Vide " + System.Guid.NewGuid());
            SceneManager.SetActiveScene(empty);
            var monde = SceneManager.GetSceneByName("Monde");
            if (monde.isLoaded) yield return SceneManager.UnloadSceneAsync(monde);
        }

        [UnityTest]
        public IEnumerator Monde_FullRide_FromDispensaire()
        {
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(1f);

            var view = Object.FindFirstObjectByType<StreetView>();
            var taxi = Object.FindFirstObjectByType<TaxiCar>();
            Assert.IsNotNull(view, "StreetView dans la scène");
            Assert.IsNotNull(view.Street, "Clients créés");
            Assert.AreEqual(6 * 3, view.Street.Waiting.Count, "3 clients à chacun des 6 lieux");
            Assert.Less(taxi.transform.position.magnitude, 1e5f);

            // Au départ (dispensaire), les clients du dispensaire appellent le taxi qui part vers Étoudi.
            var street = view.Street;
            // Réservoir plein : à sec, les passagers descendent sans payer (panne sèche) et le test perdait son client
            // (vu en CI le 30/11 : « passagers 0 » à la destination).
            street.Shift.Tank?.Set(street.Shift.Tank.Capacity);
            var state = new TaxiOnRoute { Along = taxi.startDistance, Direction = 1, Lateral = 2f, SpeedKmh = 0f };
            street.Update(0.1f, state);
            Assert.IsTrue(street.Waiting.Any(c => c.Calling), "Un client du dispensaire appelle");
            Assert.AreNotEqual(HonkResult.NobodyCalling, street.Honk(state, out var client));
            // Le client peut marchander (tirage au hasard) : on accepte sa contre-offre, sinon le bouton ne propose pas la
            // montée et l'issue « Boarded » par défaut masquait l'échec (vu en CI le 07/12 : « à bord après la montée : 0 »).
            street.AnswerHaggle(true);
            var boardAt = new TaxiOnRoute { Along = client.Along, Direction = 1, Lateral = 2f * client.Direction };
            var boarding = street.Perform(boardAt);
            Assert.AreEqual(StreetActionKind.Board, boarding.Kind, "Le bouton propose la montée");
            Assert.AreEqual(BoardResult.Boarded, boarding.Board);
            var boardedCount = street.Shift.Cabin.PassengerCount;

            // On « téléporte » le taxi à la destination et on vérifie que la vue suit (repère, bouton contextuel).
            var dest = street.FindStop(client.Client.DestinationStopId);
            // Pas de piéton sous le taxi téléporté : en le dégageant, la physique lui donnait de la vitesse et le choc
            // comptait comme un piéton renversé (les passagers partent ; vu en CI le 04/12 : « passagers 0 »).
            foreach (var id in view.City.Pedestrians.People.Select(p => p.Id).ToList()) view.City.Pedestrians.Remove(id);
            taxi.PlaceOnRoute(dest.distanceAlongRouteMeters);
            var controls = Object.FindFirstObjectByType<DriverControls>();
            // Le taxi se pose sur ses roues avant d'être « arrêté » ; au premier lancement (shaders à compiler),
            // les images sont lentes : on attend la condition (15 s réelles au plus) plutôt qu'une durée fixe.
            for (var until = Time.realtimeSinceStartup + 15f; !controls.ActionVisible && Time.realtimeSinceStartup < until;) yield return null;
            var seen = view.TaxiOnRouteNow();
            Assert.IsTrue(controls.ActionVisible, "Bouton « Faire descendre » affiché à la destination ; " +
                $"action {street.AvailableAction(seen).Kind}, {seen.SpeedKmh:0.0} km/h, écart {seen.Lateral:0.0} m, à {seen.Along:0}/{dest.distanceAlongRouteMeters:0} m, " +
                $"passagers {street.Shift.Cabin.PassengerCount} (à bord après la montée : {boardedCount}), partis sans payer {street.LeftUnpaid}, " +
                $"même rue {ReferenceEquals(view.Street, street)}, carburant {street.Shift.Tank?.Litres:0.0} L, fin {street.DayFinished}, titre passé {StreetView.TitleDone}, choix {view.Pending.Any}");
            StringAssert.StartsWith("Faire descendre", controls.ActionLabel);
            var marker = GameObject.Find("Repère " + dest.name);
            Assert.IsNotNull(marker, "Repère de destination visible");

            var paid = street.Perform(new TaxiOnRoute { Along = dest.distanceAlongRouteMeters, Direction = 1, Lateral = 2f });
            Assert.AreEqual(StreetActionKind.Drop, paid.Kind);
            if (paid.Refusal != null)
            {
                // Le passager peut refuser de payer (jalon 5, tiré au hasard) : la course est alors en attente de la réponse.
                Assert.AreEqual(0, paid.Paid, "Refus de payer : rien encaissé");
                Assert.IsNotNull(street.PendingRefusal);
            }
            else
            {
                Assert.AreEqual(client.Client.ProposedFare, paid.Paid);
                Assert.AreEqual(client.Client.ProposedFare, street.Shift.Ledger.Revenue);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Monde_ViewButton_PutsTheCameraBehindTheWheel()
        {
            PlayerPrefs.DeleteKey(ChaseCamera.PrefKey);
            StreetView.TitleDone = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(0.5f);
            var cam = Object.FindFirstObjectByType<ChaseCamera>();
            var taxi = Object.FindFirstObjectByType<TaxiCar>();
            Assert.IsFalse(cam.Interior, "Vue extérieure par défaut");
            BotInput.Press(TaxiKmer.Core.Ux.KeyAction.View);
            yield return null;
            yield return null;
            BotInput.Clear();
            Assert.IsTrue(cam.Interior, "Le bouton « vue » passe à l'intérieur");
            var cockpit = taxi.GetComponent<CockpitView>();
            Assert.IsNotNull(cockpit);
            Assert.IsTrue(cockpit.Visible, "Habitacle affiché");
            var local = taxi.transform.InverseTransformPoint(cam.transform.position);
            Assert.Less(local.x, 0f, "Place du chauffeur, à gauche");
            Assert.That(local.y, Is.InRange(0.9f, 1.4f), "À hauteur des yeux");
            Assert.That(local.z, Is.InRange(-1f, 0.5f), "Dans l'habitacle");
            BotInput.Press(TaxiKmer.Core.Ux.KeyAction.View);
            yield return null;
            yield return null;
            BotInput.Clear();
            Assert.IsFalse(cam.Interior, "Retour derrière le taxi");
            Assert.IsFalse(cockpit.Visible);
            PlayerPrefs.DeleteKey(ChaseCamera.PrefKey);
        }

        [UnityTest]
        public IEnumerator Monde_Station_SellsFuel()
        {
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(1f);

            var view = Object.FindFirstObjectByType<StreetView>();
            var taxi = Object.FindFirstObjectByType<TaxiCar>();
            var tank = view.Street.Shift.Tank;
            Assert.IsNotNull(tank, "Réservoir réel (fuel.json)");
            var station = tank.Config.stations[0];
            Assert.IsNotNull(GameObject.Find("Station " + station.name), "Station-service construite");
            tank.Set(5f);
            taxi.PlaceOnRoute(station.distanceAlongRouteMeters);
            var controls = Object.FindFirstObjectByType<DriverControls>();
            for (var until = Time.realtimeSinceStartup + 15f; !controls.ActionVisible && Time.realtimeSinceStartup < until;) yield return null;
            Assert.IsTrue(controls.ActionVisible, "Bouton de la station affiché");
            StringAssert.StartsWith("Carburant", controls.ActionLabel);
            var outcome = view.Street.Perform(new TaxiOnRoute { Along = station.distanceAlongRouteMeters, Direction = 1, Lateral = 2f });
            Assert.AreEqual(StreetActionKind.Refuel, outcome.Kind);
            Assert.Greater(tank.Litres, 5f);
            Assert.AreEqual(outcome.FuelCost, view.Street.Shift.Ledger.FuelCost);

            tank.Set(0f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0f, taxi.SpeedCapKmh, "Panne sèche : le taxi s'arrête jusqu'au choix du joueur");
            Assert.IsTrue(view.Street.PushTaxi());
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(tank.Config.pushKmh, taxi.SpeedCapKmh, "On pousse : au pas");
            Assert.IsNotNull(view.Street.Reputation, "Réputation suivie (reputation.json)");
        }

        [UnityTest]
        public IEnumerator Monde_EndOfDay_ShowsSummary_ThenNewDay()
        {
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(0.5f);
            var view = Object.FindFirstObjectByType<StreetView>();
            var controls = Object.FindFirstObjectByType<DriverControls>();
            var ledger = view.Street.Shift.Ledger;
            ledger.AddFare(500);
            ledger.AddDistance(10000f);
            Assert.IsNull(view.SummaryView);

            view.Street.Shift.Clock.Advance(1e6f);
            yield return null;
            yield return null;
            Assert.IsTrue(view.Street.DayFinished, "Taxi vide à l'heure de fin : journée terminée");
            Assert.IsNotNull(view.SummaryView, "Écran de bilan affiché");
            Assert.IsTrue(view.SummaryView.Visible);
            Assert.IsTrue(controls.Locked, "Commandes bloquées pendant le bilan");
            Assert.IsNotNull(GameObject.Find("Bilan"));
            var s = view.Street.Summary;
            Assert.AreEqual(500, s.Revenue);
            Assert.AreEqual(s.Revenue - s.Versement - s.FuelCost, s.Remaining);
            var closure = view.Save.Closure.Value;
            Assert.AreEqual(TaxiKmer.Core.Career.OwnerMood.Threatens, closure.Mood, "500 FCFA : versement manqué, le propriétaire menace");
            Assert.AreEqual(1, closure.DayNumber);
            var meters = ledger.MetersDriven;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(meters, ledger.MetersDriven, "Plus de distance comptée après le bilan");

            view.SummaryView.NewDay();
            yield return null;
            yield return new WaitForSeconds(0.5f);
            var fresh = Object.FindFirstObjectByType<StreetView>();
            Assert.AreNotSame(view, fresh);
            Assert.IsFalse(fresh.Street.DayFinished, "Nouvelle journée");
            Assert.AreEqual(0, fresh.Street.Shift.Ledger.Revenue);
            Assert.AreEqual("06:00", fresh.Street.Shift.Clock.Display);
            Assert.AreEqual(2, fresh.Save.Career.DayNumber, "Jour suivant (carrière sauvegardée)");
            Assert.AreEqual(1, fresh.Save.Career.MissesInWindow(1), "Le versement manqué est retenu");
        }

        [UnityTest]
        public IEnumerator Monde_QualityButton_CyclesLevels_AndKeepsChoice()
        {
            var t0 = Time.realtimeSinceStartup;
            Debug.Log($"[Qualite] début ts={Time.timeScale} cdt={Time.captureDeltaTime} fps={Application.targetFrameRate} niveau={QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            PlayerPrefs.DeleteKey(QualityView.PrefKey);
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return null;
            var quality = Object.FindFirstObjectByType<QualityView>();
            Assert.IsNotNull(quality, "QualityView ajouté par les commandes");
            Assert.AreEqual("Moyen", quality.Current.name, "Moyen par défaut");
            Assert.AreEqual("Moyen", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Assert.AreEqual(quality.Current.drawDistance, Camera.main.farClipPlane, 0.01f);
            Assert.AreEqual(30, Application.targetFrameRate);

            Debug.Log($"[Qualite] scène chargée à +{Time.realtimeSinceStartup - t0:F1} s");
            quality.Apply(2, save: true);
            Debug.Log($"[Qualite] Apply(Haut) fait à +{Time.realtimeSinceStartup - t0:F1} s");
            yield return null;
            Debug.Log($"[Qualite] image suivante à +{Time.realtimeSinceStartup - t0:F1} s");
            Assert.AreEqual("Haut", QualitySettings.names[QualitySettings.GetQualityLevel()]);
            Assert.AreEqual(60, Application.targetFrameRate);
            Assert.AreEqual(600f, Camera.main.farClipPlane, 0.01f);
            StringAssert.StartsWith("Qualité : Haut", Object.FindFirstObjectByType<DriverControls>().QualityLabel);

            // Nouvelle partie : le choix est gardé. On repasse au niveau Bas avant de recharger : la seconde construction du monde,
            // la plus coûteuse au niveau Haut (tracé de 600 m, ombres, occlusion ambiante), n'apporte rien à ce que le test vérifie.
            quality.Apply(0, save: true);
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return null;
            Debug.Log($"[Qualite] seconde scène à +{Time.realtimeSinceStartup - t0:F1} s");
            Assert.AreEqual("Bas", Object.FindFirstObjectByType<QualityView>().Current.name);
            PlayerPrefs.DeleteKey(QualityView.PrefKey);
        }

        /// <summary>Un seul objet affiché par véhicule, pour chaque type (voiture, taxi, minibus, mototaxi), de façon déterministe.</summary>
        [UnityTest]
        public IEnumerator Monde_EachVehicleKind_ShowsExactlyOneObjectPerVehicle()
        {
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(2f);
            var view = Object.FindFirstObjectByType<StreetView>();
            var sim = view.City.Traffic;
            var cfg = (TaxiKmer.Core.Traffic.TrafficConfig)typeof(TaxiKmer.Core.Traffic.TrafficSim)
                .GetField("_config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(sim);
            cfg.minSpawnGapMeters = 2f;
            var expected = new System.Collections.Generic.Dictionary<TaxiKmer.Core.Traffic.VehicleKind, string>
            {
                { TaxiKmer.Core.Traffic.VehicleKind.Car, "Voiture" }, { TaxiKmer.Core.Traffic.VehicleKind.Taxi, "Taxi concurrent" },
                { TaxiKmer.Core.Traffic.VehicleKind.Minibus, "Minibus" }, { TaxiKmer.Core.Traffic.VehicleKind.Moto, "Mototaxi" },
            };
            var spawned = new System.Collections.Generic.List<(TaxiKmer.Core.Traffic.TrafficVehicle v, string name)>();
            var along = 300f;
            foreach (var kv in expected)
                for (var n = 0; n < 2; n++) // deux de chaque : la réutilisation d'objets entre véhicules est aussi couverte
                {
                    TaxiKmer.Core.Traffic.TrafficVehicle v = null;
                    for (var tries = 0; v == null && tries < 40; tries++) v = sim.TrySpawn(1, along += 12f, kv.Key);
                    Assert.IsNotNull(v, $"Apparition impossible : {kv.Key}");
                    spawned.Add((v, kv.Value));
                }
            Time.timeScale = 0f; // la simulation ne bouge plus : on compte ce qui est affiché
            yield return null;
            yield return null;
            Time.timeScale = 1f;
            var markers = Object.FindObjectsByType<TrafficVehicleMarker>(FindObjectsSortMode.None).Where(m => m.gameObject.activeInHierarchy).ToList();
            foreach (var (v, name) in spawned)
            {
                var mine = markers.Where(m => m.Id == v.Id).ToList();
                Assert.AreEqual(1, mine.Count, $"{v.Kind} #{v.Id} : un seul objet affiché");
                Assert.AreEqual(name, mine[0].gameObject.name, $"{v.Kind} #{v.Id} : le bon modèle");
            }
            Assert.AreEqual(sim.Vehicles.Count, markers.Count, "Autant d'objets affichés que de véhicules simulés (tous types)");
        }

        [UnityTest]
        public IEnumerator Monde_CityIsAlive_TrafficAndPedestriansShown()
        {
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(2f);
            var view = Object.FindFirstObjectByType<StreetView>();
            Assert.IsNotNull(view.City, "La ville est créée");
            var traffic = view.City.Traffic.Vehicles;
            Assert.Greater(traffic.Count, 4, "Du trafic autour du taxi au départ (6 h)");
            Assert.Greater(view.City.Pedestrians.People.Count, 0, "Des piétons");
            var shown = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Count(t => t.gameObject.activeInHierarchy && (t.name == "Voiture" || t.name == "Taxi concurrent" || t.name == "Mototaxi" || t.name == "Minibus"));
            // L'affichage suit en LateUpdate : à 2 apparitions près (celles de l'image en cours).
            Assert.That(shown, Is.InRange(traffic.Count - 2, traffic.Count + 2), "Un objet affiché par véhicule");

            // Les véhicules avancent.
            var before = traffic.ToDictionary(v => v.Id, v => v.Along);
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(view.City.Traffic.Vehicles.Any(v => before.TryGetValue(v.Id, out var a) && v.Along > a + 1f));
        }

        [UnityTest]
        public IEnumerator Monde_SaveDay_ThenRelaunch_ResumesIt()
        {
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "taxikmer-test-" + System.Guid.NewGuid());
            SaveService.DirectoryForTests = dir;
            SaveService.ConfigForTests = new SaveConfig { autosaveSeconds = 0f, saveOnPause = false, resumeOnStart = true };
            try
            {
                SceneManager.LoadScene("Monde");
                yield return null;
                yield return new WaitForSeconds(0.5f);
                var view = Object.FindFirstObjectByType<StreetView>();
                Assert.IsFalse(view.Save.Resumed, "Rien à reprendre au premier lancement");
                view.Street.Shift.Clock.Advance(120f);
                view.Street.Shift.Ledger.AddFare(700);
                var minutes = view.Street.Shift.Clock.GameMinutes;
                view.Save.SaveDayNow();
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(dir, TaxiKmer.Core.Save.SaveStore.MainFile)));

                // « Relance » : on recharge la scène, la journée reprend.
                SceneManager.LoadScene("Monde");
                yield return null;
                yield return new WaitForSeconds(0.5f);
                view = Object.FindFirstObjectByType<StreetView>();
                Assert.AreEqual(TaxiKmer.Core.Save.LoadStatus.Loaded, view.Save.LastLoad.Status);
                Assert.IsTrue(view.Save.Resumed);
                Assert.AreEqual(700, view.Street.Shift.Ledger.Revenue);
                Assert.That(view.Street.Shift.Clock.GameMinutes, Is.InRange(minutes, minutes + 2));
            }
            finally
            {
                SaveService.DirectoryForTests = null;
                SaveService.ConfigForTests = null;
                if (System.IO.Directory.Exists(dir)) System.IO.Directory.Delete(dir, true);
            }
        }
    }
}
