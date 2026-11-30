using UnityEngine;
using UnityEngine.UI;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Style de l'interface, direction B « épurée » (maquette docs/design/ui/maquette-b-epure, 30/11) : panneaux sombres
    /// translucides aux coins arrondis, texte blanc en Inter, jaune taxi pour l'argent et l'action, vert pour ce qui est
    /// bon, boutons de conduite ronds et discrets. Toutes les vues prennent leurs couleurs et polices ici.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>Fond des panneaux (verre fumé).</summary>
        public static readonly Color Glass = new Color(0.078f, 0.067f, 0.059f, 0.62f);
        /// <summary>Fond plus opaque (fenêtres de choix : police, accrochage, bilan, menus).</summary>
        public static readonly Color GlassStrong = new Color(0.078f, 0.067f, 0.059f, 0.9f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.14f);
        public static readonly Color Yellow = new Color(1f, 0.788f, 0.235f, 1f);
        public static readonly Color Ink = new Color(0.078f, 0.067f, 0.059f, 1f);
        public static readonly Color Green = new Color(0.486f, 0.851f, 0.573f, 1f);
        public static readonly Color Red = new Color(0.93f, 0.36f, 0.3f, 1f);
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.72f);
        /// <summary>Boutons de conduite au repos, et leur contour.</summary>
        public static readonly Color ButtonIdle = new Color(0.078f, 0.067f, 0.059f, 0.36f);
        public static readonly Color ButtonEdge = new Color(1f, 1f, 1f, 0.32f);
        public static readonly Color ButtonPressed = new Color(1f, 0.788f, 0.235f, 0.6f);
        public static readonly Color GasIdle = new Color(1f, 0.788f, 0.235f, 0.3f);

        private static Font s_regular, s_bold;

        /// <summary>Inter semi-gras (texte courant).</summary>
        public static Font Font => s_regular != null ? s_regular : s_regular = Load("Art/Fonts/Inter-SemiBold");
        /// <summary>Inter extra-gras (chiffres et titres).</summary>
        public static Font Bold => s_bold != null ? s_bold : s_bold = Load("Art/Fonts/Inter-ExtraBold");

        private static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Panneau de verre fumé arrondi, avec un fin liseré clair.</summary>
        public static Image Panel(Transform parent, string name, bool strong = false)
        {
            var img = UiKit.NewImage(parent, name, strong ? GlassStrong : Glass, UiKit.Rounded);
            img.raycastTarget = false;
            var edge = UiKit.NewImage(img.rectTransform, "Liseré", Line, UiKit.Frame);
            edge.raycastTarget = false;
            UiKit.Fill(edge.rectTransform);
            return img;
        }

        /// <summary>Texte du thème (blanc, sans contour : le panneau suffit à le rendre lisible).</summary>
        public static Text Label(Transform parent, TextAnchor anchor, Color color, bool bold = false)
        {
            var t = UiKit.NewText(parent, bold ? Bold : Font, anchor, color);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Ombre douce sous un texte posé directement sur la scène (vitesse).</summary>
        public static void SoftShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.55f);
            s.effectDistance = new Vector2(0f, -2f);
        }
    }
}
