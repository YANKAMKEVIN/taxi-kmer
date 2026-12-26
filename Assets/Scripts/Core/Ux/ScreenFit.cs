namespace TaxiKmer.Core.Ux
{
    /// <summary>Calage d'éléments d'interface dans l'écran (testé hors Unity).</summary>
    public static class ScreenFit
    {
        /// <summary>
        /// Abscisse du centre d'un élément de largeur <paramref name="width"/> ramenée dans [margin, screenWidth - margin].
        /// Si l'élément est plus large que l'espace, il est centré.
        /// </summary>
        public static float ClampCenter(float x, float width, float screenWidth, float margin)
        {
            var half = width / 2f;
            var min = margin + half;
            var max = screenWidth - margin - half;
            if (min > max) return screenWidth / 2f;
            return x < min ? min : x > max ? max : x;
        }
    }
}
