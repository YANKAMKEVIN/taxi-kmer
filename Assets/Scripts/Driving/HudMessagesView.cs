using System.Collections.Generic;
using TaxiKmer.Core.Day;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Messages du haut de l'écran (deux lignes, le plus récent en haut, dans des pastilles de verre fumé), rappel de
    /// fin de journée en bas, et montant payé qui jaillit du taxi vers le compteur de recette.
    /// Sorti de <see cref="StreetView"/> le 09/12 (fichier trop gros).
    /// </summary>
    public sealed class HudMessagesView
    {
        private readonly RectTransform _overlay;
        private readonly Font _font;
        private readonly Text[] _lines = new Text[2];
        private readonly Image[] _panels = new Image[2];
        private readonly MessageStack _messages = new MessageStack(2);
        private readonly List<string> _buffer = new List<string>();
        private readonly List<(Text text, float start, int amount)> _pops = new List<(Text, float, int)>();
        private readonly RollingCounter _revenue = new RollingCounter(0);
        private readonly Text _endReminder;

        /// <summary>Recette affichée par le compteur (rattrape la vraie après l'animation des paiements).</summary>
        public int RevenueShown => _revenue.Shown;

        public HudMessagesView(RectTransform overlay, Font font)
        {
            _overlay = overlay;
            _font = font;
            for (var i = 0; i < _lines.Length; i++)
            {
                // Interface B : chaque message dans une pastille de verre fumé (posée avant le texte : dessous).
                _panels[i] = UiTheme.Panel(overlay, "Message");
                var pr = _panels[i].rectTransform;
                pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 1f);
                _lines[i] = NewText(TextAnchor.MiddleCenter);
                var tr = _lines[i].rectTransform;
                tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(0.5f, 1f);
            }

            // Rappel de fin de journée, en petit en bas au centre (entre les flèches et les pédales).
            _endReminder = NewText(TextAnchor.LowerCenter);
            _endReminder.color = new Color(1f, 0.75f, 0.35f);
            _endReminder.horizontalOverflow = HorizontalWrapMode.Wrap;
            var er = _endReminder.rectTransform;
            er.anchorMin = er.anchorMax = er.pivot = new Vector2(0.5f, 0f);
        }

        private Text NewText(TextAnchor anchor)
        {
            var go = new GameObject("Texte", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_overlay, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiTheme.SoftShadow(t);
            return t;
        }

        public void Toast(string text, float seconds = 3f) => _messages.Push(text, seconds, Time.time);

        /// <summary>Bilan : plus de messages ni de paiements en vol.</summary>
        public void Clear()
        {
            _messages.Clear();
            foreach (var p in _pops) Object.Destroy(p.text.gameObject);
            _pops.Clear();
        }

        /// <param name="belowTutorial">La consigne du tutoriel est affichée : les messages passent dessous.</param>
        public void Update(Street street, bool belowTutorial)
        {
            var h = Screen.height;
            var shift = street.Shift;
            var reminder = street.DayFinished ? "" : HudGauges.EndOfDayReminder(shift.Clock, shift.Cabin.PassengerCount);
            _endReminder.enabled = reminder.Length > 0;
            _endReminder.text = reminder;
            _endReminder.fontSize = Mathf.RoundToInt(h * 0.03f);
            _endReminder.rectTransform.anchoredPosition = new Vector2(0f, h * 0.07f);
            _endReminder.rectTransform.sizeDelta = new Vector2(Mathf.Max(h * 0.4f, Screen.width - h * 1.2f), h * 0.1f);

            // Messages empilés sur deux lignes (le plus récent en haut), sous la consigne du tutoriel si elle est affichée.
            var lines = _buffer;
            if (street.DayFinished) lines.Clear();
            else _messages.CopyVisible(Time.time, lines);
            var top = belowTutorial ? h * 0.42f : h * 0.36f;
            for (var i = 0; i < _lines.Length; i++)
            {
                var line = _lines[i];
                line.enabled = i < lines.Count;
                _panels[i].gameObject.SetActive(line.enabled);
                if (!line.enabled) continue;
                line.text = lines[i];
                // Entre le plan des places (gauche) et le klaxon (droite) ; un message long rapetisse au lieu de déborder
                // de l'écran (vu le 27/11 : le message d'accrochage sortait des deux côtés).
                line.fontSize = Mathf.RoundToInt(h * (i == 0 ? 0.034f : 0.028f));
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                line.resizeTextForBestFit = true;
                line.resizeTextMaxSize = line.fontSize;
                line.resizeTextMinSize = Mathf.RoundToInt(h * 0.022f);
                line.color = i == 0 ? Color.white : UiTheme.Muted;
                var maxW = Mathf.Min(h * 1.3f, Screen.width - h * 0.9f);
                var lineY = -(top + i * h * 0.075f);
                line.rectTransform.anchoredPosition = new Vector2(0f, lineY);
                line.rectTransform.sizeDelta = new Vector2(maxW - h * 0.05f, h * 0.065f);
                var pr = _panels[i].rectTransform;
                pr.anchoredPosition = new Vector2(0f, lineY);
                pr.sizeDelta = new Vector2(Mathf.Min(maxW, line.preferredWidth + h * 0.06f), h * 0.065f);
            }
        }

        /// <summary>Le montant payé jaillit du taxi en jaune, grossit, puis file vers le compteur de recette.</summary>
        public void StartPaymentPop(int amount, Vector2 from, Vector2 to, int revenue)
        {
            var t = NewText(TextAnchor.MiddleCenter);
            t.text = $"+{DaySummary.Money(amount)}";
            t.color = new Color(1f, 0.85f, 0.15f);
            t.fontStyle = FontStyle.Bold;
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(0.5f, 0.5f);
            _pops.Add((t, Time.time, amount));
            UpdatePaymentPops(from, to, revenue);
        }

        /// <param name="from">Point d'écran au-dessus du taxi.</param>
        /// <param name="to">Point d'écran du compteur de recette.</param>
        /// <param name="revenue">Recette réelle de la journée.</param>
        public void UpdatePaymentPops(Vector2 from, Vector2 to, int revenue)
        {
            var h = Screen.height;
            for (var i = _pops.Count - 1; i >= 0; i--)
            {
                var (text, start, amount) = _pops[i];
                var elapsed = Time.time - start;
                if (PaymentPop.Arrived(elapsed))
                {
                    _revenue.SetTarget(_revenue.Target + amount);
                    Object.Destroy(text.gameObject);
                    _pops.RemoveAt(i);
                    continue;
                }
                PaymentPop.Sample(elapsed, out var scale, out var travel);
                text.fontSize = Mathf.Max(1, Mathf.RoundToInt(h * 0.06f * scale));
                text.rectTransform.sizeDelta = new Vector2(h * 0.6f, h * 0.1f);
                text.rectTransform.anchoredPosition = Vector2.Lerp(from, to, travel);
            }
            // Recette changée sans animation (ex. tests) : le compteur la rattrape.
            if (_pops.Count == 0 && _revenue.Target != revenue) _revenue.SetTarget(revenue);
            _revenue.Step(Time.deltaTime);
        }
    }
}
