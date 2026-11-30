using System;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Habitacle du taxi vu de la place du chauffeur (à gauche : on roule à droite au Cameroun) : planche de bord et
    /// casquette des compteurs, montants de pare-brise et de portières, ciel de toit, rebords de portières, rétroviseur
    /// intérieur, sièges avant. Le volant est à part (il tourne). Repère du taxi : x à droite, y en haut, z vers l'avant,
    /// origine au sol entre les roues (comme <see cref="CarBodyBuilder"/>). Logique pure.
    /// </summary>
    public static class CockpitBuilder
    {
        public const int Plastic = 0, Trim = 1, Seat = 2, Paint = 3;

        /// <summary>Œil du chauffeur (caméra de la vue intérieure).</summary>
        public static readonly Vec3 DriverEye = new Vec3(-0.36f, 1.17f, -0.28f);
        /// <summary>Centre du volant, et son inclinaison (degrés depuis la verticale, vers le chauffeur).</summary>
        public static readonly Vec3 WheelCenter = new Vec3(-0.36f, 0.88f, 0.28f); // assez bas pour voir les compteurs au-dessus
        public const float WheelTiltDeg = 28f;
        public const float WheelRadius = 0.19f;
        /// <summary>Face des compteurs (centre), devant le chauffeur, sous le haut de la planche.</summary>
        public static readonly Vec3 GaugesCenter = new Vec3(-0.36f, 1.035f, 0.52f); // posés sur la planche, au-dessus du volant

        public static MeshSet Build()
        {
            var set = new MeshSet();
            var plastic = set.Get(Plastic);
            var trim = set.Get(Trim);
            // Planche de bord sur toute la largeur, et casquette des compteurs devant le chauffeur.
            WorldGeometry.AddBox(plastic, 0f, 0.9f, 0.72f, 1.62f, 0.24f, 0.5f, 0f, 1f);
            // Casquette des compteurs, derrière eux (elle les cachait quand elle était devant).
            WorldGeometry.AddBox(plastic, -0.36f, 1.07f, 0.66f, 0.44f, 0.1f, 0.12f, 0f, 1f);
            // Capot vu du volant (la carrosserie extérieure est cachée en vue intérieure : vue de dedans, elle masquait tout).
            WorldGeometry.AddBox(set.Get(Paint), 0f, 0.9f, 1.62f, 1.7f, 0.14f, 1.2f, 0f, 1f);
            // Bas de planche jusqu'au plancher, plancher, contre-portes : on ne voit plus la route à travers la voiture.
            WorldGeometry.AddBox(plastic, 0f, 0.55f, 0.72f, 1.62f, 0.46f, 0.5f, 0f, 1f);
            WorldGeometry.AddBox(set.Get(Seat), 0f, 0.3f, -0.3f, 1.66f, 0.04f, 2.5f, 0f, 1f);
            foreach (var side in new[] { -1f, 1f })
                WorldGeometry.AddBox(trim, side * 0.85f, 0.62f, -0.3f, 0.05f, 0.66f, 2.5f, 0f, 1f);
            // Console centrale (autoradio) entre les sièges.
            WorldGeometry.AddBox(trim, 0f, 0.7f, 0.42f, 0.28f, 0.3f, 0.18f, 0f, 1f);
            foreach (var side in new[] { -1f, 1f })
            {
                // Montants de pare-brise, de portières (milieu) et rebords de portières.
                Beam(trim, new Vec3(side * 0.8f, 0.98f, 0.96f), new Vec3(side * 0.68f, 1.42f, 0.2f), 0.07f);
                Beam(trim, new Vec3(side * 0.82f, 0.98f, -0.3f), new Vec3(side * 0.7f, 1.42f, -0.3f), 0.09f);
                Beam(trim, new Vec3(side * 0.8f, 0.98f, -1.5f), new Vec3(side * 0.68f, 1.42f, -0.88f), 0.1f);
                Beam(plastic, new Vec3(side * 0.84f, 0.96f, 0.95f), new Vec3(side * 0.84f, 0.96f, -1.55f), 0.1f);
                // Sièges avant : assise et dossier.
                var x = side * 0.36f;
                WorldGeometry.AddBox(set.Get(Seat), x, 0.5f, -0.35f, 0.5f, 0.14f, 0.5f, 0f, 1f);
                WorldGeometry.AddBox(set.Get(Seat), x, 0.9f, -0.62f, 0.5f, 0.7f, 0.12f, 0f, 1f);
            }
            // Ciel de toit et rétroviseur intérieur avec sa tige.
            WorldGeometry.AddBox(trim, 0f, 1.45f, -0.35f, 1.42f, 0.04f, 1.3f, 0f, 1f);
            WorldGeometry.AddBox(plastic, 0f, 1.3f, 0.18f, 0.26f, 0.08f, 0.03f, 0f, 1f);
            Beam(plastic, new Vec3(0f, 1.34f, 0.18f), new Vec3(0f, 1.43f, 0.2f), 0.02f);
            return set;
        }

        /// <summary>Volant dans son propre repère (plan x, y ; face vers -z) : jante en douze segments, moyeu, trois branches.</summary>
        public static MeshData Wheel()
        {
            var m = new MeshData();
            const int segments = 14;
            for (var i = 0; i < segments; i++)
            {
                float a0 = i * 2f * (float)Math.PI / segments, a1 = (i + 1) * 2f * (float)Math.PI / segments;
                Beam(m, new Vec3((float)Math.Cos(a0) * WheelRadius, (float)Math.Sin(a0) * WheelRadius, 0f),
                    new Vec3((float)Math.Cos(a1) * WheelRadius, (float)Math.Sin(a1) * WheelRadius, 0f), 0.028f);
            }
            WorldGeometry.AddBox(m, 0f, -0.03f, 0f, 0.1f, 0.08f, 0.05f, 0f, 1f);
            Beam(m, new Vec3(-WheelRadius, 0f, 0f), new Vec3(WheelRadius, 0f, 0f), 0.022f);
            Beam(m, new Vec3(0f, 0f, 0f), new Vec3(0f, -WheelRadius, 0f), 0.022f);
            return m;
        }

        /// <summary>Poutre de section carrée (côté <paramref name="w"/>) entre deux points, quatre faces.</summary>
        public static void Beam(MeshData m, Vec3 a, Vec3 b, float w)
        {
            var d = new Vec3(b.X - a.X, b.Y - a.Y, b.Z - a.Z);
            var len = (float)Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
            if (len < 1e-5f) return;
            d = new Vec3(d.X / len, d.Y / len, d.Z / len);
            // Deux axes perpendiculaires à la poutre.
            var helper = Math.Abs(d.Y) < 0.9f ? new Vec3(0, 1, 0) : new Vec3(1, 0, 0);
            var u = Normalize(Vec3.Cross(d, helper));
            var v = Normalize(Vec3.Cross(d, u));
            var h = w / 2f;
            Vec3 Off(Vec3 p, float su, float sv) => new Vec3(p.X + (u.X * su + v.X * sv) * h, p.Y + (u.Y * su + v.Y * sv) * h, p.Z + (u.Z * su + v.Z * sv) * h);
            var corners = new[] { (1f, 1f), (-1f, 1f), (-1f, -1f), (1f, -1f) };
            for (var i = 0; i < 4; i++)
            {
                var (su0, sv0) = corners[i];
                var (su1, sv1) = corners[(i + 1) % 4];
                var outward = new Vec3(u.X * (su0 + su1) + v.X * (sv0 + sv1), u.Y * (su0 + su1) + v.Y * (sv0 + sv1), u.Z * (su0 + su1) + v.Z * (sv0 + sv1));
                var i0 = m.AddVertex(Off(a, su0, sv0), 0f, 0f);
                var i1 = m.AddVertex(Off(a, su1, sv1), 1f, 0f);
                var i2 = m.AddVertex(Off(b, su1, sv1), 1f, len);
                var i3 = m.AddVertex(Off(b, su0, sv0), 0f, len);
                m.AddTriangle(i0, i1, i2, outward);
                m.AddTriangle(i0, i2, i3, outward);
            }
        }

        private static Vec3 Normalize(Vec3 v)
        {
            var l = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
            return l > 1e-6f ? new Vec3(v.X / l, v.Y / l, v.Z / l) : new Vec3(0, 1, 0);
        }
    }
}
