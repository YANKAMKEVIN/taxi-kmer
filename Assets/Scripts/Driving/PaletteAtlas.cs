using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Palette partagée des maillages fusionnés (silhouettes, véhicules lointains, décors de véhicule) : chaque couleur unie devient
    /// une case d'une petite texture, et toutes les pièces fusionnées se dessinent avec un seul matériau. Même rendu qu'un matériau
    /// uni de la même couleur (texture en filtrage par point, couleur de base blanche).
    /// </summary>
    public static class PaletteAtlas
    {
        public const int Size = 128;
        private static Texture2D _texture;
        private static readonly List<Color32> Colors = new List<Color32>();
        private static Material _material;

        private static Texture2D Texture
        {
            get
            {
                if (_texture != null) return _texture;
                _texture = new Texture2D(Size, 1, TextureFormat.RGBA32, false, false) { name = "Palette des maillages fusionnés", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                // La texture a pu être détruite avec la scène : on repose les couleurs déjà attribuées (les maillages en cache gardent leurs cases).
                var px = new Color32[Size];
                for (var i = 0; i < Colors.Count; i++) px[i] = Colors[i];
                _texture.SetPixels32(px);
                _texture.Apply(false);
                return _texture;
            }
        }

        /// <summary>Nombre de couleurs attribuées (tests).</summary>
        public static int Count => Colors.Count;

        /// <summary>Case de la couleur (créée à la demande). Palette pleine : la case la plus proche.</summary>
        public static int Cell(Color color)
        {
            Color32 c = color;
            for (var i = 0; i < Colors.Count; i++) if (Colors[i].Equals(c)) return i;
            if (Colors.Count >= Size)
            {
                int best = 0, bestD = int.MaxValue;
                for (var i = 0; i < Colors.Count; i++)
                {
                    int dr = Colors[i].r - c.r, dg = Colors[i].g - c.g, db = Colors[i].b - c.b, d = dr * dr + dg * dg + db * db;
                    if (d < bestD) { bestD = d; best = i; }
                }
                return best;
            }
            Colors.Add(c);
            var t = Texture;
            t.SetPixel(Colors.Count - 1, 0, c);
            t.Apply(false);
            return Colors.Count - 1;
        }

        /// <summary>Coordonnée de texture du centre de la case de cette couleur.</summary>
        public static Vector2 Uv(Color color) => new Vector2((Cell(color) + 0.5f) / Size, 0.5f);

        /// <summary>Vrai si ce matériau est celui de la palette (ses maillages portent déjà des coordonnées de case).</summary>
        public static bool IsPalette(Material material) => _material != null && material == _material;

        /// <summary>Matériau unique de la palette, copie du matériau blanc de base fourni par <paramref name="material"/>.</summary>
        public static Material Material(Func<Color, Material> material)
        {
            if (_material != null) { if (_material.GetTexture("_BaseMap") != Texture) _material.SetTexture("_BaseMap", Texture); return _material; }
            var source = material(Color.white);
            if (source == null) return null;
            _material = new Material(source) { name = "Maillages fusionnés (palette)" };
            _material.SetColor("_BaseColor", Color.white);
            _material.SetTexture("_BaseMap", Texture);
            return TaxiKmer.World.RenderOrder.Apply(_material);
        }
    }
}
