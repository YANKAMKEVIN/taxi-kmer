using System;

namespace TaxiKmer.Core.Driving
{
    public enum DriveControl
    {
        None,
        SteerLeft,
        SteerRight,
        Accelerate,
        Brake,
        Horn,
        /// <summary>Bouton contextuel « Faire monter / Faire descendre », visible seulement quand une action est possible.</summary>
        Action,
        /// <summary>Bouton pause, à gauche du klaxon.</summary>
        Pause,
        /// <summary>Bouton « Qualité : Moyen » (tâche 1.7) : chaque appui passe au niveau suivant (Bas → Moyen → Haut → Bas).</summary>
        Quality,
        /// <summary>Bascule de la caméra : vue intérieure (au volant) ou derrière le taxi.</summary>
        View,
    }

    public enum ScreenCorner
    {
        BottomLeft,
        BottomRight,
        TopLeft,
        TopRight,
        /// <summary>Centré horizontalement, en haut (side est ignoré).</summary>
        TopCenter,
        /// <summary>Centré horizontalement, en bas (side est ignoré).</summary>
        BottomCenter,
    }

    /// <summary>
    /// Zone tactile ancrée à un coin de l'écran. Marges et tailles en fractions de la <b>hauteur</b> d'écran,
    /// pour que les boutons gardent leur forme quel que soit le format du téléphone (16:9, 19,5:9…).
    /// </summary>
    [Serializable]
    public class ControlZone
    {
        public DriveControl control;
        public ScreenCorner corner;
        /// <summary>Distance au bord vertical le plus proche (gauche ou droit).</summary>
        public float side;
        /// <summary>Distance au bord horizontal le plus proche (haut ou bas).</summary>
        public float edge;
        public float width;
        public float height;
        public string label = "";

        /// <summary>Rectangle en pixels, origine en bas à gauche (convention des écrans Unity).</summary>
        public PixelRect Resolve(float screenWidth, float screenHeight)
        {
            var u = screenHeight;
            var w = width * u;
            var h = height * u;
            var left = corner == ScreenCorner.BottomLeft || corner == ScreenCorner.TopLeft;
            var center = corner == ScreenCorner.TopCenter || corner == ScreenCorner.BottomCenter;
            var bottom = corner == ScreenCorner.BottomLeft || corner == ScreenCorner.BottomRight || corner == ScreenCorner.BottomCenter;
            var x = center ? (screenWidth - w) / 2f : left ? side * u : screenWidth - side * u - w;
            var y = bottom ? edge * u : screenHeight - edge * u - h;
            return new PixelRect(x, y, w, h);
        }
    }

    public struct PixelRect
    {
        public float X, Y, Width, Height;

        public PixelRect(float x, float y, float width, float height)
        {
            X = x; Y = y; Width = width; Height = height;
        }

        public bool Contains(float px, float py) => px >= X && px <= X + Width && py >= Y && py <= Y + Height;
    }

    /// <summary>
    /// Disposition des commandes tactiles (décision de Kevin, jalon 1 ; interface B « épurée » du 30/11) : en bas à gauche
    /// les flèches ← →, en bas à droite l'accélérateur et le frein / marche arrière, le klaxon au-dessus de l'accélérateur
    /// et le bouton contextuel (faire monter, faire descendre) au-dessus des pédales ; pause en haut à droite.
    /// </summary>
    [Serializable]
    public class ControlLayout
    {
        public ControlZone[] zones = Array.Empty<ControlZone>();

        /// <summary>
        /// Commande sous le point (pixels, origine en bas à gauche), ou None (glisser = tourner la caméra).
        /// Le bouton contextuel ne compte que s'il est affiché (<paramref name="actionVisible"/>).
        /// </summary>
        public DriveControl ControlAt(float px, float py, float screenWidth, float screenHeight, bool actionVisible = true)
        {
            foreach (var z in zones)
            {
                if (z.control == DriveControl.Action && !actionVisible) continue;
                if (z.Resolve(screenWidth, screenHeight).Contains(px, py)) return z.control;
            }
            return DriveControl.None;
        }

        public static ControlLayout Default()
        {
            return new ControlLayout
            {
                // Direction B « épurée » (maquette du 30/11) : ronds discrets aux coins, bouton contextuel en pastille
                // au-dessus des pédales ; la qualité graphique se règle dans les réglages (touche G au clavier).
                zones = new[]
                {
                    new ControlZone { control = DriveControl.SteerLeft, corner = ScreenCorner.BottomLeft, side = 0.05f, edge = 0.055f, width = 0.17f, height = 0.17f, label = "◄" },
                    new ControlZone { control = DriveControl.SteerRight, corner = ScreenCorner.BottomLeft, side = 0.245f, edge = 0.055f, width = 0.17f, height = 0.17f, label = "►" },
                    new ControlZone { control = DriveControl.Accelerate, corner = ScreenCorner.BottomRight, side = 0.055f, edge = 0.083f, width = 0.19f, height = 0.19f, label = "Accélérer" },
                    new ControlZone { control = DriveControl.Brake, corner = ScreenCorner.BottomRight, side = 0.27f, edge = 0.055f, width = 0.155f, height = 0.155f, label = "Frein / arrière" },
                    new ControlZone { control = DriveControl.Horn, corner = ScreenCorner.BottomRight, side = 0.09f, edge = 0.31f, width = 0.12f, height = 0.12f, label = "Klaxon" },
                    new ControlZone { control = DriveControl.Action, corner = ScreenCorner.BottomRight, side = 0.27f, edge = 0.27f, width = 0.36f, height = 0.09f, label = "" },
                    new ControlZone { control = DriveControl.Pause, corner = ScreenCorner.TopRight, side = 0.29f, edge = 0.035f, width = 0.085f, height = 0.085f, label = "II" },
                    new ControlZone { control = DriveControl.View, corner = ScreenCorner.TopRight, side = 0.29f, edge = 0.135f, width = 0.085f, height = 0.085f, label = "Vue" },
                },
            };
        }
    }
}
