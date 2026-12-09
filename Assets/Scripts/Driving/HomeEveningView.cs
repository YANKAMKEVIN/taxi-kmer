using System.Collections.Generic;
using TaxiKmer.Core.Day;
using TaxiKmer.Core.Home;
using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Le soir à la maison (demande de Kevin du 09/12), après le bilan du jour : le portefeuille (épargne, gain du jour,
    /// forme de la famille), le repas du soir (bien manger, normal, rationner, sauter), les factures (loyer, électricité,
    /// eau, école) à payer ou à laisser en retard, puis « Dormir » : ce que la nuit a changé, et le jour suivant.
    /// Les règles sont dans <see cref="HomeEvening"/> (Core, testé) ; ce composant les affiche et les pilote.
    /// </summary>
    public sealed class HomeEveningView : MonoBehaviour
    {
        private SaveService _save;
        private HomeEvening _home;
        private Font _font;
        private int _day, _dayGain;
        private bool _slept;
        private NightResult _night;
        private float _payFlash = -10f;
        private string _payFlashText = "";

        private RectTransform _panel;
        private Text _title, _walletHead, _savings, _dayLine, _formeLabel, _mealHead, _billsHead, _note, _buttonLabel;
        private Image _formeBack, _formeFill, _button;
        private readonly List<(RationData ration, Image button, Text label)> _rations = new List<(RationData, Image, Text)>();
        private readonly List<(string id, Image row, Text label, Text amount, Text status, Image pay, Text payLabel)> _bills =
            new List<(string, Image, Text, Text, Text, Image, Text)>();

        public bool Visible { get; private set; }
        public bool Slept => _slept;
        public HomeEvening Home => _home;
        /// <summary>Le joueur demande le jour suivant (ou une nouvelle carrière après une expulsion).</summary>
        public event System.Action Done;

        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.55f);

        /// <param name="dayGain">Variation de l'épargne pendant la journée (bilan).</param>
        public void Show(SaveService save, int day, int dayGain, Font font)
        {
            if (Visible) return;
            Visible = true;
            _save = save;
            _home = save.Home;
            _font = font;
            _day = day;
            _dayGain = dayGain;
            _home.Begin(day);
            Build();
            Refresh();
        }

        // ---------- Actions (aussi pour le pilote automatique et les tests) ----------

        public void ChooseRation(string id)
        {
            if (_slept) return;
            if (_home.ChooseRation(id)) Haptics.Play(HapticEvent.Board);
            Refresh();
        }

        public bool PayBill(string id)
        {
            if (_slept) return false;
            var amount = _home.Pay(id, _save.Career.Savings);
            if (amount <= 0)
            {
                Haptics.Play(HapticEvent.Refused);
                _payFlash = Time.unscaledTime;
                _payFlashText = "Pas assez d'argent pour cette facture.";
                Refresh();
                return false;
            }
            _save.Career.PayFromSavings(amount);
            Haptics.Play(HapticEvent.Payment);
            _payFlash = Time.unscaledTime;
            _payFlashText = $"Payé : {DaySummary.Money(amount)}.";
            _save.SaveHome(); // l'argent est parti : on ne le perd pas si l'appli se ferme
            Refresh();
            return true;
        }

        /// <summary>« Dormir » : la nuit passe (repas, retards, forme, maladie), puis le bouton mène au jour suivant.</summary>
        public void Sleep()
        {
            if (_slept) return;
            _slept = true;
            _night = _home.Sleep(_save.Career.Savings, amount =>
            {
                _save.Career.PayFromSavings(amount);
                return _save.Career.Savings;
            }, new System.Random(_day * 7919 + _save.Career.Savings));
            _save.SaveHome();
            Refresh();
        }

        public void Continue()
        {
            if (!_slept) Sleep();
            Done?.Invoke();
        }

        private void Update()
        {
            if (!Visible) return;
            if (!_slept)
            {
                foreach (var (ration, button, _) in _rations)
                    if (UiKit.Tapped(button.rectTransform)) ChooseRation(ration.id);
                foreach (var b in _bills)
                    if (b.pay.gameObject.activeSelf && UiKit.Tapped(b.pay.rectTransform)) PayBill(b.id);
            }
            if (UiKit.Tapped(_button.rectTransform) || UiKit.KeyDown(KeyAction.Action))
            {
                if (_slept) Continue();
                else Sleep();
            }
            Layout();
        }

        // ---------- Construction ----------

        private void Build()
        {
            var canvasGo = new GameObject("Maison", typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 21; // au-dessus du bilan
            var root = (RectTransform)canvasGo.transform;

            var night = UiKit.NewImage(root, "Nuit", new Color(0.02f, 0.025f, 0.05f, 0.92f));
            UiKit.Fill(night.rectTransform);

            var panelImage = UiKit.NewImage(root, "Panneau", new Color(0.078f, 0.067f, 0.059f, 0.96f), UiKit.Rounded);
            _panel = panelImage.rectTransform;
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(0.5f, 0.5f);

            _title = UiTheme.Label(_panel, TextAnchor.UpperCenter, UiTheme.Yellow, bold: true);
            _walletHead = UiTheme.Label(_panel, TextAnchor.UpperLeft, Dim);
            _walletHead.text = "PORTEFEUILLE";
            _savings = UiTheme.Label(_panel, TextAnchor.UpperLeft, Color.white, bold: true);
            _dayLine = UiTheme.Label(_panel, TextAnchor.UpperLeft, Dim);
            _formeLabel = UiTheme.Label(_panel, TextAnchor.UpperLeft, Color.white);
            _formeBack = UiKit.NewImage(_panel, "Forme", new Color(1f, 1f, 1f, 0.12f), UiKit.Rounded);
            _formeFill = UiKit.NewImage(_formeBack.rectTransform, "Niveau", UiTheme.Green, UiKit.Rounded);

            _mealHead = UiTheme.Label(_panel, TextAnchor.UpperLeft, Dim);
            _mealHead.text = "REPAS DU SOIR · PRIX ET FORME DE LA FAMILLE";
            foreach (var r in _home.Config.rations)
            {
                var b = UiKit.NewButton(_panel, UiTheme.Font, "", UiTheme.ButtonIdle, out var label);
                label.supportRichText = true;
                _rations.Add((r, b, label));
            }

            _billsHead = UiTheme.Label(_panel, TextAnchor.UpperLeft, Dim);
            _billsHead.text = "FACTURES";
            foreach (var bill in _home.Family.bills)
            {
                var row = UiKit.NewImage(_panel, "Facture " + bill.id, new Color(1f, 1f, 1f, 0.05f), UiKit.Rounded);
                var label = UiTheme.Label(row.rectTransform, TextAnchor.MiddleLeft, Color.white);
                var amount = UiTheme.Label(row.rectTransform, TextAnchor.MiddleRight, Color.white, bold: true);
                var status = UiTheme.Label(row.rectTransform, TextAnchor.MiddleLeft, Dim);
                var pay = UiKit.NewButton(row.rectTransform, UiTheme.Bold, "Payer", UiTheme.Yellow, out var payLabel);
                payLabel.color = UiTheme.Ink;
                _bills.Add((bill.id, row, label, amount, status, pay, payLabel));
            }

            _note = UiTheme.Label(_panel, TextAnchor.UpperCenter, Color.white);
            _note.horizontalOverflow = HorizontalWrapMode.Wrap;
            _button = UiKit.NewButton(_panel, UiTheme.Bold, "Dormir", UiTheme.Yellow, out _buttonLabel);
            _buttonLabel.color = UiTheme.Ink;
        }

        /// <summary>Textes et couleurs d'après l'état de la soirée.</summary>
        private void Refresh()
        {
            _title.text = _slept ? $"La nuit du jour {_day}" : $"Le soir à la maison — jour {_day}";
            var savings = _save.Career.Savings;
            _savings.text = DaySummary.Money(savings);
            _savings.color = savings < 0 ? UiTheme.Red : UiTheme.Yellow;
            _dayLine.text = (_dayGain >= 0 ? "Journée : +" : "Journée : ") + DaySummary.Money(_dayGain) + $" · {_home.People} personnes";
            _formeLabel.text = $"Famille : {HomeEvening.FormeLabel(_home.Forme)} ({_home.Forme}/100)";
            var forme = _home.Forme / 100f;
            _formeFill.color = forme >= 0.45f ? UiTheme.Green : forme >= 0.3f ? UiTheme.Yellow : UiTheme.Red;

            foreach (var (ration, button, label) in _rations)
            {
                var chosen = _home.Ration == ration;
                var cost = _home.RationCost(ration);
                var effect = ration.forme > 0 ? $"+{ration.forme}" : ration.forme.ToString();
                label.text = $"{ration.label}\n<size={Mathf.RoundToInt(Screen.height * 0.026f)}>{(cost > 0 ? DaySummary.Money(cost) : "gratuit")} · {effect}</size>";
                button.color = chosen ? UiTheme.Yellow : UiTheme.ButtonIdle;
                label.color = chosen ? UiTheme.Ink : Color.white;
            }

            var due = _home.Bills(all: true);
            foreach (var b in _bills)
            {
                var info = due.Find(d => d.Id == b.id);
                var paid = _home.PaidTonight(b.id);
                var bill = System.Array.Find(_home.Family.bills, x => x.id == b.id);
                b.label.text = bill.label;
                if (paid)
                {
                    b.amount.text = "Payé";
                    b.amount.color = UiTheme.Green;
                    b.status.text = "Réglé ce soir";
                }
                else if (info.Total > 0)
                {
                    b.amount.text = DaySummary.Money(info.Total);
                    b.amount.color = info.ConsequenceActive || info.LastWarning ? UiTheme.Red : Color.white;
                    b.status.text = _home.BillStatus(info);
                }
                else
                {
                    b.amount.text = DaySummary.Money(_home.Amount(bill));
                    b.amount.color = Dim;
                    b.status.text = $"Le jour {info.NextDueDay}";
                }
                b.status.color = info.ConsequenceActive || info.LastWarning ? UiTheme.Red : Dim;
                var canPay = !_slept && !paid && info.Total > 0;
                b.pay.gameObject.SetActive(canPay);
                if (canPay)
                {
                    var affordable = savings >= info.Total;
                    b.pay.color = affordable ? UiTheme.Yellow : new Color(1f, 1f, 1f, 0.12f);
                    b.payLabel.color = affordable ? UiTheme.Ink : Dim;
                }
            }

            if (_slept)
            {
                var lines = new List<string>();
                if (_night.FoodCost > 0) lines.Add($"Repas : -{DaySummary.Money(_night.FoodCost)}.");
                lines.AddRange(_night.Messages);
                if (_night.CareCost > 0) lines.Add($"Soins : -{DaySummary.Money(_night.CareCost)}.");
                var change = _night.FormeAfter - _night.FormeBefore;
                lines.Add(change == 0 ? "La forme de la famille ne bouge pas." : change > 0 ? $"La famille reprend des forces (+{change})." : $"La famille s'affaiblit ({change}).");
                _note.text = string.Join("\n", lines);
                _buttonLabel.text = _home.Evicted ? "Nouvelle carrière" : "Jour suivant";
            }
            else
            {
                var total = _home.BillsTotal();
                _note.text = total > 0
                    ? $"Factures de ce soir : {DaySummary.Money(total)}. Ce qui n'est pas payé passe en retard."
                    : "Pas de facture ce soir. Choisis le repas, puis va dormir.";
                _buttonLabel.text = "Dormir";
            }
            Layout();
        }

        // ---------- Mise en page (fractions de la hauteur d'écran, comme le bilan) ----------

        private void Layout()
        {
            float h = Screen.height;
            var w = Mathf.Min(h * 1.7f, Screen.width * 0.95f);
            var ph = h * 0.92f;
            _panel.sizeDelta = new Vector2(w, ph);
            var pad = h * 0.045f;

            Place(_title, pad, h * 0.03f, w - 2 * pad, h * 0.08f, h * 0.055f);

            // Colonne de gauche : le portefeuille.
            var leftW = w * 0.3f;
            Place(_walletHead, pad, h * 0.13f, leftW, h * 0.04f, h * 0.026f);
            Place(_savings, pad, h * 0.17f, leftW, h * 0.08f, h * 0.06f);
            Place(_dayLine, pad, h * 0.255f, leftW, h * 0.04f, h * 0.026f);
            Place(_formeLabel, pad, h * 0.33f, leftW, h * 0.045f, h * 0.03f);
            UiKit.PlaceTopLeft(_formeBack.rectTransform, pad, h * 0.39f, leftW * 0.9f, h * 0.03f);
            var fr = _formeFill.rectTransform;
            fr.anchorMin = Vector2.zero;
            fr.anchorMax = new Vector2(Mathf.Clamp01(_home.Forme / 100f), 1f);
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            _formeFill.enabled = _home.Forme > 0;

            // Colonne de droite : le repas, puis les factures.
            var x = pad + leftW + pad;
            var rightW = w - x - pad;
            Place(_mealHead, x, h * 0.13f, rightW, h * 0.04f, h * 0.026f);
            var n = Mathf.Max(1, _rations.Count);
            var gap = h * 0.015f;
            var bw = (rightW - gap * (n - 1)) / n;
            for (var i = 0; i < _rations.Count; i++)
            {
                var (_, button, label) = _rations[i];
                UiKit.PlaceTopLeft(button.rectTransform, x + i * (bw + gap), h * 0.175f, bw, h * 0.11f);
                label.fontSize = Mathf.RoundToInt(h * 0.031f);
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            Place(_billsHead, x, h * 0.31f, rightW, h * 0.04f, h * 0.026f);
            var rowH = h * 0.068f;
            for (var i = 0; i < _bills.Count; i++)
            {
                var b = _bills[i];
                UiKit.PlaceTopLeft(b.row.rectTransform, x, h * 0.355f + i * (rowH + h * 0.01f), rightW, rowH);
                var payW = h * 0.2f;
                Place(b.label, h * 0.02f, rowH * 0.08f, rightW * 0.4f, rowH * 0.5f, h * 0.03f);
                Place(b.status, h * 0.02f, rowH * 0.52f, rightW * 0.5f, rowH * 0.42f, h * 0.022f);
                Place(b.amount, rightW * 0.42f, 0f, rightW - rightW * 0.42f - payW - h * 0.04f, rowH, h * 0.032f);
                UiKit.PlaceTopLeft(b.pay.rectTransform, rightW - payW - h * 0.012f, rowH * 0.14f, payW, rowH * 0.72f);
                b.payLabel.fontSize = Mathf.RoundToInt(h * 0.03f);
            }

            // Note (factures de ce soir, ou ce que la nuit a changé), au-dessus du bouton.
            var flash = Time.unscaledTime - _payFlash < 2.5f && !_slept;
            var noteText = flash ? _payFlashText : null;
            var lines = (noteText ?? _note.text).Split('\n').Length;
            Place(_note, pad, h * 0.675f, w - 2 * pad, h * 0.1f, h * Mathf.Min(0.028f, 0.1f / Mathf.Max(1, lines) * 0.75f));
            if (flash) _note.text = noteText;
            else if (_payFlashText.Length > 0) { _payFlashText = ""; Refresh(); return; }

            var br = _button.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
            br.pivot = new Vector2(0.5f, 0f);
            br.sizeDelta = new Vector2(h * 0.6f, h * 0.11f);
            br.anchoredPosition = new Vector2(0f, h * 0.03f);
            _buttonLabel.fontSize = Mathf.RoundToInt(h * 0.048f);
        }

        private static void Place(Text t, float x, float y, float w, float hgt, float fontPx)
        {
            UiKit.PlaceTopLeft(t.rectTransform, x, y, w, hgt);
            t.fontSize = Mathf.RoundToInt(fontPx);
        }
    }
}
