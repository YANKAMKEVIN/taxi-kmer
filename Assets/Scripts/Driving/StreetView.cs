using System.Collections.Generic;
using TaxiKmer.Core.Day;
using TaxiKmer.Core.Fuel;
using TaxiKmer.Core.Incidents;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Traffic;
using TaxiKmer.Core.Ux;
using TaxiKmer.Core.World;
using TaxiKmer.World;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Clients dans le monde (tâche 1.5) : silhouettes au bord de la route (largeur selon la carrure), bulles
    /// « Étoudi, 500 ! » quand le taxi arrive dans leur sens, klaxon pour accepter, bouton contextuel pour faire
    /// monter ou descendre, repères des destinations, heure, recette et passagers à l'écran.
    /// La logique est dans <see cref="Street"/> (Core) ; ce composant ne fait que l'afficher et la piloter.
    /// Jalon 2 : il fait aussi vivre la ville autour (<see cref="CityLife"/> : trafic, mototaxis, piétons, taxis
    /// concurrents qui prennent les clients), affichée par <see cref="TrafficView"/>.
    /// </summary>
    public sealed class StreetView : MonoBehaviour
    {
        public WorldBuilder world;
        public TaxiCar taxi;
        public DriverControls controls;
        public Material personMaterial;
        public Material markerMaterial;
        [Tooltip("Distance des clients à l'axe de la chaussée de leur sens (m), à sa droite.")]
        public float sideOffset = 5.5f;
        [Tooltip("Graine des clients ; 0 = différente à chaque partie.")]
        public int seed;

        public Street Street { get; private set; }
        /// <summary>Trafic, piétons et concurrence (jalon 2).</summary>
        public CityLife City { get; private set; }
        /// <summary>Sauvegarde (jalon 3, partie technique).</summary>
        public SaveService Save { get; private set; }

        private float[] _xz;
        private float[] _cum;
        // Morceaux de l'affichage (sortis de ce fichier le 09/12) : clients, repères, messages, panne sèche.
        private RoadsideClientsView _clients;
        private RouteMarkersView _markers;
        private HudMessagesView _hud;
        private DryTankView _dryTank;
        private bool _dayOverShown;
        private bool _lastHourShown;
        // Radio du taxi (radio.json ; créée seulement si enabled).
        private RadioView _radio;
        // Contrôles de police (police.json ; créés seulement si enabled, jalon 4 activé le 21/11).
        private PoliceView _police;
        /// <summary>Messages du renouvellement des papiers au début de la journée (décision de Kevin du 21/11).</summary>
        private readonly List<string> _paperNews = new List<string>();
        private float _paperNewsAt = -1f;
        private bool _policeWasActive;
        // Passagers qui parlent (dialogues.json ; créés seulement si enabled, jalon 5 activé le 21/11).
        private TalkView _talk;
        // Ambiance sonore de la rue (ambience.json, jalon 5) : rumeur, marché, klaxons, appels des clients.
        private AmbienceView _ambience;
        // La route est dure (road.json ; créée seulement si enabled, jalon 6 activé le 21/11).
        private RoadView _road;
        // Rédaction de la radio : événements du jeu → flashs d'information (décision de Kevin du 21/11).
        private readonly Core.Radio.RadioNewsDesk _news = new Core.Radio.RadioNewsDesk();
        private Stop[] _stopList = new Stop[0];
        private DaySummaryView _summaryView;
        private Tutorial _tutorial;
        private Image _tutorialPanel;
        private Text _tutorialText;
        private RouteStripView _strip;
        private CabinPlanView _cabinView;
        private ShiftGaugesView _gauges;
        private GameMenu _menu;
        private Canvas _hudCanvas;
        private TrafficView _trafficView;
        private QualityView _qualityView;
        private CockpitView _cockpit;
        private TaxiSounds _sounds;
        private GameMenuView _menuView;
        private readonly GameSettings _settings = new GameSettings();
        private bool _timeStopped;
        private float _savedTimeScale = 1f;

        /// <summary>L'écran titre a déjà été passé depuis le lancement (une nouvelle journée repart directement au volant).</summary>
        public static bool TitleDone { get; set; }
        /// <summary>Clé des préférences : volume général (0 à 1).</summary>
        public const string VolumeKey = "reglages.volume";
        /// <summary>Clé des préférences : vibrations (1 oui, 0 non).</summary>
        public const string VibrationKey = "reglages.vibrations";

        /// <summary>Clé des préférences : le tutoriel de la première journée a été suivi jusqu'au bout.</summary>
        public const string TutorialDoneKey = "tutoriel.fait";
        private MaterialPropertyBlock _block;
        private Camera _camera;
        private QualityView _quality;
        private bool _cityPopulated;
        private AccidentConfig _accidents;
        private Calendar _calendar;
        private FuelConfig _fuel;
        private bool _lowFuelShown, _emptyFuelShown;
        private StreetActionKind _actionKind;
        /// <summary>Jour de la semaine de la journée en cours (calendrier, jalon 3).</summary>
        public CalendarDay Today { get; private set; }
        private System.Random _random;

        private void Start()
        {
            if (world == null || world.Data == null || taxi == null || controls == null)
            {
                Debug.LogError("[TaxiKmer] StreetView : monde, taxi ou commandes manquants.");
                enabled = false;
                return;
            }
            _xz = world.Data.route.xz;
            _cum = WorldGeometry.CumulativeLengths(_xz);
            _block = new MaterialPropertyBlock();
            _camera = Camera.main;

            var stops = Load("Data/stops_messassi_etoudi", new StopsConfig());
            _stopList = stops.stops ?? new Stop[0];
            var fares = Load("Data/fares", FareConfig.Default());
            _fuel = Load("Data/fuel", new FuelConfig());
            var shift = new Shift(Load("Data/day", new DayConfig()), Load("Data/seating", new SeatingConfig()), _fuel);
            var actualSeed = seed != 0 ? seed : System.Environment.TickCount;
            var factory = new ClientFactory(stops, fares, actualSeed);
            Street = new Street(Load("Data/street", new StreetConfig()), stops, factory, shift, _cum[_cum.Length - 1]);

            // La ville autour : trafic, piétons, taxis concurrents (jalon 2).
            City = new CityLife(Load("Data/traffic", new CityConfig()), world.Data, Street, actualSeed + 17, sideOffset);
            _quality = controls.GetComponent<QualityView>();
            ApplyTrafficScale();
            _accidents = Load("Data/accidents", new AccidentConfig());
            _random = new System.Random(actualSeed + 31);
            var detector = taxi.gameObject.AddComponent<TaxiHitDetector>();
            detector.taxi = taxi;
            detector.PedestrianHit += OnPedestrianHit;
            detector.VehicleHit += OnVehicleHit;
            Save = gameObject.AddComponent<SaveService>();
            Save.street = this;
            Save.taxi = taxi;
            Save.Initialize(actualSeed, Load("Data/save", new SaveConfig()), Load("Data/owner", new Core.Career.OwnerConfig()));
            Save.InitHome(Load("Data/evening", new Core.Home.EveningConfig()));
            // Calendrier : le jour de la semaine règle les clients et le trafic (dimanche plus calme, jours de marché).
            _calendar = new Calendar(Load("Data/calendar", new CalendarConfig()));
            Today = _calendar.For(Save.Career.DayNumber);
            // Carburant : le réservoir laissé la veille (ou celui du départ d'une carrière).
            shift.Tank.Set(Core.Save.SaveSnapshot.TankAtDayStart(Save.Data, _fuel));
            // Réputation : celle de la veille (visible ou cachée selon reputation.json, question ouverte de Kevin).
            Street.Reputation = Core.Save.SaveSnapshot.LoadReputation(Save.Data, Load("Data/reputation", new Core.Career.ReputationConfig()));
            Street.SpawnRateScale = Today.ClientsFactor;
            ApplyTrafficScale();
            var trafficView = _trafficView = gameObject.AddComponent<TrafficView>();
            trafficView.baseMaterial = personMaterial;
            trafficView.City = City;
            // Le taxi du joueur prend les mêmes détails que ceux de Yaoundé (plaques, baguette, pastille).
            trafficView.Decorate(taxi.transform, TaxiFactory.Length, TaxiFactory.Width, true, 0);

            _markers = new RouteMarkersView(transform, controls.Overlay, controls.Font, _xz, _cum, sideOffset, personMaterial, markerMaterial, _block);
            foreach (var stop in stops.stops) _markers.AddStop(stop);
            if (_fuel.stations != null) foreach (var station in _fuel.stations) _markers.AddStation(station);
            _sounds = taxi.GetComponent<TaxiSounds>();
            if (_sounds == null) _sounds = taxi.gameObject.AddComponent<TaxiSounds>(); // pas de « ?? » avec un objet Unity
            _tutorial = new Tutorial(PlayerPrefs.GetInt(TutorialDoneKey, 0) == 0, shift.Ledger.Versement);
            BuildHud();
            _gauges = new ShiftGaugesView(controls.Overlay, controls.Font);
            _dryTank = new DryTankView(controls.Overlay, controls.Font);
            _clients = new RoadsideClientsView(transform, controls.Overlay, controls.Font, taxi, _trafficView, personMaterial, _block, sideOffset, ShortName);
            var radio = Load("Data/radio", new Core.Radio.RadioConfig());
            if (radio.enabled) _radio = new RadioView(controls.Overlay, controls.Font, taxi.gameObject, radio);
            var ambience = Load("Data/ambience", new AmbienceConfig());
            if (ambience.enabled)
            {
                var markets = new List<float>();
                foreach (var id in ambience.marketStops ?? new string[0])
                {
                    var stop = Street.FindStop(id);
                    if (stop != null) markets.Add(stop.distanceAlongRouteMeters);
                }
                _ambience = new AmbienceView(taxi.gameObject, ambience, markets.ToArray(), actualSeed + 67);
            }
            var police = Load("Data/police", new Core.Police.PoliceConfig());
            var dayCfg = Load("Data/day", new DayConfig());
            var dialogues = Load("Data/dialogues", new Core.Talk.DialogueConfig());
            if (dialogues.enabled)
            {
                _talk = new TalkView(controls.Overlay, controls.Font, taxi.gameObject, dialogues, actualSeed + 53);
                Street.FareDisputes = dialogues.FareRules();
                Street.DisputeRandom = new System.Random(actualSeed + 59);
            }
            var road = Load("Data/road", new Core.Road.RoadConfig());
            if (road.enabled)
                _road = new RoadView(controls.Overlay, controls.Font, road, _cum[_cum.Length - 1], Save.Data.career.vehicleDamage,
                    dayCfg.startHour * 60, dayCfg.endHour * 60, Today.Month, actualSeed + 61);
            if (police.enabled)
                _police = new PoliceView(controls.Overlay, controls.Font, police, Save.StartDayPapers(police, _paperNews), Save.Career.DayNumber, _cum[_cum.Length - 1],
                    dayCfg.startHour * 60, dayCfg.endHour * 60, actualSeed + 47);
            if (_police != null) foreach (var post in _police.Police.Schedule.Posts) _markers.AddPolicePost(post);
            _menu = new GameMenu(!TitleDone);
            _menuView = new GameMenuView(transform, controls.Font);
            _qualityView = controls.GetComponent<QualityView>();
            _settings.Volume = PlayerPrefs.GetFloat(VolumeKey, GameSettings.DefaultVolume);
            SoundMute.Apply(_settings.Volume);
            _settings.Vibration = PlayerPrefs.GetInt(VibrationKey, 1) == 1;
            Haptics.Enabled = _settings.Vibration;
            _strip = new RouteStripView(controls.Overlay, controls.Font, stops.stops, _cum[_cum.Length - 1]);
            _cabinView = new CabinPlanView(controls.Overlay, controls.Font, stops.stops);
        }

        private static T Load<T>(string resource, T fallback)
        {
            var text = Resources.Load<TextAsset>(resource);
            if (text != null) return JsonUtility.FromJson<T>(text.text);
            Debug.LogWarning($"[TaxiKmer] Resources/{resource} introuvable : valeurs par défaut.");
            return fallback;
        }

        /// <summary>Heure du jeu (6,5 = 6 h 30).</summary>
        private float Hour => Street.Shift.Clock.GameMinutes / 60f;

        /// <summary>Le taxi du joueur, pour le trafic (obstacle) et les piétons (ils ne traversent pas devant lui).</summary>
        private PlayerCar PlayerState()
        {
            var t = taxi.transform;
            var f = t.forward;
            f.y = 0f;
            f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            return new PlayerCar
            {
                X = t.position.x,
                Z = t.position.z,
                DirX = f.x,
                DirZ = f.z,
                Speed = taxi.ForwardSpeedMs,
                Length = TaxiFactory.Length,
                Width = TaxiFactory.Width,
            };
        }

        private void ApplyTrafficScale()
        {
            var scale = (_quality != null ? _quality.Current.trafficScale : 1f) * (_calendar != null ? Today.TrafficFactor : 1f)
                * (_road != null ? _road.Road.Weather.TrafficFactor(Street.Shift.Clock.GameMinutes) : 1f);
            City.Traffic.DensityScale = scale;
            City.Pedestrians.DensityScale = scale;
        }

        /// <summary>Position du taxi par rapport à l'itinéraire, maintenant (pour la sauvegarde).</summary>
        public TaxiOnRoute TaxiOnRouteNow() => TaxiState();

        private TaxiOnRoute TaxiState()
        {
            var p = taxi.transform.position;
            WorldGeometry.Project(_xz, _cum, p.x, p.z, out var along, out _);
            WorldGeometry.SampleAlong(_xz, _cum, along, out var rx, out var rz, out var dx, out var dz);
            var f = taxi.transform.forward;
            return new TaxiOnRoute
            {
                Along = along,
                // Signé : positif à droite dans le sens vers Étoudi, dont la droite est (dz, -dx).
                Lateral = (p.x - rx) * dz - (p.z - rz) * dx,
                Direction = f.x * dx + f.z * dz >= 0f ? 1 : -1,
                SpeedKmh = taxi.SpeedKmh,
            };
        }

        private void Update()
        {
            AllocProbe.BeginFrame();
            var dt = Time.deltaTime;
            var shift = Street.Shift;
            Core.World.SceneClock.Minute = shift.Clock.GameMinutesExact; // lumière du jour (rendu)

            // Menu d'abord : la touche qui ouvre la pause ne doit pas la refermer dans la même image.
            // Le bilan passe devant tout (l'écran titre ne reste pas affiché par-dessus).
            var pending = _menu.Screen == MenuScreen.Pause && !Street.DayFinished ? CurrentPendingChoices() : default; // seulement en pause (projection du taxi)
            if (_menu.Screen == MenuScreen.Settings && _qualityView != null) _menuView.QualityLabel = _qualityView.MenuLabel;
            ApplyMenu(_menuView.Update(Street.DayFinished ? MenuScreen.None : _menu.Screen, _settings, shift.Cabin.PassengerCount,
                _menu.Screen == MenuScreen.Pause ? PauseNote() : "", pending), pending);
            if (controls.PauseTriggered && !Street.DayFinished && _menu.Pause()) SetTimeStopped(true);
            controls.Locked = _menu.Frozen || _summaryView != null || (_police != null && _police.Active);
            // Écran titre (et ses réglages) : le jeu reste visible derrière, mais pas le HUD de conduite par-dessus.
            var onTitle = _menu.Screen == MenuScreen.Title || (_menu.Screen == MenuScreen.Settings && !_menu.TimeStopped);
            if (_hudCanvas == null) _hudCanvas = controls.Overlay.GetComponentInParent<Canvas>();
            if (_hudCanvas != null && _hudCanvas.enabled == onTitle) _hudCanvas.enabled = !onTitle;

            if (!Street.DayFinished && !_menu.Frozen)
            {
                shift.Clock.Advance(dt);
                shift.Drive(Mathf.Abs(taxi.SpeedKmh) / 3.6f * dt);
            }
            AllocProbe.Mark("menu");
            UpdateFuel(shift.Tank);

            var state = TaxiState();
            AllocProbe.Mark("carburant, position");
            Street.Update(dt, state);
            AllocProbe.Mark("Street.Update");
            ApplyTrafficScale();
            if (!_cityPopulated)
            {
                // À la première image : le taxi est alors posé à son départ (TaxiCar.Start), ou repris de la sauvegarde.
                _cityPopulated = true;
                if (Save.TryResume())
                {
                    state = TaxiState();
                    Toast($"Jour {Save.Career.DayNumber} ({Today.Name}) repris à {Street.Shift.Clock.Display}", 4f);
                }
                else
                {
                    var start = Load("Data/day", new DayConfig());
                    var career = Save.StartedNewCareer ? "Nouvelle carrière. " : "";
                    Toast($"{career}Jour {Save.Career.DayNumber}, {Today.Name} : le patron te veut sur la route de {start.startHour} h à {start.endHour} h", 6f);
                    var news = _calendar.Announcement(Today);
                    if (news.Length > 0) Toast(news, 6f);
                    // Papiers renouvelés, ou restés expirés faute d'épargne : après les annonces du jour (pile de 2 messages).
                    if (_paperNews.Count > 0) _paperNewsAt = Time.time + 6f;
                }
                City.Populate(Hour, PlayerState());
            }
            AllocProbe.Mark("début de journée");
            City.Update(dt, Hour, PlayerState());
            AllocProbe.Mark("City.Update");
            foreach (var lost in Street.Lost) OnClientLost(lost);
            if (_paperNewsAt >= 0f && Time.time >= _paperNewsAt)
            {
                _paperNewsAt = -1f;
                foreach (var paper in _paperNews) Toast(paper, 7f);
            }

            if (controls.HornTriggered)
            {
                Haptics.Play(HapticEvent.Honk);
                OnHonk(state);
            }
            if (Street.DryTankLeft > 0) Toast(FuelGauge.PassengersLeftMessage(Street.DryTankLeft), 6f);
            AllocProbe.Mark("klaxon, nouvelles");
            if (_police != null)
            {
                var policeDone = _police.Update(Street, state, !_menu.Frozen && _summaryView == null);
                if (policeDone.Length > 0) Toast(policeDone, 6f);
                if (_police.Active && !_policeWasActive) _talk?.Say(Core.Talk.TalkTriggers.Control, TalkView.AnyPassenger(Street));
                _policeWasActive = _police.Active;
            }
            AllocProbe.Mark("police");
            if (_road != null)
            {
                var roadSays = _road.Update(Street, state, !_menu.Frozen && _summaryView == null);
                if (roadSays.Length > 0) Toast(roadSays, 6f);
                if (_road.RainStarted) _talk?.Say(Core.Talk.TalkTriggers.Rain, TalkView.AnyPassenger(Street));
                if (_road.IncidentStarted) _talk?.Say(Core.Talk.TalkTriggers.Breakdown, TalkView.AnyPassenger(Street));
                Street.SpawnRateScale = Today.ClientsFactor * _road.Road.Weather.ClientsFactor(shift.Clock.GameMinutes);
            }
            AllocProbe.Mark("route");
            if (_radio != null) UpdateRadioNews();
            if (_talk != null)
            {
                var said = _talk.Update(dt, Street, state, !_menu.Frozen && _summaryView == null);
                if (said.Length > 0) Toast(said, 5f);
            }
            AllocProbe.Mark("dialogues");
            UpdateDryTank(state);
            // La radio se tait en pause et au bilan ; elle baisse quand un passager parle (jalon 5).
            _radio?.Update(dt, !Street.DayFinished && !_menu.Frozen && _summaryView == null, _talk != null && _talk.Speaking);
            _ambience?.Update(dt, Street, state.Along, taxi.transform.position, City.Traffic.Vehicles, Today.Market,
                _talk != null && _talk.Speaking, !_menu.Frozen && _summaryView == null);
            AllocProbe.Mark("radio, ambiance");
            var action = Street.AvailableAction(state);
            if (controls.ActionTriggered && action.Kind != StreetActionKind.None) OnAction(state);
            action = Street.AvailableAction(state);
            controls.ActionVisible = action.Kind != StreetActionKind.None;
            _actionKind = action.Kind;
            controls.ActionLabel = action.Kind switch
            {
                StreetActionKind.Drop => action.Count > 1 ? $"Faire descendre ({action.Count})" : "Faire descendre",
                StreetActionKind.Board => action.MoveFirst != null ? "Changer de place et monter" : "Faire monter",
                StreetActionKind.EndDay => "Terminer la journée",
                StreetActionKind.Refuel => FuelGauge.ActionLabel(action.FuelLitres, action.FuelCost),
                _ => "",
            };

            if (HudGauges.LastHour(shift.Clock) && !_lastHourShown && !Street.DayFinished)
            {
                _lastHourShown = true;
                Toast(HudGauges.LastHourMessage, 5f);
            }
            if (shift.Clock.IsOver && !_dayOverShown && !Street.DayFinished)
            {
                _dayOverShown = true;
                Toast("Fin de la journée : dépose tes passagers, ou arrête-toi pour terminer", 8f);
            }
            if (Street.DayFinished) ShowSummary();
            AllocProbe.Mark("action, bilan");
            UpdateTutorial(dt, state);
            AllocProbe.Mark("tutoriel");

            _clients.Sync(Street, City, _camera);
            AllocProbe.Mark("silhouettes");
            _markers.Sync(Street, _police, state.Along, _camera);
            AllocProbe.Mark("repères");
            UpdateHud();
            if (_cockpit == null) _cockpit = taxi.GetComponent<CockpitView>();
            if (_cockpit != null) _cockpit.Refresh(shift.Tank); // compteurs de la vue intérieure
            AllocProbe.Mark("HUD");
            _strip.Update(Street, state.Along, !Street.DayFinished);
            AllocProbe.Mark("frise");
            _cabinView.Update(Street.Shift.Cabin, !Street.DayFinished);
            AllocProbe.Mark("places");
        }

        /// <summary>Sous le titre de la pause : le portefeuille (épargne, factures, famille), puis l'état des papiers.</summary>
        private string PauseNote()
        {
            var wallet = Save.Home != null ? Save.Home.WalletLine(Save.Career.Savings, Save.Career.DayNumber) : "";
            var papers = _police != null ? _police.Police.Papers.Summary(_police.Police.Day) : "";
            return wallet.Length > 0 && papers.Length > 0 ? wallet + "\n" + papers : wallet + papers;
        }

        /// <summary>
        /// Choix qui attendent le joueur (contrôle, accrochage, négociation, refus de payer, panne sèche, crevaison, panne) :
        /// « Terminer la journée » est refusé tant qu'il y en a un (décision de Kevin du 23/11).
        /// </summary>
        private PendingChoices CurrentPendingChoices() =>
            Core.Ux.PendingChoices.Of(Street, TaxiState(), _police != null && _police.Active,
                _road != null ? _road.Crash.Pending : Core.Road.CrashChoice.None, _road?.Road.Car);

        private void ApplyMenu(MenuChoice choice, PendingChoices pending = default)
        {
            switch (choice)
            {
                case MenuChoice.StartDay:
                    _menu.StartDay();
                    TitleDone = true;
                    break;
                case MenuChoice.Resume: _menu.Resume(); break;
                case MenuChoice.OpenSettings: _menu.OpenSettings(); break;
                case MenuChoice.CloseSettings: _menu.CloseSettings(); break;
                case MenuChoice.EndDay:
                    if (_menu.EndDay(pending)) Street.EndDayNow(); // refusé tant qu'un choix attend (le bouton dit lequel)
                    break;
                case MenuChoice.CycleQuality:
                    var quality = controls.GetComponent<QualityView>();
                    if (quality != null) quality.Cycle();
                    break;
                case MenuChoice.ToggleVibration:
                    _settings.Vibration = !_settings.Vibration;
                    Haptics.Enabled = _settings.Vibration;
                    if (_settings.Vibration) Haptics.Play(HapticEvent.Board); // pour sentir que c'est revenu
                    PlayerPrefs.SetInt(VibrationKey, _settings.Vibration ? 1 : 0);
                    PlayerPrefs.Save();
                    break;
                case MenuChoice.VolumeDown:
                case MenuChoice.VolumeUp:
                    if (choice == MenuChoice.VolumeUp) _settings.VolumeUp(); else _settings.VolumeDown();
                    SoundMute.Apply(_settings.Volume);
                    PlayerPrefs.SetFloat(VolumeKey, _settings.Volume);
                    PlayerPrefs.Save();
                    break;
            }
            SetTimeStopped(_menu.TimeStopped);
        }

        /// <summary>Pause : physique, horloge et sons arrêtés (Time.timeScale = 0), rétablis à la reprise.</summary>
        private void SetTimeStopped(bool stop)
        {
            if (stop == _timeStopped) return;
            _timeStopped = stop;
            if (stop)
            {
                _savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else Time.timeScale = _savedTimeScale;
            AudioListener.pause = stop;
        }

        /// <summary>L'appli passe en arrière-plan (appel, notification) : la journée se met en pause.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused && Street != null && _menu != null && !Street.DayFinished && _menu.Pause()) SetTimeStopped(true);
        }

        private void OnDestroy() => SetTimeStopped(false);

        /// <summary>Tutoriel de la première journée : consigne sous le bouton contextuel, bouton concerné mis en avant.</summary>
        private void UpdateTutorial(float dt, TaxiOnRoute state)
        {
            var wasActive = _tutorial.Active;
            if (wasActive && !Street.DayFinished && !_menu.Frozen)
            {
                var accepted = false;
                foreach (var c in Street.Waiting) accepted |= c.State == RoadsideState.Accepted;
                _tutorial.Update(dt, new TutorialObservation
                {
                    SpeedKmh = state.SpeedKmh,
                    HasAcceptedClient = accepted,
                    Passengers = Street.Shift.Cabin.PassengerCount,
                    RidesPaid = Street.Shift.Ledger.RideCount,
                    // Le tutoriel parle de monter et descendre : le bouton de la station n'en fait pas partie.
                    ActionVisible = _actionKind == StreetActionKind.Board || _actionKind == StreetActionKind.Drop,
                });
                if (!_tutorial.Active)
                {
                    PlayerPrefs.SetInt(TutorialDoneKey, 1);
                    PlayerPrefs.Save();
                }
            }
            var show = _tutorial.Active && !Street.DayFinished && !_menu.Frozen;
            controls.Highlight = show ? _tutorial.Highlight : Core.Driving.DriveControl.None;
            _tutorialPanel.gameObject.SetActive(show);
            if (!show) return;
            var h = Screen.height;
            _tutorialText.text = _tutorial.Instruction;
            _tutorialText.fontSize = Mathf.RoundToInt(h * 0.032f);
            // Entre le plan des places (gauche) et la colonne du klaxon et de la radio (droite).
            var w = Mathf.Max(h * 0.6f, Mathf.Min(h * 1.1f, Screen.width - h * 1.12f));
            var r = _tutorialPanel.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -h * 0.29f); // sous la frise et la bulle des passagers
            r.sizeDelta = new Vector2(w, Mathf.Max(h * 0.09f, _tutorialText.preferredHeight + h * 0.03f));
        }

        private void OnHonk(TaxiOnRoute state)
        {
            var result = Street.Honk(state, out var client);
            if ((result == HonkResult.Accepted || result == HonkResult.AcceptedNeedsMove) && Street.PendingHaggle == null)
                _talk?.Say(Core.Talk.TalkTriggers.Price, client.Client.Id, TalkView.RideValues(Street, client.Client.DestinationStopId, client.Client.ProposedFare));
            switch (result)
            {
                case HonkResult.Accepted:
                    Toast($"OK pour {ShortName(client.Client.DestinationStopId)} ({Money(client.Client.ProposedFare)}) : arrête-toi");
                    break;
                case HonkResult.AcceptedNeedsMove:
                    Toast("OK, mais il faudra faire changer un passager de place");
                    break;
                case HonkResult.NoRoom:
                    Toast($"Pas de place pour ce client ({CorpulenceLabel(client.Client)})");
                    Haptics.Play(HapticEvent.Refused);
                    _cabinView.ShowRefused(client.Client);
                    break;
            }
        }

        /// <summary>Le taxi a touché un piéton : règle de Kevin (hôpital et soins, ou gendarmerie).</summary>
        private void OnPedestrianHit(int pedestrianId, float impactKmh)
        {
            if (Street == null || Street.DayFinished) return;
            var outcome = Street.PedestrianHit(_accidents, impactKmh, _random);
            if (outcome.Severity == InjurySeverity.None) return; // simple bousculade
            City.Pedestrians.Remove(pedestrianId);
            if (outcome.Arrested) return; // garde à vue : le bilan s'affiche (journée terminée)
            var who = outcome.Severity == InjurySeverity.Light ? "blessé léger" : "blessé grave";
            var hours = outcome.LostGameMinutes >= 60 ? $"{outcome.LostGameMinutes / 60} h {outcome.LostGameMinutes % 60:00}" : $"{outcome.LostGameMinutes} min";
            Toast($"Piéton renversé ({who}) : hôpital et soins -{Money(outcome.CareCost)}, {hours} perdues, tes passagers sont partis sans payer", 9f);
        }

        /// <summary>
        /// Le taxi a heurté un véhicule du trafic (jalon 6) : vitesse au choc et fautif d'après la simulation, puis la règle
        /// de Kevin (fuite option B si le joueur est fautif, poursuite si l'autre fuit) dans <see cref="RoadView"/>.
        /// </summary>
        private void OnVehicleHit(int vehicleId)
        {
            if (_road == null || Street == null || Street.DayFinished || City == null) return;
            foreach (var v in City.Traffic.Vehicles)
            {
                if (v.Id != vehicleId) continue;
                var said = _road.ReportCrash(Street, vehicleId, Core.Road.CollisionFault.Judge(PlayerState(), v));
                if (said.Length == 0) return;
                Haptics.Play(HapticEvent.Refused);
                Toast(said, 8f);
                return;
            }
        }

        /// <summary>Un client n'attend plus : on le dit au joueur si c'était le sien, ou s'il était tout près.</summary>
        private void OnClientLost(ClientLost lost)
        {
            if (lost.WasAccepted && lost.Reason == ClientLostReason.GaveUp)
            {
                Toast("Ton client en a eu marre d'attendre : il fait signe aux autres taxis");
                return;
            }
            if (lost.Reason != ClientLostReason.TookOtherTaxi) return;
            if (lost.WasAccepted)
            {
                Toast("Un bendskin a pris ton client avant que tu arrives !");
                return;
            }
            var place = City.Place(lost.Client);
            var d = new Vector2(place.X - taxi.transform.position.x, place.Z - taxi.transform.position.z).magnitude;
            var who = lost.ByMoto ? "Un bendskin" : "Un autre taxi";
            if (d < 120f) Toast($"{who} a pris le client pour {ShortName(lost.Client.Client.DestinationStopId)}");
        }

        private void OnAction(TaxiOnRoute state)
        {
            var candidate = Street.AvailableAction(state).Client;
            var outcome = Street.Perform(state);
            switch (outcome.Kind)
            {
                case StreetActionKind.Drop:
                    if (outcome.Paid > 0) StartPaymentPop(outcome.Paid);
                    _sounds.PlayDoor();
                    if (outcome.Paid > 0)
                    {
                        _sounds.PlayCoins();
                        Haptics.Play(HapticEvent.Payment);
                    }
                    foreach (var c in outcome.Dropped) { _clients.SpawnLeaving(c); _talk?.Forget(c.Id); }
                    if (outcome.Refusal == null && outcome.Dropped != null && outcome.Dropped.Count > 0) _talk?.Say(Core.Talk.TalkTriggers.Paid, outcome.Dropped[0].Id, TalkView.RideValues(Street, outcome.Dropped[0].DestinationStopId, outcome.Dropped[0].ProposedFare));
                    break;
                case StreetActionKind.Refuel:
                    if (outcome.FuelLitres > 0f)
                    {
                        _sounds.PlayCoins();
                        Haptics.Play(HapticEvent.Payment);
                        Toast(FuelGauge.Bought(outcome.FuelLitres, outcome.FuelCost, Street.Shift.Tank));
                    }
                    break;
                case StreetActionKind.Board:
                    if (outcome.Board == BoardResult.Boarded)
                    {
                        _sounds.PlayDoor();
                        Haptics.Play(HapticEvent.Board);
                        var moved = outcome.Moved != null ? "Un passager a changé de place. " : "";
                        Toast($"{moved}Monté : {ShortName(outcome.Boarded.DestinationStopId)}, {Money(outcome.Boarded.ProposedFare)}");
                        if (outcome.Moved != null) _talk?.Say(Core.Talk.TalkTriggers.SeatMove, outcome.Moved.Id);
                        else
                        {
                            var values = TalkView.RideValues(Street, outcome.Boarded.DestinationStopId, outcome.Boarded.ProposedFare);
                            _talk?.Say(Core.Talk.TalkTriggers.Boarding, outcome.Boarded.Id, values);
                            _talk?.Director.Follow(Core.Talk.TalkTriggers.Destination, outcome.Boarded.Id, values); // il précise où il descend
                        }
                    }
                    else if (outcome.Board == BoardResult.DayOver) Toast("La journée est finie");
                    else
                    {
                        Toast("Il ne rentre pas");
                        Haptics.Play(HapticEvent.Refused);
                        if (candidate != null) _cabinView.ShowRefused(candidate.Client);
                    }
                    break;
            }
        }

        /// <summary>« vers Emana » : le lieu à clients le plus proche d'une position de l'itinéraire (pour les flashs).</summary>
        private string PlaceNear(float along)
        {
            Stop best = null;
            foreach (var st in _stopList)
                if (best == null || Mathf.Abs(st.distanceAlongRouteMeters - along) < Mathf.Abs(best.distanceAlongRouteMeters - along)) best = st;
            return best != null ? $"vers {ShortName(best.id)}" : "";
        }

        /// <summary>Flashs d'information : pluie, contrôles volants, heures de pointe, jour de marché (radio.json → flashes).</summary>
        private void UpdateRadioNews()
        {
            if (Street.DayFinished) return;
            var minute = Street.Shift.Clock.GameMinutes;
            var controls = new List<(string, string)>();
            if (_police != null)
                foreach (var p in _police.Police.Schedule.Posts)
                    if (p.Flying && p.ActiveAt(minute)) controls.Add((p.Id, PlaceNear(p.Along)));
            var raining = _road != null && _road.Raining;
            var jam = _stopList.Length > 0 ? PlaceNear(_stopList[_stopList.Length - 1].distanceAlongRouteMeters) : "";
            foreach (var item in _news.Update(minute, raining, Today.Market, _calendar.MarketName, controls, jam))
                _radio.Radio.PushEvent(item.Event, item.Place);
        }

        /// <summary>Réservoir : vitesse limitée quand il est vide, messages de réserve et de panne sèche (une fois chacun).</summary>
        private void UpdateFuel(FuelTank tank)
        {
            if (tank == null) return;
            taxi.SpeedCapKmh = Mathf.Min(tank.SpeedCapKmh, _road != null ? _road.Road.SpeedCapKmh : float.PositiveInfinity);
            if (Street.DayFinished) return;
            if (!tank.IsLow) _lowFuelShown = _emptyFuelShown = false;
            if (tank.IsLow && !_lowFuelShown) { _lowFuelShown = true; Toast(FuelGauge.LowMessage, 5f); }
            if (tank.IsEmpty && !_emptyFuelShown)
            {
                _emptyFuelShown = true;
                Toast(FuelGauge.EmptyMessage, 7f);
                _talk?.Say(Core.Talk.TalkTriggers.Breakdown, TalkView.AnyPassenger(Street));
                Haptics.Play(HapticEvent.Refused);
            }
        }

        /// <summary>Panne sèche hors de la station : pousser ou appeler un technicien (<see cref="DryTankView"/>).</summary>
        private void UpdateDryTank(TaxiOnRoute state) =>
            _dryTank?.Update(Street, state, !_menu.Frozen && _summaryView == null, Toast, () =>
            {
                _sounds.PlayCoins();
                Haptics.Play(HapticEvent.Payment);
            });

        private void ShowSummary()
        {
            if (_summaryView != null) return;
            controls.Locked = true;
            controls.ActionVisible = false;
            _sounds.Muted = true;
            _hud.Clear();
            if (_road != null) Save.Data.career.vehicleDamage = _road.Road.Car.Damage; // les dégâts passent d'un jour à l'autre
            var closure = Save.CloseDay();
            _summaryView = gameObject.AddComponent<DaySummaryView>();
            if (Save.Home != null) _summaryView.GoHome = () => OpenHome(closure);
            var reputation = Street.Reputation != null && Street.Reputation.Visible
                ? Core.Career.DriverReputation.SummaryLine(Street.Reputation.Config, Street.Summary.Reputation, Street.Summary.ReputationChange) : "";
            _summaryView.Show(Street.Summary, closure, Street.Shift.Clock.Display, controls.Font, Today.Name, reputation);
            _summaryView.NewCareerRequested += Save.StartNewCareer;
        }

        /// <summary>Le soir à la maison, après le bilan (demande de Kevin du 09/12).</summary>
        private bool OpenHome(Core.Career.DayClosure closure)
        {
            if (_homeView != null || Save.Home == null || Save.Home.Evicted) return false;
            _homeView = gameObject.AddComponent<HomeEveningView>();
            _homeView.Done += DaySummaryView.ReloadForNextDay; // expulsé : la sauvegarde est marquée finie, la partie suivante repart de zéro
            _homeView.Show(Save, closure.DayNumber, closure.SavingsAfter - closure.SavingsBefore, controls.Font);
            return true;
        }

        private HomeEveningView _homeView;
        /// <summary>L'écran du soir à la maison (null avant).</summary>
        public HomeEveningView HomeView => _homeView;

        /// <summary>L'écran de bilan (null tant que la journée n'est pas terminée).</summary>
        public DaySummaryView SummaryView => _summaryView;

        /// <summary>Choix qui attendent le joueur (police, accrochage, marchandage, refus de payer, panne…), pour les tests et le pilote automatique.</summary>
        public PendingChoices Pending => CurrentPendingChoices();
        /// <summary>Systèmes affichés (null s'ils sont coupés dans leurs données).</summary>
        public PoliceView PoliceView => _police;
        public RoadView RoadView => _road;
        public TalkView TalkView => _talk;
        public RadioView RadioView => _radio;
        /// <summary>Longueur de l'itinéraire (m).</summary>
        public float RouteLength => _cum[_cum.Length - 1];
        /// <summary>Le menu (titre, pause, réglages) gèle le jeu.</summary>
        public bool MenuFrozen => _menu != null && _menu.Frozen;

        // ---------- Interface ----------

        private void BuildHud()
        {
            _hud = new HudMessagesView(controls.Overlay, controls.Font);
            _tutorialPanel = UiTheme.Panel(controls.Overlay, "Tutoriel", strong: true);
            _tutorialText = UiKit.NewText(_tutorialPanel.transform, UiTheme.Font, TextAnchor.MiddleCenter, UiTheme.Yellow);
            UiKit.Fill(_tutorialText.rectTransform, Screen.height * 0.015f);
            _tutorialPanel.gameObject.SetActive(false);
        }

        private void UpdateHud()
        {
            var shift = Street.Shift;
            _hud.UpdatePaymentPops(PayFrom(), _gauges.RevenueScreenPoint, shift.Ledger.Revenue);
            _gauges.Update(shift, Calendar.HudLabel(Today), _hud.RevenueShown, !Street.DayFinished,
                Street.Reputation != null && Street.Reputation.Visible ? Street.Reputation.HudLabel : "");
            _hud.Update(Street, _tutorialPanel.gameObject.activeSelf);
        }

        /// <summary>Point d'écran d'où jaillit le montant payé (au-dessus du taxi).</summary>
        private Vector2 PayFrom() => _camera != null
            ? (Vector2)_camera.WorldToScreenPoint(taxi.transform.position + Vector3.up * 2.2f)
            : new Vector2(Screen.width / 2f, Screen.height / 2f);

        private void Toast(string text, float seconds = 3f) => _hud.Toast(text, seconds);

        private void StartPaymentPop(int amount) =>
            _hud.StartPaymentPop(amount, PayFrom(), _gauges.RevenueScreenPoint, Street.Shift.Ledger.Revenue);

        private string ShortName(string stopId) => StopNames.Short(Street.FindStop(stopId)?.name ?? stopId);

        private static string CorpulenceLabel(Client c) => c.Corpulence switch
        {
            Core.Rides.Corpulence.Mince => "mince",
            Core.Rides.Corpulence.Costaud => "costaud",
            _ => "carrure normale",
        };

        private static string Money(int amount) => DaySummary.Money(amount);
    }
}
