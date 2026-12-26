using TaxiKmer.Core.Ux;
using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>Ce que le joueur a choisi dans le menu cette image.</summary>
    public enum MenuChoice
    {
        None,
        StartDay,
        Resume,
        OpenSettings,
        CloseSettings,
        EndDay,
        VolumeDown,
        VolumeUp,
        ToggleVibration,
        CycleQuality,
    }

    /// <summary>
    /// Écran titre « Taxi Kmer » (Commencer la journée, Réglages), pause (Reprendre, Réglages, Terminer la journée) et
    /// réglages (volume, vibrations, qualité graphique de la tâche 1.7 : depuis l'interface B, plus de bouton en conduite). Ne fait qu'afficher l'écran de
    /// <see cref="GameMenu"/> (Core) et rapporter les appuis ; StreetView applique les choix.
    /// </summary>
    public sealed class GameMenuView
    {
        private readonly RectTransform _root;
        private readonly Image _backdrop, _plate, _rule;
        private readonly Text _title, _subtitle, _info;
        private readonly Image _primary, _secondary, _tertiary, _minus, _plus, _toggle, _quality;
        private readonly Text _primaryText, _secondaryText, _tertiaryText, _toggleText, _qualityText;

        /// <summary>Libellé du réglage de qualité (« Qualité : Moyen »), posé par la scène.</summary>
        public string QualityLabel { get; set; } = "Qualité";

        // Interface B : action principale en jaune (texte sombre), les autres en verre fumé, terminer en rouge sourd.
        private static readonly Color Green = UiTheme.Yellow;
        private static readonly Color Grey = UiTheme.GlassStrong;
        private static readonly Color Red = new Color(0.55f, 0.16f, 0.13f, 0.95f);

        public GameMenuView(Transform parent, Font font)
        {
            var canvasGo = new GameObject("Menu", typeof(Canvas));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // au-dessus du HUD et des messages
            _root = (RectTransform)canvasGo.transform;

            _backdrop = UiKit.NewImage(_root, "Fond", new Color(0.04f, 0.035f, 0.03f, 0.55f));
            UiKit.Fill(_backdrop.rectTransform);
            // Titre : plaque sombre derrière le logo, liseré jaune dessous ; la rue vivante reste visible autour.
            _plate = UiKit.NewImage(_root, "Plaque", new Color(0.078f, 0.067f, 0.059f, 0.78f), UiKit.Rounded);
            _rule = UiKit.NewImage(_root, "Liseré", UiTheme.Yellow);
            _title = UiKit.NewText(_root, UiTheme.Bold, TextAnchor.MiddleCenter, UiTheme.Yellow);
            UiTheme.SoftShadow(_title);
            _subtitle = UiKit.NewText(_root, font, TextAnchor.MiddleCenter, new Color(0.9f, 0.9f, 0.9f));
            _info = UiKit.NewText(_root, font, TextAnchor.MiddleCenter, new Color(0.7f, 0.7f, 0.7f));
            _primary = UiKit.NewButton(_root, UiTheme.Bold, "", Green, out _primaryText);
            _primaryText.color = UiTheme.Ink;
            _secondary = UiKit.NewButton(_root, font, "", Grey, out _secondaryText);
            _tertiary = UiKit.NewButton(_root, font, "", Red, out _tertiaryText);
            _minus = UiKit.NewButton(_root, font, "–", Grey, out _);
            _plus = UiKit.NewButton(_root, font, "+", Grey, out _);
            _toggle = UiKit.NewButton(_root, font, "", Grey, out _toggleText);
            _quality = UiKit.NewButton(_root, font, "", Grey, out _qualityText);
        }

        /// <param name="pauseNote">Ligne sous le titre de la pause (état des papiers, jalon 4) ; vide : rien.</param>
        /// <param name="pending">Choix en attente : « Terminer la journée » dit quoi régler d'abord et ne fait rien (Kevin, 23/11).</param>
        public MenuChoice Update(MenuScreen screen, GameSettings settings, int passengersOnBoard, string pauseNote = "", PendingChoices pending = default)
        {
            var open = screen != MenuScreen.None;
            _root.gameObject.SetActive(open);
            if (!open) return MenuChoice.None;
            Layout(screen, settings, passengersOnBoard, pauseNote, pending);

            var back = UiKit.KeyDown(KeyAction.Pause);
            switch (screen)
            {
                case MenuScreen.Title:
                    if (UiKit.Tapped(_primary.rectTransform) || UiKit.KeyDown(KeyAction.Action)) return MenuChoice.StartDay;
                    if (UiKit.Tapped(_secondary.rectTransform)) return MenuChoice.OpenSettings;
                    break;
                case MenuScreen.Pause:
                    if (UiKit.Tapped(_primary.rectTransform) || back) return MenuChoice.Resume;
                    if (UiKit.Tapped(_secondary.rectTransform)) return MenuChoice.OpenSettings;
                    if (UiKit.Tapped(_tertiary.rectTransform)) return MenuChoice.EndDay;
                    break;
                case MenuScreen.Settings:
                    if (UiKit.Tapped(_primary.rectTransform) || back) return MenuChoice.CloseSettings;
                    if (UiKit.Tapped(_minus.rectTransform)) return MenuChoice.VolumeDown;
                    if (UiKit.Tapped(_plus.rectTransform)) return MenuChoice.VolumeUp;
                    if (UiKit.Tapped(_toggle.rectTransform)) return MenuChoice.ToggleVibration;
                    if (UiKit.Tapped(_quality.rectTransform)) return MenuChoice.CycleQuality;
                    break;
            }
            return MenuChoice.None;
        }

        private void Layout(MenuScreen screen, GameSettings settings, int passengersOnBoard, string pauseNote, PendingChoices pending)
        {
            float h = Screen.height;
            var bw = Mathf.Min(h * 0.9f, Screen.width * 0.8f);
            var bh = h * 0.12f;
            var font = Mathf.RoundToInt(h * 0.045f);
            _primaryText.fontSize = _secondaryText.fontSize = _tertiaryText.fontSize = font;

            var isTitle = screen == MenuScreen.Title;
            _backdrop.color = isTitle ? new Color(0.04f, 0.035f, 0.03f, 0.12f) : new Color(0.04f, 0.035f, 0.03f, 0.82f);
            _plate.gameObject.SetActive(isTitle);
            _rule.gameObject.SetActive(isTitle);
            if (isTitle)
            {
                var pw = Mathf.Min(h * 1.25f, Screen.width * 0.9f);
                UiKit.PlaceTopCenter(_plate.rectTransform, h * 0.03f, pw, h * 0.36f);
                UiKit.PlaceTopCenter(_rule.rectTransform, h * 0.245f, pw * 0.5f, h * 0.008f);
            }
            _title.fontSize = Mathf.RoundToInt(h * (isTitle ? 0.15f : 0.09f));
            UiKit.PlaceTopCenter(_title.rectTransform, h * (isTitle ? 0.06f : 0.08f), Screen.width, h * 0.18f);
            _subtitle.fontSize = Mathf.RoundToInt(h * 0.04f);
            UiKit.PlaceTopCenter(_subtitle.rectTransform, h * (isTitle ? 0.275f : 0.26f), Screen.width, h * 0.06f);
            _info.fontSize = Mathf.RoundToInt(h * 0.032f);

            _subtitle.gameObject.SetActive(screen != MenuScreen.Pause || !string.IsNullOrEmpty(pauseNote));
            _secondary.gameObject.SetActive(screen != MenuScreen.Settings);
            _tertiary.gameObject.SetActive(screen == MenuScreen.Pause);
            _minus.gameObject.SetActive(screen == MenuScreen.Settings);
            _plus.gameObject.SetActive(screen == MenuScreen.Settings);
            // Aide du clavier dans la pause, hors téléphone (éditeur, démo web) : table KeyMap, une touche par action.
            _info.gameObject.SetActive(screen == MenuScreen.Settings);
            _toggle.gameObject.SetActive(screen == MenuScreen.Settings);
            _toggleText.fontSize = font;
            _quality.gameObject.SetActive(screen == MenuScreen.Settings);
            _qualityText.fontSize = font;

            switch (screen)
            {
                case MenuScreen.Title:
                    _title.text = "Taxi Kmer";
                    _subtitle.text = "Une journée de taxi, de Messassi à Étoudi";
                    _primaryText.text = "Jouer";
                    _secondaryText.text = "Réglages";
                    UiKit.PlaceTopCenter(_primary.rectTransform, h * 0.45f, bw, bh);
                    UiKit.PlaceTopCenter(_secondary.rectTransform, h * 0.6f, bw, bh);
                    break;
                case MenuScreen.Pause:
                    _title.text = "Pause";
                    _subtitle.text = pauseNote ?? "";
                    _subtitle.fontSize = Mathf.RoundToInt(h * 0.032f);
                    _primaryText.text = "Reprendre";
                    _secondaryText.text = "Réglages";
                    _tertiaryText.text = GameMenu.EndDayLabel(passengersOnBoard, pending);
                    _tertiaryText.fontSize = Mathf.RoundToInt(h * (pending.Any ? 0.03f : passengersOnBoard > 0 ? 0.036f : 0.045f));
                    _tertiary.color = pending.Any ? Grey : Red; // bouton grisé : il faut d'abord répondre au choix en attente
                    UiKit.PlaceTopCenter(_primary.rectTransform, h * 0.34f, bw, bh);
                    UiKit.PlaceTopCenter(_secondary.rectTransform, h * 0.5f, bw, bh);
                    UiKit.PlaceTopCenter(_tertiary.rectTransform, h * 0.7f, bw, bh);
                    break;
                case MenuScreen.Settings:
                    _title.text = "Réglages";
                    _subtitle.text = settings.VolumeLabel;
                    UiKit.PlaceTopCenter(_subtitle.rectTransform, h * 0.36f, Screen.width, h * 0.08f);
                    _subtitle.fontSize = font;
                    var side = bw / 2f + bh;
                    UiKit.PlaceTopCenter(_minus.rectTransform, h * 0.34f, bh, bh);
                    _minus.rectTransform.anchoredPosition += new Vector2(-side, 0f);
                    UiKit.PlaceTopCenter(_plus.rectTransform, h * 0.34f, bh, bh);
                    _plus.rectTransform.anchoredPosition += new Vector2(side, 0f);
                    foreach (var t in new[] { _minus, _plus }) t.GetComponentInChildren<Text>().fontSize = Mathf.RoundToInt(h * 0.07f);
                    _toggleText.text = settings.VibrationLabel;
                    UiKit.PlaceTopCenter(_toggle.rectTransform, h * 0.47f, bw, bh);
                    _qualityText.text = QualityLabel;
                    UiKit.PlaceTopCenter(_quality.rectTransform, h * 0.61f, bw, bh);
                    _info.text = "Touchez pour changer (Bas, Moyen, Haut) ; touche G au clavier";
                    _info.fontSize = Mathf.RoundToInt(h * 0.03f);
                    UiKit.PlaceTopCenter(_info.rectTransform, h * 0.73f, Screen.width, h * 0.05f);
                    _primaryText.text = "Retour";
                    UiKit.PlaceTopCenter(_primary.rectTransform, h * 0.8f, bw, bh);
                    break;
            }
        }
    }
}
