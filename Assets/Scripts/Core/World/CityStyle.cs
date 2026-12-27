using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.World
{
    /// <summary>
    /// Emplacements de matériau du monde habillé (un sous-maillage par emplacement dans chaque bloc). L'ordre est celui des
    /// matériaux chargés par l'affichage (World/CityMaterials) : ne pas renuméroter sans lui.
    /// </summary>
    /// <summary>Calques Unity réservés par le monde (numéros libres du projet, sans nom dans l'éditeur).</summary>
    public static class WorldLayers
    {
        /// <summary>Détails fins des façades : la caméra ne les dessine que jusqu'à la distance du niveau de qualité (QualityLevel.detailDistance).</summary>
        public const int FineDetail = 30;
    }

    public enum CitySlot
    {
        RoadPaved = 0,
        RoadDirt = 1,
        Median = 2,
        Lamp = 3,
        Wall0 = 4, // 8 murs : 4 à 11
        RoofTin = 12,
        RoofRust = 13,
        RoofConcrete = 14,
        Windows = 15,
        Signs = 16,
        // 17 à 25 : décors de bas-côté (PropBuilder).
        /// <summary>Façades photo (atlas d'images générées, docs/design/da/prompts-facades.md).</summary>
        Facades = 26,
        /// <summary>Dalles du trottoir le long de l'itinéraire (<see cref="Sidewalk"/>).</summary>
        Sidewalk = 27,
        /// <summary>Goudron sombre : caniveaux et pièces de réfection (<see cref="RoadWear"/>).</summary>
        Patch = 28,
        /// <summary>Nids-de-poule, presque noirs.</summary>
        Pothole = 29,
        // 30 à 40 : lot « visible 3 bis » — cartes de feuillage (découpe alpha, vent) et décalques à fondu (sans ombre propre).
        LeafCard = 30,
        FrondCard = 31,
        BananaCard = 32,
        GrassCard = 33,
        /// <summary>Bas de mur sali de terre rouge.</summary>
        Grime = 34,
        /// <summary>Ombre de contact (sous les voitures, les personnes, les troncs).</summary>
        Shadow = 35,
        BlotchDark = 36,
        BlotchLight = 37,
        BlotchGreen = 38,
        Tyres = 39,
        Puddle = 40,
        // 41 à 45 : lot « visible 11 » — couleurs des marchandises (MarketGoods).
        GoodsRed = 41,
        GoodsGreen = 42,
        GoodsYellow = 43,
        GoodsOrange = 44,
        GoodsBeige = 45,
    }

    /// <summary>Réglages de l'habillage des bâtiments (city_style.json), valeurs par défaut de Claude à valider sur captures.</summary>
    [Serializable]
    public class CityStyleConfig
    {
        /// <summary>Nombre de variantes de mur (matériaux Wall0…).</summary>
        public int wallVariants = 8;
        /// <summary>Distances à l'itinéraire (m) : en dessous de <see cref="nearRouteMeters"/>, immeubles de 2 à 4 niveaux.</summary>
        public float nearRouteMeters = 45f;
        public float midRouteMeters = 120f;
        /// <summary>Probabilités du nombre de niveaux près de l'itinéraire (R+0, R+1, R+2, R+3).</summary>
        public float[] nearLevels = { 0.25f, 0.35f, 0.25f, 0.15f };
        public float[] midLevels = { 0.6f, 0.3f, 0.1f, 0f };
        public float[] farLevels = { 0.85f, 0.15f, 0f, 0f };
        /// <summary>Part des bâtiments de plain-pied couverts de tôle (le reste en dalle béton) ; part de tôle rouillée.</summary>
        public float tinRoofShare = 0.85f;
        public float rustShare = 0.35f;
        /// <summary>Part des bâtiments près de l'itinéraire dont le rez-de-chaussée est une boutique (rideaux, enseigne).</summary>
        public float shopShare = 0.6f;
        /// <summary>Fenêtres, portes et boutiques dessinées seulement à moins de cette distance de l'itinéraire (m) : perf mobile.</summary>
        public float detailMeters = 90f;
        public float levelHeight = 3f;
        public float windowSpacing = 3.2f;
        /// <summary>Faîte des toits en tôle à deux pans (m au-dessus des murs) et débord du toit (m).</summary>
        public float ridgeHeight = 1.3f;
        public float roofOverhang = 0.45f;
        public float parapetHeight = 0.6f;

        /// <summary>Atlas des façades photo : colonnes × rangées de cases (rangée 0 en haut de l'image).</summary>
        public int facadeColumns = 4;
        public int facadeRows = 5;
        /// <summary>Nombre de niveaux du bâtiment de chaque case (0 : pas une façade d'immeuble, par exemple un mur de clôture).</summary>
        public int[] facadeLevels = { 3, 4, 1, 1, 2, 1, 1, 3, 0, 4, 2, 2, 2, 2, 3, 3, 3, 1, 1, 4 };
        /// <summary>Largeur sur hauteur d'une image de façade.</summary>
        public float facadeAspect = 2f;
        /// <summary>Part des bâtiments détaillés près de l'itinéraire qui reçoivent une façade photo côté route.</summary>
        public float facadeShare = 0.85f;
        /// <summary>Mur côté route assez large pour une façade photo (m).</summary>
        public float facadeMinWidth = 4.5f;
    }

    public enum RoofKind { Concrete, TinGable, TinFlat }

    /// <summary>Habillage d'un bâtiment, tiré de façon reproductible (même bâtiment → même façade à chaque lancement).</summary>
    public struct BuildingStyle
    {
        public int Levels;
        public int Wall;
        public RoofKind Roof;
        public bool Rust;
        public bool Shop;
        /// <summary>Case de fenêtre dans l'atlas (0 à 11).</summary>
        public int Window;
        /// <summary>Case d'enseigne (0 à 15) et de porte (12 ou 13).</summary>
        public int Sign;
        public int Door;
        public bool Detailed;
        /// <summary>Façade photo sur le mur côté route (case <see cref="Facade"/> de l'atlas) ; sinon fenêtres et devanture dessinées.</summary>
        public bool HasFacade;
        public int Facade;
    }

    public static class CityStyle
    {
        /// <summary>Style d'un bâtiment d'après sa distance à l'itinéraire et un tirage reproductible (graine = son rang).</summary>
        public static BuildingStyle For(CityStyleConfig c, int seed, int corners, float distanceToRoute)
        {
            var r = new Random(unchecked(seed * 7919 + 17));
            var near = distanceToRoute < c.nearRouteMeters;
            var weights = near ? c.nearLevels : distanceToRoute < c.midRouteMeters ? c.midLevels : c.farLevels;
            var levels = 1 + Pick(weights, r.NextDouble());
            var tin = levels == 1 && r.NextDouble() < c.tinRoofShare;
            var s = new BuildingStyle
            {
                Levels = levels,
                Wall = r.Next(Math.Max(1, c.wallVariants)),
                Roof = !tin ? RoofKind.Concrete : corners == 4 ? RoofKind.TinGable : RoofKind.TinFlat,
                Rust = r.NextDouble() < c.rustShare,
                Shop = near && r.NextDouble() < c.shopShare,
                Window = r.Next(12),
                Sign = r.Next(16),
                Door = 12 + r.Next(2),
                Detailed = distanceToRoute < c.detailMeters,
            };
            // Tirée après le reste : les styles déjà vus ne changent pas.
            var roll = r.NextDouble();
            var pick = r.Next(1 << 16);
            if (near && s.Detailed && roll < c.facadeShare)
            {
                s.Facade = FacadeFor(c, s.Levels, pick);
                s.HasFacade = s.Facade >= 0;
            }
            return s;
        }

        /// <summary>Case de façade photo pour un bâtiment de <paramref name="levels"/> niveaux (-1 si aucune ne convient).</summary>
        public static int FacadeFor(CityStyleConfig c, int levels, int pick)
        {
            if (c.facadeLevels == null) return -1;
            var count = 0;
            foreach (var l in c.facadeLevels) if (l == levels) count++;
            if (count == 0) return -1;
            var k = Math.Abs(pick) % count;
            for (var i = 0; i < c.facadeLevels.Length; i++)
                if (c.facadeLevels[i] == levels && k-- == 0) return i;
            return -1;
        }

        /// <summary>Indice tiré selon des poids (somme quelconque) ; le dernier si les poids sont nuls.</summary>
        public static int Pick(float[] weights, double roll)
        {
            if (weights == null || weights.Length == 0) return 0;
            var total = 0f;
            foreach (var w in weights) total += Math.Max(0f, w);
            if (total <= 0f) return 0;
            var x = roll * total;
            for (var i = 0; i < weights.Length; i++)
            {
                x -= Math.Max(0f, weights[i]);
                if (x < 0) return i;
            }
            return weights.Length - 1;
        }

        /// <summary>Hauteur des murs (m), parapet non compris.</summary>
        public static float WallHeight(CityStyleConfig c, BuildingStyle s) => s.Levels * c.levelHeight;
    }

    /// <summary>Les sous-maillages d'un bloc du monde, un par emplacement de matériau.</summary>
    public sealed class MeshSet
    {
        private readonly Dictionary<int, MeshData> _meshes = new Dictionary<int, MeshData>();

        public MeshData this[CitySlot slot] => Get((int)slot);

        public MeshData Get(int slot)
        {
            if (!_meshes.TryGetValue(slot, out var m)) _meshes[slot] = m = new MeshData();
            return m;
        }

        public IEnumerable<KeyValuePair<int, MeshData>> Slots => _meshes;
        public int VertexCount
        {
            get
            {
                var n = 0;
                foreach (var kv in _meshes) n += kv.Value.Vertices.Count;
                return n;
            }
        }
    }
}
