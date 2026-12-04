using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.World
{
    /// <summary>Réglages des bas-côtés (roadside.json) : distances en mètres, valeurs par défaut de Claude (27/11).</summary>
    [Serializable]
    public class RoadsideConfig
    {
        /// <summary>
        /// Écarts au bord du goudron (<see cref="RoadEdges"/>), sur le trottoir : poteaux, arbres (de … à … m), étals,
        /// objets de bord de route.
        /// </summary>
        public float poleOffset = 0.55f;
        public float treeOffsetMin = 1.1f;
        public float treeOffsetMax = 2.2f;
        public float mangoOffsetMin = 6.5f;
        public float mangoOffsetMax = 10f;
        public float stallOffset = 1.4f;
        public float clutterOffset = 0.6f;
        /// <summary>Poteaux électriques en bois, d'un seul côté, reliés par trois fils qui pendent.</summary>
        public float poleSpacing = 38f;
        public float poleHeight = 8.5f;
        public float wireSag = 0.9f;
        /// <summary>Arbres (manguiers, palmiers) : un tous les … m de chaque côté, en moyenne, part de palmiers.</summary>
        public float treeSpacing = 26f;
        public float palmShare = 0.3f;
        /// <summary>Étals sous parasol autour des lieux à clients (marchés, carrefours), et dans ce rayon.</summary>
        public int stallsPerStop = 6;
        public float stallRadius = 45f;
        /// <summary>Objets autour de chaque étal (chaises, casiers, bidons), et un objet de bord de route tous les … m.</summary>
        public int clutterPerStall = 3;
        public float clutterSpacing = 45f;
        /// <summary>Pas de décor à moins de … m d'une autre rue (carrefours dégagés).</summary>
        public float junctionClearance = 9f;
    }

    public enum PropKind
    {
        Pole, Mango, Palm, Stall,
        // Objets scannés (Poly Haven, CC0), posés tels quels par l'affichage : chaise en plastique, casier, bidon,
        // pneu usé, fût métallique, sac de ciment, caisse en bois.
        Chair, Crate, Jerrycan, Tyre, Barrel, CementBag, WoodenCrate,
    }

    public struct Prop
    {
        public PropKind Kind;
        public float X, Z;
        /// <summary>Direction de la route à cet endroit (unitaire).</summary>
        public float DirX, DirZ;
        public float Scale;
        public int Variant;
        /// <summary>Pour un poteau : position du poteau suivant (fils), NaN pour le dernier.</summary>
        public float NextX, NextZ;
    }

    /// <summary>
    /// Bas-côtés de l'itinéraire (planche d'ambiance v1) : poteaux électriques en bois et leurs fils, manguiers et palmiers,
    /// étals sous parasol aux lieux à clients. Placement reproductible (graine), loin des carrefours ; logique pure.
    /// </summary>
    public static class RoadsideProps
    {
        private static readonly PropKind[] StallClutter = { PropKind.Chair, PropKind.Crate, PropKind.Jerrycan, PropKind.WoodenCrate };
        private static readonly PropKind[] RoadClutter = { PropKind.Tyre, PropKind.Barrel, PropKind.CementBag, PropKind.WoodenCrate, PropKind.Jerrycan };

        /// <summary>L'objet est un modèle scanné posé par l'affichage (et non un maillage construit par <see cref="PropBuilder"/>).</summary>
        public static bool IsModel(PropKind k) => k >= PropKind.Chair;
        public static List<Prop> Plan(RoadsideConfig c, float[] route, IReadOnlyList<float> stopsAlong,
            RoadEdges edges, Func<float, float, bool> nearOtherRoad, int seed)
        {
            var props = new List<Prop>();
            if (route == null || route.Length < 4) return props;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var rnd = new Random(seed);
            // Jamais sur la chaussée : dans un virage serré, le point décalé d'un côté peut retomber sur la route plus loin
            // (vu le 04/12 : un manguier au milieu de la route au départ). Distance à toute la route, pas au seul point.
            var outsideRoad = nearOtherRoad;
            nearOtherRoad = (x, z) => edges.OnRoad(route, cum, x, z, 0.2f) || outsideRoad(x, z);

            void Side(float along, float side, float extra, out float x, out float z, out float dx, out float dz)
            {
                WorldGeometry.SampleAlong(route, cum, along, out var cx, out var cz, out dx, out dz);
                var offset = edges.At(along, side) + extra;
                // À droite dans le sens de l'itinéraire : (dz, -dx).
                x = cx + dz * offset * side;
                z = cz - dx * offset * side;
            }

            // Poteaux : côté gauche, espacement régulier ; on saute ceux qui tombent dans un carrefour (le fil passe au-dessus).
            var poles = new List<Prop>();
            for (var d = c.poleSpacing * 0.5f; d < length; d += c.poleSpacing)
            {
                Side(d, -1f, c.poleOffset, out var x, out var z, out var dx, out var dz);
                if (nearOtherRoad(x, z)) continue;
                poles.Add(new Prop { Kind = PropKind.Pole, X = x, Z = z, DirX = dx, DirZ = dz, Scale = 0.95f + (float)rnd.NextDouble() * 0.1f, Variant = rnd.Next(3) });
            }
            for (var i = 0; i < poles.Count; i++)
            {
                var p = poles[i];
                var next = i + 1 < poles.Count ? poles[i + 1] : default;
                var close = i + 1 < poles.Count && Math.Abs(next.X - p.X) + Math.Abs(next.Z - p.Z) < c.poleSpacing * 2.6f;
                p.NextX = close ? next.X : float.NaN;
                p.NextZ = close ? next.Z : float.NaN;
                props.Add(p);
            }

            // Arbres des deux côtés, espacement irrégulier.
            foreach (var side in new[] { -1f, 1f })
                for (var d = (float)rnd.NextDouble() * c.treeSpacing; d < length; d += c.treeSpacing * (0.5f + (float)rnd.NextDouble()))
                {
                    var roll = (float)rnd.NextDouble();
                    var palm = rnd.NextDouble() < c.palmShare;
                    // Palmiers (fins) sur le trottoir ; manguiers (houppier bas et large) derrière le front de rue.
                    var extra = palm ? c.treeOffsetMin + roll * (c.treeOffsetMax - c.treeOffsetMin)
                        : c.mangoOffsetMin + roll * (c.mangoOffsetMax - c.mangoOffsetMin);
                    Side(d, side, extra, out var x, out var z, out var dx, out var dz);
                    if (nearOtherRoad(x, z)) continue;
                    props.Add(new Prop
                    {
                        Kind = palm ? PropKind.Palm : PropKind.Mango, X = x, Z = z, DirX = dx, DirZ = dz,
                        Scale = 0.8f + (float)rnd.NextDouble() * 0.5f, Variant = rnd.Next(4),
                    });
                }

            // Étals sous parasol autour des lieux à clients, des deux côtés, au bord de la chaussée.
            if (stopsAlong != null)
                foreach (var stop in stopsAlong)
                    for (var k = 0; k < c.stallsPerStop; k++)
                    {
                        var d = stop + ((float)rnd.NextDouble() * 2f - 1f) * c.stallRadius;
                        if (d < 0f || d > length) continue;
                        var side = k % 2 == 0 ? 1f : -1f;
                        Side(d, side, c.stallOffset + ((float)rnd.NextDouble() - 0.5f) * 0.4f, out var x, out var z, out var dx, out var dz);
                        if (nearOtherRoad(x, z)) continue;
                        props.Add(new Prop { Kind = PropKind.Stall, X = x, Z = z, DirX = dx, DirZ = dz, Scale = 1f, Variant = rnd.Next(3) });
                        // Autour de l'étal : chaises en plastique, casiers, bidons (comme sur les photos de Kevin).
                        for (var n = 0; n < c.clutterPerStall; n++)
                        {
                            var kind = n == 0 ? PropKind.Chair : StallClutter[rnd.Next(StallClutter.Length)];
                            float ox = ((float)rnd.NextDouble() * 2f - 1f) * 1.6f, oz = ((float)rnd.NextDouble() * 2f - 1f) * 1.6f;
                            if (Math.Abs(ox) < 0.9f && Math.Abs(oz) < 0.6f) ox = ox < 0 ? -1.1f : 1.1f; // pas sous la table
                            float qx = x + dz * ox + dx * oz, qz = z - dx * ox + dz * oz;
                            if (nearOtherRoad(qx, qz)) continue; // jamais sur la chaussée
                            props.Add(new Prop { Kind = kind, X = qx, Z = qz, DirX = (float)Math.Cos(rnd.NextDouble() * 6.28), DirZ = (float)Math.Sin(rnd.NextDouble() * 6.28), Scale = 1f, Variant = rnd.Next(4) });
                        }
                    }

            // Le long de la route : pneus usés, fûts, sacs de ciment, caisses, au bord du bas-côté.
            foreach (var side in new[] { -1f, 1f })
                for (var d = (float)rnd.NextDouble() * c.clutterSpacing; d < length; d += c.clutterSpacing * (0.5f + (float)rnd.NextDouble()))
                {
                    Side(d, side, c.clutterOffset + (float)rnd.NextDouble() * 1.4f, out var x, out var z, out var dx, out var dz);
                    if (nearOtherRoad(x, z)) continue;
                    var kind = RoadClutter[rnd.Next(RoadClutter.Length)];
                    var count = kind == PropKind.Tyre || kind == PropKind.CementBag ? 1 + rnd.Next(3) : 1;
                    for (var n = 0; n < count; n++)
                        props.Add(new Prop { Kind = kind, X = x + dx * n * 0.9f, Z = z + dz * n * 0.9f, DirX = (float)Math.Cos(rnd.NextDouble() * 6.28), DirZ = (float)Math.Sin(rnd.NextDouble() * 6.28), Scale = 1f, Variant = rnd.Next(4) });
                }
            return props;
        }
    }
}
