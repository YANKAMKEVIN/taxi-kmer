using System;

namespace TaxiKmer.Core.World
{
    /// <summary>Réglages d'étalonnage (post-traitement) à un instant de la journée.</summary>
    public struct GradeState
    {
        /// <summary>Balance des blancs : -100 (froid) à +100 (chaud).</summary>
        public float Temperature;
        public float Contrast;
        public float Saturation;
        /// <summary>Filtre de couleur multiplicatif (1,1,1 = neutre).</summary>
        public Rgb Filter;
        public float Vignette;
    }

    /// <summary>
    /// Étalonnage par heure (logique pure, testée) : plein jour neutre et franc, soleil bas (aube, fin d'après-midi) chaud et
    /// contrasté, crépuscule doré puis nuit froide et désaturée. Piloté par la hauteur du soleil de <see cref="DayLightState"/>.
    /// </summary>
    public static class ColorGrade
    {
        public static GradeState At(DayLightState light)
        {
            // low : 0 en plein jour (soleil > 35°), 1 quand le soleil touche l'horizon.
            var low = 1f - Smooth(Clamp01((light.Elevation - 2f) / 33f));
            // night : 0 le jour, 1 quand le soleil est bien sous l'horizon.
            var night = Smooth(Clamp01((2f - light.Elevation) / 10f));
            var g = new GradeState
            {
                Temperature = 4f + 22f * low * (1f - night) - 18f * night,
                Contrast = 12f + 10f * low * (1f - night) - 4f * night,
                Saturation = 14f + 6f * low * (1f - night) - 28f * night,
                Vignette = 0.18f + 0.1f * low + 0.08f * night,
            };
            // Filtre : orange doux au soleil bas, bleu nuit sous l'horizon.
            var warm = low * (1f - night);
            g.Filter = new Rgb(
                1f - 0.1f * night,
                (1f - 0.06f * warm) * (1f - 0.05f * night),
                (1f - 0.16f * warm) * (1f + 0.04f * night));
            return g;
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        private static float Smooth(float t) => t * t * (3f - 2f * t);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
