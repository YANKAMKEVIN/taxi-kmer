using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Bord du goudron de chaque côté de l'itinéraire, mesuré sur les vraies chaussées (une ou deux voies séparées par un
    /// terre-plein, largeurs d'OpenStreetMap) : trottoirs, décors et front de rue s'alignent dessus au lieu d'un écart fixe
    /// au centre (Kevin, 04/12 : les bâtiments étaient trop loin de la route, derrière de grandes bandes de terre).
    /// Logique pure.
    /// </summary>
    public sealed class RoadEdges
    {
        /// <summary>Pas des mesures le long de l'itinéraire (m).</summary>
        public readonly float Step;
        private readonly float[] _left, _right;

        private RoadEdges(float step, float[] left, float[] right)
        {
            Step = step;
            _left = left;
            _right = right;
        }

        /// <summary>Même largeur partout (tests, monde sans chaussées détaillées).</summary>
        public static RoadEdges Constant(float edge) => new RoadEdges(1e6f, new[] { edge, edge }, new[] { edge, edge });

        /// <param name="onAsphalt">Le point (x, z) est-il sur le goudron d'un grand axe ?</param>
        /// <param name="maxGap">Terre-plein central franchi s'il est plus étroit que … m (au-delà : ce n'est plus la même route).</param>
        /// <param name="fallback">Demi-largeur retenue là où rien n'est trouvé.</param>
        public static RoadEdges Measure(float[] route, Func<float, float, bool> onAsphalt, float step = 2f, float maxSearch = 24f,
            float maxGap = 6f, float probe = 0.5f, float fallback = 3.25f)
        {
            if (route == null || route.Length < 4) return Constant(fallback);
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var count = (int)(length / step) + 2;
            var left = new float[count];
            var right = new float[count];
            for (var i = 0; i < count; i++)
            {
                WorldGeometry.SampleAlong(route, cum, Math.Min(length, i * step), out var cx, out var cz, out var dx, out var dz);
                right[i] = Scan(cx, cz, dz, -dx, onAsphalt, maxSearch, maxGap, probe, fallback);
                left[i] = Scan(cx, cz, -dz, dx, onAsphalt, maxSearch, maxGap, probe, fallback);
            }
            // Médiane glissante : les bouches de rues latérales (goudron qui part au loin) ne font pas de pics.
            return new RoadEdges(step, Median(left, 3), Median(right, 3));
        }

        private static float Scan(float cx, float cz, float rx, float rz, Func<float, float, bool> onAsphalt, float maxSearch,
            float maxGap, float probe, float fallback)
        {
            var last = -1f;
            for (var d = 0f; d <= maxSearch; d += probe)
            {
                if (onAsphalt(cx + rx * d, cz + rz * d)) last = d;
                else if (last >= 0f ? d - last > maxGap : d > maxGap) break;
            }
            return last < 0f ? fallback : last + probe / 2f;
        }

        private static float[] Median(float[] v, int radius)
        {
            var r = new float[v.Length];
            var window = new List<float>();
            for (var i = 0; i < v.Length; i++)
            {
                window.Clear();
                for (var k = Math.Max(0, i - radius); k <= Math.Min(v.Length - 1, i + radius); k++) window.Add(v[k]);
                window.Sort();
                r[i] = window[window.Count / 2];
            }
            return r;
        }

        /// <summary>Distance du centre de l'itinéraire au bord du goudron, à <paramref name="along"/> m, côté droit (side &gt; 0) ou gauche.</summary>
        public float At(float along, float side)
        {
            var v = side > 0 ? _right : _left;
            var f = Math.Max(0f, along / Step);
            var i = Math.Min(v.Length - 1, (int)f);
            var j = Math.Min(v.Length - 1, i + 1);
            var t = Math.Min(1f, f - i);
            return v[i] + (v[j] - v[i]) * t;
        }

        /// <summary>
        /// Le point (x, z) est-il sur la chaussée (moins de <paramref name="margin"/> m au-delà du bord du goudron de son côté) ?
        /// </summary>
        public bool OnRoad(float[] route, float[] cum, float x, float z, float margin = 0.2f)
        {
            WorldGeometry.Project(route, cum, x, z, out var along, out var d);
            WorldGeometry.SampleAlong(route, cum, along, out var px, out var pz, out var dx, out var dz);
            var side = dz * (x - px) - dx * (z - pz) >= 0f ? 1f : -1f; // droite : (dz, -dx)
            return d < At(along, side) + margin;
        }
    }
}
