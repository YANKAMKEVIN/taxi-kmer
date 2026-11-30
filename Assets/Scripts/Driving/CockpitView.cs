using TaxiKmer.Core.Fuel;
using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Vue intérieure du taxi (immersion, demande de Kevin du 30/11) : habitacle (Core/World/CockpitBuilder), volant qui
    /// tourne avec la direction, et compteurs lisibles sur la planche de bord (vitesse en grand, carburant), dans une
    /// petite toile en 3D. Affiché seulement quand la caméra est à l'intérieur.
    /// </summary>
    public sealed class CockpitView : MonoBehaviour
    {
        public TaxiCar taxi;

        private GameObject _root;
        private Transform _wheel;
        private Text _speed, _fuel;
        private Image _fuelFill;
        private int _shownKmh = -1;
        private static Mesh s_interior, s_wheel;

        public bool Visible
        {
            get => _root != null && _root.activeSelf;
            set
            {
                if (_root == null) return;
                _root.SetActive(value);
                // La carrosserie vue de l'intérieur masque tout (faces à l'envers, toit à hauteur des yeux) : on la cache
                // en vue intérieure, le capot de l'habitacle la remplace devant le pare-brise.
                if (value)
                {
                    _hidden.Clear();
                    foreach (var r in GetComponentsInChildren<Renderer>())
                        if (r.enabled && !r.transform.IsChildOf(_root.transform)) { r.enabled = false; _hidden.Add(r); }
                }
                else
                {
                    foreach (var r in _hidden) if (r != null) r.enabled = true;
                    _hidden.Clear();
                }
            }
        }

        private readonly System.Collections.Generic.List<Renderer> _hidden = new System.Collections.Generic.List<Renderer>();

        private void Awake()
        {
            if (taxi == null) taxi = GetComponent<TaxiCar>();
            _root = new GameObject("Habitacle");
            _root.transform.SetParent(transform, false);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string name, Color c, float smooth)
            {
                var m = new Material(shader) { name = name };
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", smooth);
                return m;
            }
            var plastic = Mat("Plastique de planche", new Color(0.07f, 0.07f, 0.075f), 0.35f);
            var trim = Mat("Garnitures", new Color(0.2f, 0.19f, 0.18f), 0.2f);
            var seat = Mat("Sièges", new Color(0.16f, 0.12f, 0.1f), 0.1f);

            var body = new GameObject("Planche et montants");
            body.transform.SetParent(_root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = s_interior != null ? s_interior : s_interior = VehicleMeshes.ToMesh("Habitacle", CockpitBuilder.Build(), 4);
            var r = body.AddComponent<MeshRenderer>();
            // Peinture du capot : celle de la carrosserie du taxi (jaune), sinon un jaune taxi.
            var carrosserie = transform.Find("Carrosserie");
            var paint = carrosserie != null ? carrosserie.GetComponent<MeshRenderer>().sharedMaterial : Mat("Peinture", UiTheme.Yellow, 0.6f);
            r.sharedMaterials = new[] { plastic, trim, seat, paint };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var wheel = new GameObject("Volant");
            wheel.transform.SetParent(_root.transform, false);
            var c = CockpitBuilder.WheelCenter;
            wheel.transform.localPosition = new Vector3(c.X, c.Y, c.Z);
            wheel.transform.localRotation = Quaternion.Euler(-CockpitBuilder.WheelTiltDeg, 0f, 0f);
            if (s_wheel == null)
            {
                var set = new MeshSet();
                var w = CockpitBuilder.Wheel();
                var target = set.Get(0);
                target.Vertices.AddRange(w.Vertices);
                target.Uvs.AddRange(w.Uvs);
                target.Triangles.AddRange(w.Triangles);
                s_wheel = VehicleMeshes.ToMesh("Volant", set, 1);
            }
            wheel.AddComponent<MeshFilter>().sharedMesh = s_wheel;
            wheel.AddComponent<MeshRenderer>().sharedMaterial = plastic;
            _wheel = wheel.transform;

            BuildGauges();
            _root.SetActive(false);
        }

        /// <summary>Compteurs : petite toile en 3D sur la casquette, tournée vers le chauffeur.</summary>
        private void BuildGauges()
        {
            var go = new GameObject("Compteurs", typeof(Canvas));
            go.transform.SetParent(_root.transform, false);
            var g = CockpitBuilder.GaugesCenter;
            go.transform.localPosition = new Vector3(g.X, g.Y, g.Z);
            go.transform.localRotation = Quaternion.Euler(50f, 0f, 0f); // incliné vers les yeux du chauffeur
            go.transform.localScale = Vector3.one * 0.001f; // 1 unité de toile = 1 mm
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(380f, 140f);
            var back = UiKit.NewImage(rt, "Fond", new Color(0.02f, 0.02f, 0.025f, 1f), UiKit.Rounded);
            UiKit.Fill(back.rectTransform);
            _speed = UiKit.NewText(rt, UiTheme.Bold, TextAnchor.MiddleCenter, Color.white);
            _speed.fontSize = 72;
            _speed.supportRichText = true;
            _speed.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.PlaceTopLeft(_speed.rectTransform, 90f, 10f, 200f, 100f);
            _fuel = UiKit.NewText(rt, UiTheme.Font, TextAnchor.MiddleLeft, UiTheme.Muted);
            _fuel.fontSize = 22;
            UiKit.PlaceTopLeft(_fuel.rectTransform, 20f, 104f, 160f, 30f);
            var track = UiKit.NewImage(rt, "Jauge", new Color(1f, 1f, 1f, 0.15f), UiKit.Rounded);
            UiKit.PlaceTopLeft(track.rectTransform, 190f, 114f, 170f, 10f);
            _fuelFill = UiKit.NewImage(track.rectTransform, "Carburant", UiTheme.Yellow, UiKit.Rounded);
        }

        /// <summary>Volant et compteurs à jour (appelé chaque image par la scène, réservoir pour la jauge).</summary>
        public void Refresh(FuelTank tank)
        {
            if (!Visible || taxi == null) return;
            // Volant : jusqu'à 1,5 tour de chaque côté visuellement réduit à ±120° (lisible).
            _wheel.localRotation = Quaternion.Euler(-CockpitBuilder.WheelTiltDeg, 0f, 0f) * Quaternion.Euler(0f, 0f, -taxi.Command.Steer * 120f);
            var kmh = Mathf.RoundToInt(taxi.SpeedKmh);
            if (kmh != _shownKmh)
            {
                _shownKmh = kmh;
                _speed.text = $"{kmh}<size=26> km/h</size>";
            }
            if (tank != null)
            {
                var r = _fuelFill.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = new Vector2(Mathf.Clamp01(tank.Fraction), 1f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                _fuelFill.color = tank.IsLow ? UiTheme.Red : UiTheme.Yellow;
                _fuel.text = FuelGauge.Label(tank);
            }
        }
    }
}
