using System.Collections.Generic;
using TaxiKmer.Core.Fuel;
using TaxiKmer.Core.Police;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Ux;
using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Repères le long de l'itinéraire : colonnes des destinations des passagers (avec nom et nombre à l'écran),
    /// stations-service et postes de contrôle provisoires (primitives), texte « Contrôle » quand le taxi approche.
    /// Sorti de <see cref="StreetView"/> le 09/12 (fichier trop gros).
    /// </summary>
    public sealed class RouteMarkersView
    {
        private readonly Transform _parent;
        private readonly RectTransform _overlay;
        private readonly Font _font;
        private readonly float[] _xz, _cum;
        private readonly float _sideOffset;
        private readonly Material _material, _markerMaterial;
        private readonly MaterialPropertyBlock _block;
        private readonly Dictionary<string, GameObject> _stopMarkers = new Dictionary<string, GameObject>();
        private readonly List<(ControlPost post, GameObject root, Transform officer)> _posts = new List<(ControlPost, GameObject, Transform)>();
        private readonly List<Image> _labels = new List<Image>();
        private readonly List<Rect> _labelRects = new List<Rect>();

        public RouteMarkersView(Transform parent, RectTransform overlay, Font font, float[] xz, float[] cum, float sideOffset,
            Material material, Material markerMaterial, MaterialPropertyBlock block)
        {
            _parent = parent;
            _overlay = overlay;
            _font = font;
            _xz = xz;
            _cum = cum;
            _sideOffset = sideOffset;
            _material = material;
            _markerMaterial = markerMaterial;
            _block = block;
        }

        private GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color) =>
            PropParts.Make(parent, type, pos, scale, color, _material, _block);

        public void AddStop(Stop stop)
        {
            WorldGeometry.SampleAlong(_xz, _cum, stop.distanceAlongRouteMeters, out var x, out var z, out _, out _);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Repère " + stop.name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_parent, false);
            go.transform.position = new Vector3(x, 6f, z);
            go.transform.localScale = new Vector3(0.6f, 6f, 0.6f);
            if (_markerMaterial != null) go.GetComponent<MeshRenderer>().sharedMaterial = _markerMaterial;
            go.SetActive(false);
            _stopMarkers[stop.id] = go;
        }

        /// <summary>Station-service provisoire (auvent et pompe en primitives) à droite de la route dans le sens vers Étoudi.</summary>
        public void AddStation(StationData station)
        {
            WorldGeometry.SampleAlong(_xz, _cum, station.distanceAlongRouteMeters, out var x, out var z, out var dx, out var dz);
            var right = new Vector3(dz, 0f, -dx);
            var root = new GameObject("Station " + station.name);
            root.transform.SetParent(_parent, false);
            root.transform.SetPositionAndRotation(new Vector3(x, 0f, z) + right * (_sideOffset + 6f),
                Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up));
            var white = new Color(0.92f, 0.92f, 0.9f);
            var red = new Color(0.8f, 0.12f, 0.1f);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 4.2f, 0f), new Vector3(9f, 0.4f, 6f), white);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 4.55f, 0f), new Vector3(9.1f, 0.3f, 6.1f), red);
            foreach (var px in new[] { -3.5f, 3.5f })
                Part(root.transform, PrimitiveType.Cube, new Vector3(px, 2f, 0f), new Vector3(0.3f, 4f, 0.3f), white);
            Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0f), new Vector3(0.8f, 1.6f, 0.5f), red);
            Part(root.transform, PrimitiveType.Cube, new Vector3(-5.5f, 3f, -2.5f), new Vector3(0.25f, 6f, 0.25f), white);
            Part(root.transform, PrimitiveType.Cube, new Vector3(-5.5f, 6.2f, -2.5f), new Vector3(1.6f, 1.2f, 0.2f), red);
        }

        /// <summary>
        /// Poste de contrôle (tâche 4.5, primitives provisoires) à droite de la route dans le sens vers Étoudi : fixe =
        /// abri bleu, barrière rouge et blanche, plots ; volant = plots et pick-up de police. Un policier attend au bord
        /// de la chaussée (il s'avance quand il arrête le taxi). Règle d'affichage : <see cref="PoliceMarkers"/>.
        /// </summary>
        public void AddPolicePost(ControlPost post)
        {
            WorldGeometry.SampleAlong(_xz, _cum, post.Along, out var x, out var z, out var dx, out var dz);
            var right = new Vector3(dz, 0f, -dx);
            var root = new GameObject(PoliceMarkers.Label(post) + " " + post.Id);
            root.transform.SetParent(_parent, false);
            // Repère local : +x vers l'extérieur de la route, -x vers la chaussée, +z dans le sens de la marche.
            root.transform.SetPositionAndRotation(new Vector3(x, 0f, z) + right * (_sideOffset + 2.5f),
                Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up));
            var blue = new Color(0.1f, 0.2f, 0.45f);
            var white = new Color(0.92f, 0.92f, 0.9f);
            var red = new Color(0.8f, 0.12f, 0.1f);
            var orange = new Color(1f, 0.45f, 0.05f);
            if (!post.Flying)
            {
                Part(root.transform, PrimitiveType.Cube, new Vector3(2.5f, 1.3f, 0f), new Vector3(2.4f, 2.6f, 2.4f), blue);
                Part(root.transform, PrimitiveType.Cube, new Vector3(2.5f, 2.75f, 0f), new Vector3(2.8f, 0.3f, 2.8f), white);
                Part(root.transform, PrimitiveType.Cube, new Vector3(0.6f, 0.6f, 3f), new Vector3(0.3f, 1.2f, 0.3f), white);
                for (var i = 0; i < 4; i++) // barrière rabattue le long du bord, bandes rouges et blanches
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0.6f, 1.1f, 3.6f + i * 0.9f), new Vector3(0.15f, 0.15f, 0.9f), i % 2 == 0 ? red : white);
            }
            else
            {
                Part(root.transform, PrimitiveType.Cube, new Vector3(2.2f, 0.8f, 0f), new Vector3(1.9f, 1f, 4.4f), blue);
                Part(root.transform, PrimitiveType.Cube, new Vector3(2.2f, 1.6f, 0.8f), new Vector3(1.8f, 0.7f, 1.8f), blue);
                Part(root.transform, PrimitiveType.Cube, new Vector3(2.2f, 2.05f, 0.8f), new Vector3(0.9f, 0.15f, 0.3f), red);
            }
            foreach (var cz in new[] { -6f, -3f, 3f }) // plots
                Part(root.transform, PrimitiveType.Cylinder, new Vector3(-0.8f, 0.35f, cz), new Vector3(0.35f, 0.35f, 0.35f), orange);
            var officer = new GameObject("Policier").transform;
            officer.SetParent(root.transform, false);
            officer.localPosition = new Vector3(0f, 0f, -1f);
            Part(officer, PrimitiveType.Capsule, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.85f, 0.45f), new Color(0.25f, 0.3f, 0.2f));
            Part(officer, PrimitiveType.Sphere, new Vector3(0f, 1.82f, 0f), Vector3.one * 0.26f, new Color(0.35f, 0.22f, 0.14f));
            Part(officer, PrimitiveType.Cylinder, new Vector3(0f, 2f, 0f), new Vector3(0.32f, 0.05f, 0.32f), blue); // képi
            root.SetActive(false);
            _posts.Add((post, root, officer));
        }

        /// <summary>
        /// À chaque image : colonnes des destinations des passagers à bord, puis postes de contrôle (visibles selon
        /// <see cref="PoliceMarkers.Visible"/>, policier sur la chaussée pendant qu'il arrête le taxi).
        /// </summary>
        public void Sync(Street street, PoliceView police, float taxiAlong, Camera camera)
        {
            var shown = 0;
            foreach (var kv in _stopMarkers)
            {
                var count = street.Shift.Cabin.PassengersFor(kv.Key).Count;
                kv.Value.SetActive(count > 0);
                if (count == 0 || street.DayFinished) continue;
                ShowLabel(shown++, kv.Value.transform.position + Vector3.up * 6.8f,
                    WorldMarkers.DestinationLabel(street.FindStop(kv.Key)?.name ?? kv.Key, count), camera);
            }
            if (police != null)
            {
                var minute = street.Shift.Clock.GameMinutes;
                var current = police.Active ? police.Police.CurrentPost : null;
                foreach (var (post, root, officer) in _posts)
                {
                    var visible = PoliceMarkers.Visible(post, minute);
                    root.SetActive(visible);
                    if (!visible) continue;
                    officer.localPosition = new Vector3(PoliceMarkers.Holding(post, current) ? -3f : 0f, 0f, -1f);
                    if (!street.DayFinished && PoliceMarkers.LabelShown(post, taxiAlong))
                        ShowLabel(shown++, root.transform.position + Vector3.up * 3.6f, PoliceMarkers.Label(post), camera);
                }
            }
            for (var i = shown; i < _labels.Count; i++) _labels[i].gameObject.SetActive(false);
        }

        /// <summary>Nom du lieu et nombre de passagers qui y descendent, au-dessus de la colonne (texte d'écran).</summary>
        private void ShowLabel(int index, Vector3 world, string text, Camera camera)
        {
            while (_labels.Count <= index)
            {
                var bg = UiKit.NewImage(_overlay, "Nom du repère", new Color(0.06f, 0.3f, 0.14f, 0.82f), UiKit.Rounded);
                var r = bg.rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0.5f, 0f);
                var t = UiKit.NewText(bg.transform, _font, TextAnchor.MiddleCenter, Color.white);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.Fill(t.rectTransform);
                _labels.Add(bg);
            }
            var label = _labels[index];
            var screen = camera != null ? camera.WorldToScreenPoint(world) : Vector3.back;
            var visible = screen.z > 0f;
            label.gameObject.SetActive(visible);
            if (!visible) return;
            var h = Screen.height;
            var text2 = label.GetComponentInChildren<Text>();
            text2.text = text;
            text2.fontSize = Mathf.RoundToInt(h * Mathf.Clamp(1.2f / screen.z, 0.026f, 0.04f));
            var size = new Vector2(text2.preferredWidth + h * 0.03f, text2.fontSize * 1.6f);
            label.rectTransform.sizeDelta = size;
            // Les repères lointains se rejoignent à l'écran : un nom qui en chevauche un autre monte d'un cran (vu le 30/11).
            if (index == 0) _labelRects.Clear();
            var pos = new Vector2(screen.x, screen.y);
            for (var guard = 0; guard < 6; guard++)
            {
                var rect = new Rect(pos.x - size.x / 2f, pos.y, size.x, size.y);
                var hit = false;
                foreach (var other in _labelRects)
                    if (other.Overlaps(rect)) { pos.y = other.yMax + h * 0.006f; hit = true; break; }
                if (!hit) break;
            }
            _labelRects.Add(new Rect(pos.x - size.x / 2f, pos.y, size.x, size.y));
            label.rectTransform.anchoredPosition = pos;
        }
    }
}
