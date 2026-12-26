using System.Collections.Generic;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Traffic;
using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Clients au bord de la route : silhouettes (largeur selon la carrure), anneau et zone d'arrêt du client accepté,
    /// bulles « Étoudi, 500 ! » de ceux qui appellent (bordure : rentre, à déplacer, ne rentre pas), passagers déposés.
    /// Sorti de <see cref="StreetView"/> le 09/12 (fichier trop gros).
    /// </summary>
    public sealed class RoadsideClientsView
    {
        /// <summary>Bulle d'un client : fond sombre arrondi, pointe, bordure, carrure, texte.</summary>
        private sealed class Bubble
        {
            public RectTransform Root;
            public Image Border;
            public Image Pointer;
            public Image Build;
            public Text Text;
        }

        private sealed class Person
        {
            public GameObject Root;
            public GameObject AcceptedMark;
            public Transform Ring;
            public Transform Arm;
        }

        private const int RingSegments = 16;

        private static readonly Color BubbleFits = new Color(0.3f, 0.85f, 0.4f);
        private static readonly Color BubbleNeedsMove = new Color(1f, 0.6f, 0.15f);
        private static readonly Color BubbleNoRoom = new Color(1f, 0.3f, 0.25f);

        private static readonly Color[] Shirts =
        {
            new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.15f, 0.6f, 0.3f),
            new Color(0.95f, 0.6f, 0.1f), new Color(0.55f, 0.25f, 0.6f), new Color(0.9f, 0.9f, 0.85f),
            new Color(0.1f, 0.1f, 0.12f), new Color(0.0f, 0.55f, 0.6f),
        };

        private readonly Transform _parent;
        private readonly RectTransform _overlay;
        private readonly Font _font;
        private readonly TaxiCar _taxi;
        private readonly TrafficView _traffic;
        private readonly Material _material;
        private readonly MaterialPropertyBlock _block;
        private readonly float _sideOffset;
        private readonly System.Func<string, string> _shortName;

        private readonly Dictionary<RoadsideClient, Person> _people = new Dictionary<RoadsideClient, Person>();
        private readonly List<Bubble> _bubbles = new List<Bubble>();
        private readonly List<Rect> _placed = new List<Rect>();
        // Ensembles réutilisés d'une image à l'autre (pas d'allocation par image).
        private readonly HashSet<RoadsideClient> _seen = new HashSet<RoadsideClient>();
        private readonly List<RoadsideClient> _gone = new List<RoadsideClient>();
        private readonly List<RoadsideClient> _calling = new List<RoadsideClient>();
        private readonly System.Comparison<RoadsideClient> _byDistance;
        private Vector3 _sortFrom;

        public RoadsideClientsView(Transform parent, RectTransform overlay, Font font, TaxiCar taxi, TrafficView traffic,
            Material material, MaterialPropertyBlock block, float sideOffset, System.Func<string, string> shortName)
        {
            _parent = parent;
            _overlay = overlay;
            _font = font;
            _taxi = taxi;
            _traffic = traffic;
            _material = material;
            _block = block;
            _sideOffset = sideOffset;
            _shortName = shortName;
            _byDistance = CompareByDistance;
        }

        private int CompareByDistance(RoadsideClient a, RoadsideClient b) =>
            (_people[a].Root.transform.position - _sortFrom).sqrMagnitude.CompareTo((_people[b].Root.transform.position - _sortFrom).sqrMagnitude);

        /// <summary>À chaque image : une silhouette par client qui attend, une bulle par client qui appelle.</summary>
        public void Sync(Street street, CityLife city, Camera camera, bool showBubbles = true)
        {
            _seen.Clear();
            foreach (var c in street.Waiting) _seen.Add(c);
            _gone.Clear();
            foreach (var kv in _people)
                if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var c in _gone)
            {
                Object.Destroy(_people[c].Root);
                _people.Remove(c);
            }

            _calling.Clear();
            foreach (var c in street.Waiting)
            {
                if (!_people.TryGetValue(c, out var person)) _people[c] = person = MakePerson(c, city);
                var accepted = c.State == RoadsideState.Accepted;
                person.AcceptedMark.SetActive(accepted);
                if (accepted)
                {
                    var k = WorldMarkers.RingPulse(Time.time);
                    person.Ring.localScale = new Vector3(k, 1f, k);
                }
                if (c.Calling) _calling.Add(c);
                // Il lève le bras et l'agite tant qu'il appelle (pas une fois accepté : il attend, bras baissé).
                var waving = c.Calling && !accepted && showBubbles;
                if (person.Arm.gameObject.activeSelf != waving) person.Arm.gameObject.SetActive(waving);
                if (waving) person.Arm.localRotation = Quaternion.Euler(0f, 0f, -(38f + 28f * Mathf.Sin(Time.time * 9f + person.Root.GetHashCode())));  // le bras part vers le haut, penché vers l'extérieur, et s'agite
            }
            if (!showBubbles) _calling.Clear(); // menu ou pause : aucune bulle par-dessus
            // Le plus proche d'abord : sa bulle reste à sa place, les suivantes montent si elles la chevauchent.
            _sortFrom = _taxi.transform.position;
            _calling.Sort(_byDistance);
            _placed.Clear();
            for (var i = 0; i < _calling.Count; i++)
            {
                var c = _calling[i];
                ShowBubble(i, _people[c].Root.transform.position + Vector3.up * 2.4f, c.Client, street, camera);
            }
            for (var i = _calling.Count; i < _bubbles.Count; i++) _bubbles[i].Root.gameObject.SetActive(false);
        }

        private GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color) =>
            PropParts.Make(parent, type, pos, scale, color, _material, _block);

        private Person MakePerson(RoadsideClient c, CityLife city)
        {
            // Sur le trottoir de la chaussée de son sens (CityLife), tourné vers les taxis qui arrivent.
            var place = city.Place(c);
            var pos = new Vector3(place.X, 0f, place.Z);
            var root = new GameObject("Client " + c.Client.Id);
            root.transform.SetParent(_parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(place.FaceX, 0f, place.FaceZ), Vector3.up));

            var look = c.Client.Id.GetHashCode() & 0x7fffffff;
            var shirt = Shirts[look % Shirts.Length];
            PeopleMeshes.Dress(PeopleMeshes.Build(root.transform, "Silhouette"), Corpulence(c.Client.Corpulence), look, shirt, _traffic.Paint);
            // Client accepté : anneau jaune qui pulse au sol sous lui, et zone d'arrêt dessinée sur la voie devant lui
            // (le taxi s'y arrête pour le faire monter ; local +z = vers la route).
            var mark = new GameObject("Client accepté");
            mark.transform.SetParent(root.transform, false);
            var yellow = new Color(1f, 0.8f, 0.05f);
            var ring = new GameObject("Anneau").transform;
            ring.SetParent(mark.transform, false);
            for (var i = 0; i < RingSegments; i++)
            {
                var a = i * 360f / RingSegments;
                var seg = Part(ring, PrimitiveType.Cube, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.03f, 0.8f),
                    new Vector3(0.34f, 0.02f, 0.12f), yellow);
                seg.transform.localRotation = Quaternion.Euler(0f, a, 0f);
            }
            Part(mark.transform, PrimitiveType.Cube, new Vector3(0f, 0.02f, _sideOffset - _taxi.laneOffset), new Vector3(8f, 0.02f, 2.4f),
                new Color(1f, 0.85f, 0.2f));
            mark.SetActive(false);
            // Bras droit levé qui salue le taxi quand le client appelle : pivot à l'épaule, caché tant qu'il n'appelle pas.
            var arm = new GameObject("Bras qui appelle").transform;
            arm.SetParent(root.transform, false);
            arm.localPosition = new Vector3(0.23f, 1.4f, 0.04f);
            var skinColor = PeopleMeshes.Skins[(look / 3) % PeopleMeshes.Skins.Length];
            Part(arm, PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0f), new Vector3(0.13f, 0.34f, 0.13f), skinColor);   // bras de la couleur de sa peau
            Part(arm, PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.16f, 0.2f, 0.1f), skinColor);       // main ouverte
            arm.gameObject.SetActive(false);
            return new Person { Root = root, AcceptedMark = mark, Ring = ring, Arm = arm };
        }

        /// <summary>Le passager déposé descend à droite du taxi, puis disparaît.</summary>
        public void SpawnLeaving(Client c)
        {
            var t = _taxi.transform;
            var go = new GameObject("Client déposé");
            go.transform.SetPositionAndRotation(t.position + t.right * 2.5f, Quaternion.LookRotation(t.right, Vector3.up));
            var look = c.Id.GetHashCode() & 0x7fffffff;
            PeopleMeshes.Dress(PeopleMeshes.Build(go.transform, "Silhouette"), Corpulence(c.Corpulence), look, Shirts[look % Shirts.Length], _traffic.Paint);
            Object.Destroy(go, 5f);
        }

        private static int Corpulence(Corpulence c) => c == Core.Rides.Corpulence.Mince ? 0 : c == Core.Rides.Corpulence.Costaud ? 2 : 1;

        private Bubble NewBubble()
        {
            var go = new GameObject("Bulle", typeof(RectTransform));
            go.transform.SetParent(_overlay, false);
            var b = new Bubble { Root = (RectTransform)go.transform };
            b.Root.anchorMin = b.Root.anchorMax = Vector2.zero;
            b.Root.pivot = new Vector2(0.5f, 0f);
            var dark = new Color(0.06f, 0.06f, 0.08f, 0.9f);
            b.Pointer = UiKit.NewImage(b.Root, "Pointe", dark);
            b.Pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var bg = UiKit.NewImage(b.Root, "Fond", dark, UiKit.Rounded);
            UiKit.Fill(bg.rectTransform);
            b.Border = UiKit.NewImage(b.Root, "Bordure", BubbleFits, UiKit.Frame);
            UiKit.Fill(b.Border.rectTransform);
            b.Build = UiKit.NewImage(b.Root, "Carrure", new Color(1f, 1f, 1f, 0.9f), UiKit.Rounded);
            b.Text = UiKit.NewText(b.Root, _font, TextAnchor.MiddleLeft, Color.white);
            b.Text.horizontalOverflow = HorizontalWrapMode.Overflow;
            b.Text.supportRichText = true;
            return b;
        }

        private void ShowBubble(int index, Vector3 world, Client client, Street street, Camera camera)
        {
            while (_bubbles.Count <= index) _bubbles.Add(NewBubble());
            var bubble = _bubbles[index];
            var screen = camera != null ? camera.WorldToScreenPoint(world) : Vector3.back;
            var visible = screen.z > 0f;
            bubble.Root.gameObject.SetActive(visible);
            if (!visible) return;
            var h = Screen.height;
            var font = Mathf.RoundToInt(h * Mathf.Clamp(0.7f / screen.z, 0.028f, 0.045f));
            bubble.Text.fontSize = font;
            // Destination en blanc, prix en jaune et en gras (« Étoudi, 500 ! »).
            bubble.Text.text = $"{_shortName(client.DestinationStopId)}, <b><color=#FFD21A>{client.ProposedFare}</color></b> !";

            var fit = CabinPlan.Fit(street.Shift.Cabin, client);
            bubble.Border.color = fit == SeatFit.Fits ? BubbleFits : fit == SeatFit.NeedsMove ? BubbleNeedsMove : BubbleNoRoom;

            // Icône de carrure : un buste plus ou moins large, à gauche du texte.
            var pad = font * 0.45f;
            var iconH = font * 0.9f;
            var iconW = iconH * CabinPlan.SilhouetteWidth(client.Corpulence) * 0.8f;
            var iconSlot = iconH * 0.8f;
            var textW = bubble.Text.preferredWidth;
            var size = new Vector2(pad + iconSlot + pad * 0.6f + textW + pad, font * 1.6f);
            var pointer = font * 0.45f;
            var x = ScreenFit.ClampCenter(screen.x, size.x, Screen.width, h * 0.02f); // jamais coupée au bord de l'écran

            var pos = new Vector2(x, Mathf.Min(screen.y + pointer * 0.7f, h * 0.8f - font * 1.6f)); // jamais sur la jauge ni la frise du haut
            var cap = h * 0.8f - size.y; // plafond : sous la jauge et la frise du haut
            var startY = pos.y;
            var up = true; // les bulles montent ; au plafond, elles repartent vers le bas
            for (var guard = 0; guard < 12; guard++)
            {
                var r = new Rect(pos.x - size.x / 2f, pos.y, size.x, size.y);
                var overlap = false;
                foreach (var p in _placed)
                {
                    if (!p.Overlaps(r)) continue;
                    overlap = true;
                    if (up)
                    {
                        pos.y = p.yMax + 2f;
                        if (pos.y > cap) { up = false; pos.y = Mathf.Max(0f, startY - size.y - 2f); }
                    }
                    else pos.y = Mathf.Max(0f, p.yMin - size.y - 2f);
                    break;
                }
                if (!overlap) { _placed.Add(r); break; }
            }
            bubble.Root.sizeDelta = size;
            bubble.Root.anchoredPosition = pos;

            var pr = bubble.Pointer.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0f);
            pr.pivot = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(pointer, pointer);
            pr.anchoredPosition = Vector2.zero;
            // Seule la bulle la plus proche garde sa pointe : les autres sont empilées au-dessus.
            bubble.Pointer.enabled = pos.y <= screen.y + pointer;

            var ir = bubble.Build.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
            ir.pivot = new Vector2(0.5f, 0.5f);
            ir.anchoredPosition = new Vector2(pad + iconSlot / 2f, 0f);
            ir.sizeDelta = new Vector2(iconW, iconH);

            var tr = bubble.Text.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 0.5f);
            tr.pivot = new Vector2(0f, 0.5f);
            tr.anchoredPosition = new Vector2(pad + iconSlot + pad * 0.6f, 0f);
            tr.sizeDelta = new Vector2(textW + 2f, size.y);
        }
    }
}
