using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Matériau de fumée : bouffée blanche à bord doux (texture radiale générée au lancement, 64 × 64), teintée par la
    /// couleur des particules. Dérivé du matériau « Dust » (même shader de particules URP), donc inclus dans les builds.
    /// </summary>
    public static class SoftParticles
    {
        private static Material _material;

        public static Material Get()
        {
            if (_material != null) return _material;
            var dust = Resources.Load<Material>("Art/Materials/Dust");
            if (dust == null) return null;
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Bouffée douce", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var dx = (x + 0.5f) / n * 2f - 1f;
                    var dy = (y + 0.5f) / n * 2f - 1f;
                    var d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    var a = d * d * (3f - 2f * d); // fondu doux jusqu'au bord
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            _material = new Material(dust) { name = "Fumée douce" };
            _material.SetTexture("_BaseMap", texture);
            _material.SetColor("_BaseColor", Color.white);
            return _material;
        }
    }
}
