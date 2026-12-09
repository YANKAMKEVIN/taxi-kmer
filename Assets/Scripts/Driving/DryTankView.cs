using TaxiKmer.Core.Fuel;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Panne sèche hors de la station (décision de Kevin, 2026-11-21) : deux boutons au milieu de l'écran (le taxi est
    /// arrêté), « Pousser le taxi » (au pas) ou « Appeler un technicien (prix, délai) » ; touches U et T au clavier
    /// (KeyMap). Toute la règle est dans Core. Sorti de <see cref="StreetView"/> le 09/12 (fichier trop gros).
    /// </summary>
    public sealed class DryTankView
    {
        private readonly Image _push, _technician;
        private readonly Text _pushText, _technicianText;

        public DryTankView(RectTransform overlay, Font font)
        {
            _push = UiKit.NewButton(overlay, font, FuelGauge.PushLabel, UiTheme.GlassStrong, out _pushText);
            _technician = UiKit.NewButton(overlay, font, "", UiTheme.Yellow, out _technicianText);
            _technicianText.color = UiTheme.Ink;
            _push.gameObject.SetActive(false);
            _technician.gameObject.SetActive(false);
        }

        /// <param name="allowed">Ni pause, ni bilan.</param>
        /// <param name="toast">Message à afficher.</param>
        /// <param name="paid">Le technicien est payé (son des pièces, vibration).</param>
        public void Update(Street street, TaxiOnRoute state, bool allowed, System.Action<string, float> toast, System.Action paid)
        {
            var show = allowed && street.DryTankChoice(state);
            _push.gameObject.SetActive(show);
            _technician.gameObject.SetActive(show);
            if (!show) return;

            var h = Screen.height;
            var bw = h * 0.6f;
            var bh = h * 0.11f;
            var y = h * 0.55f;
            UiKit.PlaceTopCenter(_push.rectTransform, y, bw, bh);
            _push.rectTransform.anchoredPosition = new Vector2(-bw * 0.55f, -y);
            UiKit.PlaceTopCenter(_technician.rectTransform, y, bw, bh);
            _technician.rectTransform.anchoredPosition = new Vector2(bw * 0.55f, -y);
            _pushText.fontSize = _technicianText.fontSize = Mathf.RoundToInt(h * 0.032f);
            _technicianText.text = FuelGauge.TechnicianLabel(street.TechnicianQuote());

            if (UiKit.Tapped(_push.rectTransform) || UiKit.KeyDown(KeyAction.PushTaxi))
            {
                if (street.PushTaxi()) toast(FuelGauge.PushingMessage, 5f);
            }
            else if (UiKit.Tapped(_technician.rectTransform) || UiKit.KeyDown(KeyAction.CallTechnician))
            {
                if (street.CallTechnician(out var call))
                {
                    paid();
                    toast(FuelGauge.TechnicianCame(call), 6f);
                }
            }
            var stillShown = street.DryTankChoice(state);
            _push.gameObject.SetActive(stillShown);
            _technician.gameObject.SetActive(stillShown);
        }
    }
}
