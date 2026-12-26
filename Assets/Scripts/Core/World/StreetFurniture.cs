using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.World
{
    /// <summary>Un pôle d'animation de rue (carrefour, marché) : où il est le long de l'itinéraire et ce qu'on y met.</summary>
    [Serializable]
    public class PlazaHub
    {
        public string name = "";
        /// <summary>Distance le long de l'itinéraire (m) du centre du pôle.</summary>
        public float alongMeters;
        public float radius = 45f;
        /// <summary>Rangées d'étals bâchés (chacune de 3 à 6 étals), billboards, panneaux, abribus, kiosques, personnes debout.</summary>
        public int stallRows = 4;
        public int parasols = 8;
        public int billboards = 2;
        public int signs = 5;
        public int shelters = 1;
        public int kiosks = 2;
        public int crowd = 24;
    }

    /// <summary>Réglages du mobilier de rue et des marchés (plaza.json), valeurs par défaut de Claude (26/12).</summary>
    [Serializable]
    public class PlazaConfig
    {
        public PlazaHub[] hubs = Array.Empty<PlazaHub>();
        /// <summary>Distance minimale entre deux étals (m) et à la chaussée (m).</summary>
        public float stallSpacing = 2.6f;
        public float roadMargin = 1.4f;
    }

    public enum FurnitureKind { TarpStall, Parasol, Billboard, RoadSign, Shelter, Kiosk }

    public struct FurnitureItem
    {
        public FurnitureKind Kind;
        public float X, Z;
        /// <summary>Alignement (le long de la façade de l'objet) ; la face avant regarde vers (NormalX, NormalZ).</summary>
        public float DirX, DirZ, NormalX, NormalZ;
        public int Variant;
        public float Width;
    }

    public struct CrowdSpot
    {
        public float X, Z, FaceX, FaceZ;
        public int Look;
    }

    public sealed class PlazaPlan
    {
        public readonly List<FurnitureItem> Items = new List<FurnitureItem>();
        public readonly List<CrowdSpot> Crowd = new List<CrowdSpot>();
    }

    /// <summary>
    /// Mobilier de rue et marchés autour des carrefours : rangées d'étals bâchés, parasols, billboards, panneaux de
    /// signalisation, abribus, kiosques, et la foule qui s'y presse. Placement reproductible, jamais sur une chaussée ni dans un
    /// bâtiment ; logique pure (maillages : <see cref="StreetFurnitureBuilder"/>).
    /// </summary>
    public static class StreetFurniture
    {
        /// <param name="onRoad">Le point (x, z) est-il sur une chaussée (toutes les rues), avec cette marge en m ?</param>
        /// <param name="blocked">Un bâtiment occupe-t-il le disque (x, z, rayon) ?</param>
        public static PlazaPlan Plan(PlazaConfig c, float[] route, RoadEdges edges, Func<float, float, float, bool> onRoad,
            Func<float, float, float, bool> blocked, int seed)
        {
            var plan = new PlazaPlan();
            if (route == null || route.Length < 4 || c?.hubs == null) return plan;
            var cum = WorldGeometry.CumulativeLengths(route);
            var length = cum[cum.Length - 1];
            var rnd = new Random(seed);
            var taken = new List<float[]>(); // x, z, rayon

            bool Free(float x, float z, float r, float margin)
            {
                if (onRoad(x, z, margin) || blocked(x, z, r)) return false;
                foreach (var t in taken)
                    if ((t[0] - x) * (t[0] - x) + (t[1] - z) * (t[1] - z) < (t[2] + r) * (t[2] + r)) return false;
                return true;
            }

            foreach (var hub in c.hubs)
            {
                var along = Math.Max(0f, Math.Min(length, hub.alongMeters));
                WorldGeometry.SampleAlong(route, cum, along, out var hx, out var hz, out var rdx, out var rdz);
                var firstOfHub = plan.Items.Count;

                // Direction de la façade d'un étal : celle de la route ou sa perpendiculaire ; la face avant regarde le centre du pôle.
                void Facing(float x, float z, bool perpendicular, out float dx, out float dz, out float nx, out float nz)
                {
                    dx = perpendicular ? rdz : rdx; dz = perpendicular ? -rdx : rdz;
                    nx = hx - x; nz = hz - z;
                    // Normale = celle des deux perpendiculaires à (dx, dz) qui regarde le centre.
                    float px = dz, pz = -dx;
                    if (px * nx + pz * nz < 0f) { px = -px; pz = -pz; }
                    nx = px; nz = pz;
                }

                // Rangées d'étals bâchés : une ancre, puis 3 à 6 étals côte à côte.
                for (var row = 0; row < hub.stallRows; row++)
                    for (var attempt = 0; attempt < 18; attempt++)
                    {
                        var a = (float)rnd.NextDouble() * 2f * (float)Math.PI;
                        var r = 7f + (float)rnd.NextDouble() * (hub.radius - 7f);
                        float ax = hx + (float)Math.Cos(a) * r, az = hz + (float)Math.Sin(a) * r;
                        var perp = rnd.Next(2) == 0;
                        Facing(ax, az, perp, out var dx, out var dz, out var nx, out var nz);
                        var count = 3 + rnd.Next(4);
                        var placed = 0;
                        var variant0 = rnd.Next(3);
                        for (var k = 0; k < count; k++)
                        {
                            float x = ax + dx * k * c.stallSpacing, z = az + dz * k * c.stallSpacing;
                            if (!Free(x, z, 1.5f, c.roadMargin + 1.2f)) break;
                            // Étal dans la rangée : tout l'emplacement (avant et arrière) hors chaussée.
                            if (onRoad(x + nx * 1.0f, z + nz * 1.0f, c.roadMargin) || onRoad(x - nx * 1.4f, z - nz * 1.4f, c.roadMargin)) break;
                            taken.Add(new[] { x, z, 1.4f });
                            plan.Items.Add(new FurnitureItem { Kind = FurnitureKind.TarpStall, X = x, Z = z, DirX = dx, DirZ = dz, NormalX = nx, NormalZ = nz, Variant = (variant0 + k / 2) % 3 + 3 * rnd.Next(2), Width = 2.2f });
                            placed++;
                        }
                        if (placed >= 2) break;
                    }

                void Scatter(int count, FurnitureKind kind, float radius, float width, float margin, int tries = 30)
                {
                    for (var n = 0; n < count; n++)
                        for (var t = 0; t < tries; t++)
                        {
                            var a = (float)rnd.NextDouble() * 2f * (float)Math.PI;
                            var r = 5f + (float)rnd.NextDouble() * (hub.radius - 5f);
                            float x = hx + (float)Math.Cos(a) * r, z = hz + (float)Math.Sin(a) * r;
                            if (!Free(x, z, radius, margin)) continue;
                            // Face avant vers le centre du pôle (les clients viennent de là), façade perpendiculaire.
                            var nx = hx - x; var nz = hz - z;
                            var len = (float)Math.Sqrt(nx * nx + nz * nz);
                            if (len < 1e-3f) continue;
                            nx /= len; nz /= len;
                            // Un abri ou un kiosque s'aligne sur la route ; on garde l'orientation la plus proche de la route.
                            float dx = nz, dz = -nx;
                            taken.Add(new[] { x, z, radius });
                            plan.Items.Add(new FurnitureItem { Kind = kind, X = x, Z = z, DirX = dx, DirZ = dz, NormalX = nx, NormalZ = nz, Variant = rnd.Next(16), Width = width });
                            break;
                        }
                }

                Scatter(hub.parasols, FurnitureKind.Parasol, 1.6f, 1.8f, c.roadMargin + 0.8f);
                Scatter(hub.kiosks, FurnitureKind.Kiosk, 2.4f, 2.6f, c.roadMargin + 1.5f);
                Scatter(hub.shelters, FurnitureKind.Shelter, 2.4f, 3.6f, c.roadMargin + 1.0f);

                // Billboards et panneaux : au bord de la chaussée de l'itinéraire, face au trafic qui arrive.
                for (var n = 0; n < hub.billboards + hub.signs; n++)
                {
                    var bill = n < hub.billboards;
                    for (var t = 0; t < 30; t++)
                    {
                        var d = along + ((float)rnd.NextDouble() * 2f - 1f) * hub.radius;
                        if (d < 0f || d > length) continue;
                        var side = rnd.Next(2) == 0 ? 1f : -1f;
                        WorldGeometry.SampleAlong(route, cum, d, out var cx, out var cz, out var dx, out var dz);
                        var offset = edges.At(d, side) + (bill ? 2.2f : 0.9f);
                        float x = cx + dz * offset * side, z = cz - dx * offset * side;
                        var rad = bill ? 2.6f : 0.6f;
                        if (!Free(x, z, rad, 0.3f)) continue;
                        taken.Add(new[] { x, z, rad });
                        // Face vers le trafic qui arrive dans le sens de l'itinéraire : normale = -direction ; façade = perpendiculaire.
                        plan.Items.Add(new FurnitureItem
                        {
                            Kind = bill ? FurnitureKind.Billboard : FurnitureKind.RoadSign, X = x, Z = z, DirX = dz, DirZ = -dx,
                            NormalX = -dx, NormalZ = -dz, Variant = rnd.Next(16), Width = bill ? 4.8f : 0.7f,
                        });
                        break;
                    }
                }

                // La foule : devant les étals (clients qui regardent la marchandise), puis des petits groupes qui discutent.
                var crowd = 0;
                for (var i = firstOfHub; i < plan.Items.Count && crowd < hub.crowd; i++)
                {
                    var it = plan.Items[i];
                    if (it.Kind != FurnitureKind.TarpStall && it.Kind != FurnitureKind.Parasol && it.Kind != FurnitureKind.Kiosk) continue;
                    if (rnd.NextDouble() < 0.35) continue;
                    float x = it.X + it.NormalX * 1.5f + it.DirX * ((float)rnd.NextDouble() - 0.5f) * 1.2f;
                    float z = it.Z + it.NormalZ * 1.5f + it.DirZ * ((float)rnd.NextDouble() - 0.5f) * 1.2f;
                    if (onRoad(x, z, 0.5f) || blocked(x, z, 0.3f)) continue;
                    plan.Crowd.Add(new CrowdSpot { X = x, Z = z, FaceX = -it.NormalX, FaceZ = -it.NormalZ, Look = rnd.Next(1000) });
                    crowd++;
                }
                for (var t = 0; crowd < hub.crowd && t < hub.crowd * 8; t++)
                {
                    var a = (float)rnd.NextDouble() * 2f * (float)Math.PI;
                    var r = 4f + (float)rnd.NextDouble() * (hub.radius - 4f);
                    float x = hx + (float)Math.Cos(a) * r, z = hz + (float)Math.Sin(a) * r;
                    if (onRoad(x, z, 1.0f) || blocked(x, z, 0.4f)) continue;
                    var ox = x; var oz = z;
                    var groupSize = 2 + rnd.Next(2);
                    for (var g = 0; g < groupSize && crowd < hub.crowd; g++, crowd++)
                    {
                        var ga = g * 2f * (float)Math.PI / groupSize;
                        float gx = ox + (float)Math.Cos(ga) * 0.55f, gz = oz + (float)Math.Sin(ga) * 0.55f;
                        plan.Crowd.Add(new CrowdSpot { X = gx, Z = gz, FaceX = ox - gx, FaceZ = oz - gz, Look = rnd.Next(1000) });
                    }
                }
            }
            return plan;
        }
    }
}
