using TaxiKmer.Core.Day;
using TaxiKmer.Core.Fuel;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Coin haut gauche du HUD, interface B « épurée » (30/11) : un panneau de verre fumé avec l'heure en grand (le jour
    /// dessous et une fine barre de journée qui se vide), la recette en jaune et la jauge de versement qui passe au vert
    /// une fois couvert ; dessous, une fine bande avec le carburant et la réputation. Valeurs et textes calculés par
    /// <see cref="HudGauges"/> (Core).
    /// </summary>
    public sealed class ShiftGaugesView
    {
        private readonly RectTransform _root;
        private readonly Image _panel, _band;
        private readonly Text _clock;
        private readonly Text _day;
        private readonly Image _dayTrack, _dayFill;
        private readonly Text _caption;
        private readonly Image _gaugeTrack, _gaugeFill;
        private readonly Text _revenue;
        private readonly Image _fuelTrack, _fuelFill;
        private readonly Text _fuel;
        private readonly Text _reputation;
        private static readonly Color FuelColor = new Color(1f, 1f, 1f, 0.85f);
        private static readonly Color FuelLow = UiTheme.Red;

        private static readonly Color Track = new Color(1f, 1f, 1f, 0.18f);
        private static readonly Color DayColor = new Color(1f, 1f, 1f, 0.7f);
        private static readonly Color Filling = UiTheme.Yellow;
        private static readonly Color Covered = UiTheme.Green;
        private static readonly Color LateColor = new Color(1f, 0.6f, 0.15f, 1f);

        // Panneau (fractions de la hauteur d'écran).
        private const float X0 = 0.04f, Y0 = 0.035f, PanelW = 0.5f, PanelH = 0.13f, BandH = 0.05f;

        /// <summary>Bas du bloc (fraction de la hauteur d'écran depuis le haut) : ce qui suit dans le HUD se place dessous.</summary>
        public static float BottomFraction => Y0 + PanelH + 0.01f + BandH;

        public ShiftGaugesView(RectTransform overlay, Font font)
        {
            var go = new GameObject("Horloge et versement", typeof(RectTransform));
            go.transform.SetParent(overlay, false);
            _root = (RectTransform)go.transform;
            UiKit.Fill(_root);
            _panel = UiTheme.Panel(_root, "Panneau");
            _band = UiTheme.Panel(_root, "Carburant et réputation");
            _clock = UiTheme.Label(_root, TextAnchor.UpperLeft, Color.white, bold: true);
            _dayTrack = UiKit.NewImage(_root, "Journée", Track, UiKit.Rounded);
            _dayFill = UiKit.NewImage(_dayTrack.transform, "Reste", DayColor, UiKit.Rounded);
            _day = UiTheme.Label(_root, TextAnchor.UpperLeft, UiTheme.Muted);
            _revenue = UiTheme.Label(_root, TextAnchor.UpperLeft, UiTheme.Yellow, bold: true);
            _caption = UiTheme.Label(_root, TextAnchor.UpperLeft, UiTheme.Muted);
            _gaugeTrack = UiKit.NewImage(_root, "Versement", Track, UiKit.Rounded);
            _gaugeFill = UiKit.NewImage(_gaugeTrack.transform, "Recette", Filling, UiKit.Rounded);
            _fuelTrack = UiKit.NewImage(_root, "Carburant", Track, UiKit.Rounded);
            _fuelFill = UiKit.NewImage(_fuelTrack.transform, "Réservoir", FuelColor, UiKit.Rounded);
            _fuel = UiTheme.Label(_root, TextAnchor.MiddleLeft, Color.white);
            _reputation = UiTheme.Label(_root, TextAnchor.MiddleRight, UiTheme.Muted);
        }

        /// <summary>Texte de l'heure (la fin de journée le colore et le fait battre).</summary>
        public Text Clock => _clock;

        public void Update(Shift shift, string dayLabel, int shownRevenue, bool visible, string reputationLabel = "")
        {
            _root.gameObject.SetActive(visible);
            if (!visible) return;
            float h = Screen.height;
            float x = h * X0, y = h * Y0;
            UiKit.PlaceTopLeft(_panel.rectTransform, x, y, h * PanelW, h * PanelH);

            // Colonne de gauche : l'heure, le jour, la barre de journée.
            _clock.text = shift.Clock.Display;
            // Dernière heure : l'horloge passe à l'orange et bat doucement ; après l'heure de fin, orange fixe.
            var lastHour = HudGauges.LastHour(shift.Clock);
            var late = lastHour || shift.Clock.IsOver;
            _clock.color = late ? LateColor : Color.white;
            _clock.fontSize = Mathf.RoundToInt(h * 0.052f * (lastHour ? 1f + 0.08f * UiKit.Pulse(3.5f) : 1f));
            UiKit.PlaceTopLeft(_clock.rectTransform, x + h * 0.028f, y + h * 0.012f, h * 0.17f, h * 0.065f);
            _day.text = dayLabel;
            _day.fontSize = Mathf.RoundToInt(h * 0.021f);
            UiKit.PlaceTopLeft(_day.rectTransform, x + h * 0.03f, y + h * 0.074f, h * 0.17f, h * 0.03f);
            _dayFill.color = late ? LateColor : DayColor;
            UiKit.PlaceTopLeft(_dayTrack.rectTransform, x + h * 0.03f, y + h * 0.106f, h * 0.13f, h * 0.007f);
            Fill(_dayFill.rectTransform, HudGauges.DayLeft(shift.Clock));

            // Colonne de droite : la recette en jaune, la légende du versement, la jauge.
            var versement = shift.Ledger.Versement;
            // Le compteur défile : la jauge et la légende suivent ce qu'il affiche, moins le carburant et les frais
            // déjà payés dans la journée (ils passent avant le versement, comme au bilan).
            var spent = shift.Ledger.FuelCost + shift.Ledger.ExpensesTotal;
            var toward = HudGauges.TowardVersement(shownRevenue, shift.Ledger.FuelCost, shift.Ledger.ExpensesTotal);
            var covered = HudGauges.VersementCovered(toward, versement);
            var rx = x + h * 0.2f;
            _revenue.text = DaySummary.Money(shownRevenue);
            _revenue.fontSize = Mathf.RoundToInt(h * 0.045f);
            UiKit.PlaceTopLeft(_revenue.rectTransform, rx, y + h * 0.014f, h * 0.28f, h * 0.06f);
            _caption.text = HudGauges.VersementCaption(toward, versement, spent);
            _caption.fontSize = Mathf.RoundToInt(h * 0.019f);
            _caption.horizontalOverflow = HorizontalWrapMode.Wrap; // reste dans le panneau (rapetisse si besoin)
            _caption.resizeTextForBestFit = true;
            _caption.resizeTextMaxSize = _caption.fontSize;
            _caption.resizeTextMinSize = Mathf.RoundToInt(h * 0.014f);
            _caption.color = covered ? Covered : UiTheme.Muted;
            UiKit.PlaceTopLeft(_caption.rectTransform, rx, y + h * 0.068f, h * 0.28f, h * 0.028f);
            UiKit.PlaceTopLeft(_gaugeTrack.rectTransform, rx, y + h * 0.103f, h * 0.27f, h * 0.01f);
            Fill(_gaugeFill.rectTransform, HudGauges.VersementFill(toward, versement));
            _gaugeFill.color = covered ? Covered : Filling;

            // Bande dessous : carburant (rouge sur la réserve) et réputation.
            var by = y + h * (PanelH + 0.01f);
            UiKit.PlaceTopLeft(_band.rectTransform, x, by, h * PanelW, h * BandH);
            _reputation.enabled = !string.IsNullOrEmpty(reputationLabel);
            _reputation.text = reputationLabel;
            _reputation.fontSize = Mathf.RoundToInt(h * 0.019f);
            UiKit.PlaceTopLeft(_reputation.rectTransform, x + h * 0.25f, by, h * 0.23f, h * BandH);
            var tank = shift.Tank;
            _fuelTrack.gameObject.SetActive(tank != null);
            _fuel.enabled = tank != null;
            _band.gameObject.SetActive(tank != null || _reputation.enabled);
            if (tank == null) return;
            var low = tank.IsLow;
            UiKit.PlaceTopLeft(_fuelTrack.rectTransform, x + h * 0.03f, by + h * 0.021f, h * 0.09f, h * 0.008f);
            Fill(_fuelFill.rectTransform, tank.Fraction);
            _fuelFill.color = low ? FuelLow : FuelColor;
            _fuel.text = FuelGauge.Label(tank);
            _fuel.color = low ? FuelLow : Color.white;
            _fuel.fontSize = Mathf.RoundToInt(h * 0.019f);
            UiKit.PlaceTopLeft(_fuel.rectTransform, x + h * 0.13f, by, h * 0.12f, h * BandH);
        }

        /// <summary>Centre du compteur de recette, en pixels d'écran (le montant payé y file).</summary>
        public Vector2 RevenueScreenPoint
        {
            get
            {
                float h = Screen.height;
                return new Vector2(h * (X0 + 0.32f), h - h * (Y0 + 0.04f));
            }
        }

        /// <summary>Remplit la barre de la gauche jusqu'à la fraction donnée.</summary>
        private static void Fill(RectTransform r, float fraction)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.gameObject.SetActive(fraction > 0.001f);
        }
    }
}
