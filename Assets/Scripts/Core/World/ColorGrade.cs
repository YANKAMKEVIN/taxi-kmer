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
        /// <summary>Exposition ajoutée (EV) : relevée en plein jour pour une lumière franche.</summary>
        public float Exposure;
        /// <summary>Teinte des ombres (bleu-violet) et des hautes lumières (jaune chaud), 1 = neutre.</summary>
        public Rgb Shadows, Highlights;
    }

    /// <summary>
    /// Étalonnage par heure (logique pure, testée) : plein jour neutre et franc, soleil bas (aube, fin d'après-midi) chaud et
    /// contrasté, crépuscule doré puis nuit froide et désaturée. Piloté par la hauteur du soleil de <see cref="DayLightState"/>.
    /// </summary>
    public static class ColorGrade
    {
        /// <summary>Poids de l'étalonnage de plein jour (0 = réglages d'avant le lot 11, 1 = jour relevé, plus chaud). Mis à 0 : les captures avec/sans montraient « avec » plus sombre et plus terne que « sans » ; le soir doré et la nuit restent étalonnés.</summary>
        public static float DayGrade = 0f;

        public static GradeState At(DayLightState light)
        {
            // low : 0 en plein jour (soleil > 35°), 1 quand le soleil touche l'horizon.
            var low = 1f - Smooth(Clamp01((light.Elevation - 2f) / 33f));
            // night : 0 le jour, 1 quand le soleil est bien sous l'horizon.
            var night = Smooth(Clamp01((2f - light.Elevation) / 10f));
            var g = new GradeState
            {
                Temperature = (4f + 6f * DayGrade) + 16f * low * (1f - night) - 24f * night,
                Contrast = (12f + 4f * DayGrade) + 6f * low * (1f - night) - 8f * night,
                Saturation = (14f + 8f * DayGrade) + 4f * low * (1f - night) - 34f * night,
                Vignette = (0.18f - 0.11f * DayGrade) + 0.08f * low + 0.08f * night,
                // Plein jour : image nettement plus claire ; la nuit, pas de relèvement.
                Exposure = 0.45f * DayGrade * (1f - night) - 0.05f * low * (1f - night),
            };
            // Ombres bleu-violet, lumières jaune chaud : d'autant plus marquées que le jour est franc.
            var day = (1f - night) * DayGrade;
            g.Shadows = new Rgb(1f - 0.05f * day, 1f - 0.07f * day, 1f + 0.14f * day);
            g.Highlights = new Rgb(1f + 0.08f * day, 1f + 0.04f * day, 1f - 0.12f * day);
            // Filtre : doré au soleil bas (sans assombrir : le rouge reste plein), bleu nuit sous l'horizon.
            var warm = low * (1f - night);
            g.Filter = new Rgb(
                1f - 0.1f * night,
                (1f - 0.03f * warm) * (1f - 0.05f * night),
                (1f - 0.1f * warm) * (1f + 0.04f * night));
            return g;
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        private static float Smooth(float t) => t * t * (3f - 2f * t);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
}
