using System.Collections.Generic;
using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaxiKmer.World
{
    /// <summary>
    /// Construit le monde au lancement à partir du JSON OSM : sol, routes, bâtiments (blocs gris),
    /// regroupés par cases de <see cref="chunkSize"/> m pour limiter les appels de rendu sur téléphone.
    /// Le monde est plat pour le jalon 1 (pas de relief).
    /// </summary>
    public sealed class WorldBuilder : MonoBehaviour
    {
        [Tooltip("Fichier dans Assets/Resources, sans extension.")]
        public string worldResource = "Data/world_messassi_etoudi";
        public Material roadMaterial;
        public Material mainRoadMaterial;
        public Material buildingMaterial;
        public Material groundMaterial;
        public float chunkSize = 250f;
        /// <summary>Taille (m) des cases des détails fins des façades : assez petites pour que la distance de dessin les retire au loin.</summary>
        public float detailCellSize = 50f;
        public bool buildingColliders = true;
        [Tooltip("Muret central de la double voie (références photo : RN1 à Emana, séparateur béton).")]
        public float medianWidth = 0.5f;
        public float medianHeight = 0.8f;
        [Tooltip("Lampadaires doubles sur le muret, tous les … m.")]
        public float lampSpacing = 38f;
        public float lampHeight = 10f;

        public WorldData Data { get; private set; }

        /// <summary>Rues goudronnées en plus des grands axes ; les autres (résidentielles, de service) sont en terre.</summary>
        private static readonly HashSet<string> Paved = new HashSet<string> { "tertiary", "tertiary_link", "unclassified" };

        private static readonly HashSet<string> MainRoads = new HashSet<string>
        {
            "trunk", "primary", "secondary", "trunk_link", "primary_link", "secondary_link",
        };

        private void Awake() => BuildNow();

        /// <summary>Charge et construit le monde (aussi appelé par l'éditeur pour les captures de contrôle).</summary>
        public void BuildNow()
        {
            if (Data != null) return;
            var text = Resources.Load<TextAsset>(worldResource);
            if (text == null)
            {
                Debug.LogError($"[TaxiKmer] Monde introuvable : Resources/{worldResource}");
                return;
            }
            Data = JsonUtility.FromJson<WorldData>(text.text);
            Build(Data);
        }

        private void Build(WorldData data)
        {
            // Monde habillé (planche d'ambiance v1) : un jeu de sous-maillages par bloc, un par matériau (CitySlot).
            var roads = new Dictionary<Vector2Int, MeshSet>();
            var buildings = new Dictionary<Vector2Int, MeshSet>();
            var buildingDetails = new Dictionary<Vector2Int, MeshSet>(); // détails fins, par petites cases : dessinés de près seulement
            // Lot 14 : un seul groupe pour tout ce qui est solide (bâtiments, murets, front de rue) et un seul pour le décor sans
            // collision (bas-côtés, lampadaires, mobilier de rue). Avant, chaque groupe redessinait ses propres sous-maillages des
            // mêmes matériaux (murs, tôles, bâches) dans chaque bloc : autant d'appels de dessin en trop, ombres comprises.
            var props = new Dictionary<Vector2Int, MeshSet>();
            var medians = buildingColliders ? buildings : new Dictionary<Vector2Int, MeshSet>();
            var lamps = props;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;

            foreach (var r in data.roads)
            {
                if (r.xz.Length < 4) continue;
                var main = MainRoads.Contains(r.highway);
                // Grands axes goudronnés ; rues de quartier en terre rouge (références photo de Kevin).
                var paved = main || Paved.Contains(r.highway);
                var target = GetSet(roads, Cell(r.xz[0], r.xz[1]))[paved ? CitySlot.RoadPaved : CitySlot.RoadDirt];
                // Les grands axes un peu plus haut que les petites rues : pas de scintillement aux carrefours.
                WorldGeometry.AddRoadStrip(target, r.xz, Mathf.Max(3f, r.width), main ? 0.04f : 0.03f);
                for (var i = 0; i < r.xz.Length; i += 2)
                {
                    minX = Mathf.Min(minX, r.xz[i]); maxX = Mathf.Max(maxX, r.xz[i]);
                    minZ = Mathf.Min(minZ, r.xz[i + 1]); maxZ = Mathf.Max(maxZ, r.xz[i + 1]);
                }
            }

            var style = LoadStyle();
            var route = data.route != null && data.route.xz != null && data.route.xz.Length >= 4 ? data.route.xz : null;
            var routeCum = route != null ? WorldGeometry.CumulativeLengths(route) : null;
            bool FacesRoute(float x, float z, float nx, float nz)
            {
                if (route == null) return true;
                WorldGeometry.Project(route, routeCum, x, z, out var along, out var dist);
                WorldGeometry.SampleAlong(route, routeCum, along, out var px, out var pz, out _, out _);
                var dx = px - x;
                var dz = pz - z;
                var l = Mathf.Sqrt(dx * dx + dz * dz);
                return l < 1e-3f || (dx * nx + dz * nz) / l > 0.4f;
            }
            var detailed = 0;
            for (var bi = 0; bi < data.buildings.Length; bi++)
            {
                var b = data.buildings[bi];
                if (b.xz.Length < 6) continue;
                var distance = 1e6f;
                if (route != null)
                {
                    WorldGeometry.Project(route, routeCum, b.xz[0], b.xz[1], out _, out distance);
                }
                var s = CityStyle.For(style, b.id != 0 ? (int)(b.id % int.MaxValue) : bi, b.xz.Length / 2, distance);
                if (b.levels > 1 && b.levels != s.Levels)
                {
                    s.Levels = b.levels; // étages connus d'OpenStreetMap : prioritaires, et la façade photo suit
                    if (s.HasFacade) s.HasFacade = (s.Facade = CityStyle.FacadeFor(style, s.Levels, bi)) >= 0;
                }
                if (s.Detailed) detailed++;
                FacadeBuilder.Build(GetSet(buildings, Cell(b.xz[0], b.xz[1])), b.xz, s, style, FacesRoute,
                    GetSet(buildingDetails, new Vector2Int(Mathf.FloorToInt(b.xz[0] / detailCellSize), Mathf.FloorToInt(b.xz[1] / detailCellSize))));
            }

            // Murets centraux et lampadaires doubles (références photo de Kevin : RN1 en 2 × 2 voies).
            if (data.traffic?.medians != null)
                foreach (var m in data.traffic.medians)
                {
                    if (m.xz == null || m.xz.Length < 4) continue;
                    WorldGeometry.AddWallStrip(GetSet(medians, Cell(m.xz[0], m.xz[1]))[CitySlot.Median], m.xz, medianWidth, medianHeight);
                    AddLamps(lamps, m.xz);
                }

            // Bas-côtés de l'itinéraire : poteaux et fils, arbres, étals sous parasol (Core/World/RoadsideProps).
            var sidewalks = new Dictionary<Vector2Int, MeshSet>();
            var obstacles = BuildProps(data, props, sidewalks, buildings);

            var root = transform;
            Emit(root, "Routes", roads, false, NoShadow);
            if (medians != buildings) Emit(root, "Murets centraux", medians, true);
            Emit(root, "Bâtiments", buildings, buildingColliders);
            // Détails fins : hors de la passe d'ombres (barreaux et cadres de quelques centimètres, plus fins qu'un texel de la carte d'ombre).
            Emit(root, "Détails des façades", buildingDetails, false, _ => false, WorldLayers.FineDetail);
            Emit(root, "Bas-côtés", props, false, RoadsideShadow);
            Emit(root, "Trottoirs", sidewalks, false, NoShadow); // sans collisionneur : la bordure ne bloque pas le taxi
            AddObstacles(root, obstacles);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Sol";
            ground.transform.SetParent(root, false);
            const float margin = 300f;
            ground.transform.position = new Vector3((minX + maxX) / 2f, 0f, (minZ + maxZ) / 2f);
            // Un Plane Unity mesure 10 × 10 m.
            var sizeX = maxX - minX + 2 * margin;
            var sizeZ = maxZ - minZ + 2 * margin;
            ground.transform.localScale = new Vector3(sizeX / 10f, 1f, sizeZ / 10f);
            var groundMat = CityMaterials.Named("Ground", groundMaterial);
            if (groundMat != null)
            {
                // Latérite répétée tous les 6 m (instance propre au sol : sa répétition dépend de la taille du monde).
                var mat = new Material(groundMat) { name = "Sol (latérite)" };
                mat.mainTextureScale = new Vector2(sizeX / 6f, sizeZ / 6f);
                ground.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            Debug.Log($"[TaxiKmer] Monde construit : {data.roads.Length} routes, {data.buildings.Length} bâtiments " +
                      $"(dont {detailed} détaillés), {roads.Count + buildings.Count} blocs de maillage.");
        }

        /// <summary>Planifie et construit les décors de bas-côté ; rend les obstacles à doter d'un collisionneur (troncs, poteaux).</summary>
        /// <summary>Test « sur le goudron d'un grand axe » rapide : segments rangés dans une grille de 20 m.</summary>
        private static System.Func<float, float, bool> AsphaltIndex(WorldData data)
        {
            var grid = new Dictionary<Vector2Int, List<Vector4>>();
            var halfWidths = new Dictionary<Vector4, float>();
            foreach (var r in data.roads)
            {
                if (!MainRoads.Contains(r.highway) || r.xz.Length < 4) continue;
                var half = Mathf.Max(3f, r.width) / 2f;
                for (var i = 0; i + 3 < r.xz.Length; i += 2)
                {
                    var seg = new Vector4(r.xz[i], r.xz[i + 1], r.xz[i + 2], r.xz[i + 3]);
                    halfWidths[seg] = half;
                    int x0 = Mathf.FloorToInt((Mathf.Min(seg.x, seg.z) - half) / 20f), x1 = Mathf.FloorToInt((Mathf.Max(seg.x, seg.z) + half) / 20f);
                    int z0 = Mathf.FloorToInt((Mathf.Min(seg.y, seg.w) - half) / 20f), z1 = Mathf.FloorToInt((Mathf.Max(seg.y, seg.w) + half) / 20f);
                    for (var gx = x0; gx <= x1; gx++)
                        for (var gz = z0; gz <= z1; gz++)
                        {
                            var key = new Vector2Int(gx, gz);
                            if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<Vector4>();
                            list.Add(seg);
                        }
                }
            }
            return (x, z) =>
            {
                if (!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / 20f), Mathf.FloorToInt(z / 20f)), out var list)) return false;
                foreach (var s in list)
                    if (SegmentDistance(x, z, s.x, s.y, s.z, s.w) < halfWidths[s]) return true;
                return false;
            };
        }

        /// <summary>Test « sur une chaussée, toutes rues confondues, à cette marge près » : segments en grille de 20 m (mobilier de rue).</summary>
        private static System.Func<float, float, float, bool> AllRoadsIndex(WorldData data)
        {
            var grid = new Dictionary<Vector2Int, List<Vector4>>();
            var halfWidths = new Dictionary<Vector4, float>();
            foreach (var r in data.roads)
            {
                if (r.xz.Length < 4) continue;
                var half = Mathf.Max(3f, r.width) / 2f;
                var pad = half + 5f;
                for (var i = 0; i + 3 < r.xz.Length; i += 2)
                {
                    var seg = new Vector4(r.xz[i], r.xz[i + 1], r.xz[i + 2], r.xz[i + 3]);
                    halfWidths[seg] = half;
                    int x0 = Mathf.FloorToInt((Mathf.Min(seg.x, seg.z) - pad) / 20f), x1 = Mathf.FloorToInt((Mathf.Max(seg.x, seg.z) + pad) / 20f);
                    int z0 = Mathf.FloorToInt((Mathf.Min(seg.y, seg.w) - pad) / 20f), z1 = Mathf.FloorToInt((Mathf.Max(seg.y, seg.w) + pad) / 20f);
                    for (var gx = x0; gx <= x1; gx++)
                        for (var gz = z0; gz <= z1; gz++)
                        {
                            var key = new Vector2Int(gx, gz);
                            if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<Vector4>();
                            list.Add(seg);
                        }
                }
            }
            return (x, z, margin) =>
            {
                if (!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / 20f), Mathf.FloorToInt(z / 20f)), out var list)) return false;
                foreach (var s in list)
                    if (SegmentDistance(x, z, s.x, s.y, s.z, s.w) < halfWidths[s] + margin) return true;
                return false;
            };
        }

        /// <summary>Personnes debout des marchés et carrefours (affichées par <c>TrafficView.AddCrowd</c>).</summary>
        public IReadOnlyList<CrowdSpot> CrowdSpots { get; private set; } = new List<CrowdSpot>();

        /// <summary>Mobilier du marché (étals, kiosques, abris…), pour la vie de la rue et les captures.</summary>
        public IReadOnlyList<FurnitureItem> PlazaItems { get; private set; } = new List<FurnitureItem>();

        /// <summary>Fûts de braises des grills (point d'où monte la fumée), à 0,55 m du sol.</summary>
        public IReadOnlyList<Vector3> GrillSpots { get; private set; } = new List<Vector3>();

        private List<Prop> BuildProps(WorldData data, Dictionary<Vector2Int, MeshSet> props, Dictionary<Vector2Int, MeshSet> sidewalks, Dictionary<Vector2Int, MeshSet> buildings)
        {
            var text = Resources.Load<TextAsset>("Data/roadside");
            var config = text != null ? JsonUtility.FromJson<RoadsideConfig>(text.text) : new RoadsideConfig();
            var stopsText = Resources.Load<TextAsset>(worldResource.Replace("world_", "stops_"));
            var stopsAlong = new List<float>();
            if (stopsText != null)
                foreach (var s in JsonUtility.FromJson<Core.Rides.StopsConfig>(stopsText.text).stops) stopsAlong.Add(s.distanceAlongRouteMeters);

            bool NearOtherRoad(float x, float z)
            {
                foreach (var r in data.roads)
                {
                    if (MainRoads.Contains(r.highway) || r.xz.Length < 4) continue;
                    for (var i = 0; i + 3 < r.xz.Length; i += 2)
                        if (SegmentDistance(x, z, r.xz[i], r.xz[i + 1], r.xz[i + 2], r.xz[i + 3]) < config.junctionClearance + r.width / 2f) return true;
                }
                return false;
            }
            // Bord réel du goudron de chaque côté de l'itinéraire (une ou deux chaussées) : trottoir, décors et front de rue
            // s'y alignent.
            var edges = data.route?.xz != null ? RoadEdges.Measure(data.route.xz, AsphaltIndex(data)) : RoadEdges.Constant(3.25f);
            var list = RoadsideProps.Plan(config, data.route?.xz, stopsAlong, edges, NearOtherRoad, 2711);

            // Front de rue : kiosques, conteneurs, murs, là où il n'y a pas déjà un bâtiment (Core/World/Frontage).
            var fText = Resources.Load<TextAsset>("Data/frontage");
            var fConfig = fText != null ? JsonUtility.FromJson<FrontageConfig>(fText.text) : new FrontageConfig();
            var index = BuildingIndex(data);
            bool Blocked(float x, float z, float radius)
            {
                var cx = Mathf.FloorToInt(x / 20f);
                var cz = Mathf.FloorToInt(z / 20f);
                for (var i = -1; i <= 1; i++)
                    for (var j = -1; j <= 1; j++)
                        if (index.TryGetValue(new Vector2Int(cx + i, cz + j), out var boxes))
                            foreach (var b in boxes)
                                if (x + radius > b.xMin && x - radius < b.xMax && z + radius > b.yMin && z - radius < b.yMax) return true;
                return false;
            }
            bool NearJunction(float x, float z)
            {
                foreach (var r in data.roads)
                {
                    if (MainRoads.Contains(r.highway) || r.xz.Length < 4) continue;
                    for (var i = 0; i + 3 < r.xz.Length; i += 2)
                        if (SegmentDistance(x, z, r.xz[i], r.xz[i + 1], r.xz[i + 2], r.xz[i + 3]) < fConfig.junctionClearance + r.width / 2f) return true;
                }
                return false;
            }
            var frontage = Frontage.Plan(fConfig, data.route?.xz, edges, Blocked, NearJunction, 4049);
            Sidewalk.Build((x, z) => GetSet(sidewalks, Cell(x, z)), fConfig, data.route?.xz, edges, NearJunction);
            RoadWear.Build((x, z) => GetSet(sidewalks, Cell(x, z)), data.route?.xz, edges, NearJunction, 9127);
            var front = buildingColliders ? buildings : new Dictionary<Vector2Int, MeshSet>(); // solide comme les bâtiments : même groupe
            bool Occupied(float x, float z, float r)
            {
                if (Blocked(x, z, r)) return true;
                foreach (var f in frontage)
                    if ((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z) < (f.Width / 2f + r) * (f.Width / 2f + r)) return true;
                return false;
            }
            // Végétation, taches de sol, traces, flaques, cailloux (niveau Bas : moins dense via quality.json plus tard).
            GroundDressing.Build((x, z) => GetSet(props, Cell(x, z)), (x, z) => GetSet(sidewalks, Cell(x, z)), data.route?.xz, edges,
                NearJunction, Occupied, new GroundDressing.Options { SidewalkWidth = fConfig.sidewalkWidth }, 5531);
            // Mobilier de rue et marchés autour des carrefours (Core/World/StreetFurniture) : étals bâchés, parasols, billboards,
            // panneaux, abribus, kiosques et la foule qui s'y presse.
            var plazaText = Resources.Load<TextAsset>("Data/plaza");
            var plazaConfig = plazaText != null ? JsonUtility.FromJson<PlazaConfig>(plazaText.text) : new PlazaConfig();
            var onAnyRoad = AllRoadsIndex(data);
            bool OccupiedByFrontage(float x, float z, float r)
            {
                if (Blocked(x, z, r)) return true;
                foreach (var f in frontage)
                    if ((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z) < (f.Width / 2f + r) * (f.Width / 2f + r)) return true;
                return false;
            }
            var plaza = StreetFurniture.Plan(plazaConfig, data.route?.xz, edges, onAnyRoad, OccupiedByFrontage, 8317);
            foreach (var item in plaza.Items) StreetFurnitureBuilder.Build(GetSet(props, Cell(item.X, item.Z)), item); // mobilier de rue : avec les bas-côtés
            var plazaGround = new Dictionary<Vector2Int, MeshSet>();
            foreach (var item in plaza.Items) StreetFurnitureBuilder.BuildGround(GetSet(plazaGround, Cell(item.X, item.Z)), item);
            Emit(transform, "Sol de marché", plazaGround, false, NoShadow);
            CrowdSpots = plaza.Crowd;
            PlazaItems = plaza.Items;
            var grills = new List<Vector3>();
            foreach (var item in plaza.Items)
                if (StreetFurnitureBuilder.HasGrill(item)) { var (gx, gz) = StreetFurnitureBuilder.GrillSpot(item); grills.Add(new Vector3(gx, 0.62f, gz)); }
            GrillSpots = grills;
            if (data.route != null && data.route.xz != null && data.route.xz.Length >= 4)
            {
                float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
                for (var i = 0; i + 1 < data.route.xz.Length; i += 2)
                {
                    x0 = Mathf.Min(x0, data.route.xz[i]); x1 = Mathf.Max(x1, data.route.xz[i]);
                    z0 = Mathf.Min(z0, data.route.xz[i + 1]); z1 = Mathf.Max(z1, data.route.xz[i + 1]);
                }
                EarthVariation.Create(transform, x0 - 400f, z0 - 400f, x1 + 400f, z1 + 400f);
            }
            Debug.Log($"[TaxiKmer] Mobilier de rue : {plaza.Items.Count} éléments, {plaza.Crowd.Count} personnes.");
            var cityStyle = LoadStyle(); // atlas des façades photo
            foreach (var f in frontage) Frontage.Build(GetSet(front, Cell(f.X, f.Z)), f, fConfig, cityStyle);
            if (front != buildings) Emit(transform, "Front de rue", front, true); // murs et kiosques solides : on ne roule pas au travers
            Debug.Log($"[TaxiKmer] Front de rue : {frontage.Count} éléments.");
            var models = new GameObject("Objets de rue").transform;
            models.SetParent(transform, false);
            foreach (var p in list)
            {
                if (RoadsideProps.IsModel(p.Kind)) PlaceModel(models, p);
                else PropBuilder.Build(GetSet(props, Cell(p.X, p.Z)), p, config);
            }
            return list;
        }

        /// <summary>Modèle scanné (Resources/Art/Props) posé au sol, orienté au hasard ; absent : rien (pas d'erreur).</summary>
        private static void PlaceModel(Transform parent, Prop p)
        {
            var name = p.Kind switch
            {
                PropKind.Chair => "plastic_monobloc_chair_01",
                PropKind.Crate => "plastic_crate_01",
                PropKind.Jerrycan => "plastic_jerrycan",
                PropKind.Tyre => "old_tyre",
                PropKind.Barrel => "Barrel_01",
                PropKind.CementBag => "cement_bag",
                _ => "wooden_crate_01",
            };
            if (!PropModels.TryGetValue(name, out var prefab)) PropModels[name] = prefab = Resources.Load<GameObject>($"Art/Props/{name}/{name}");
            if (prefab == null) return;
            var go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(new Vector3(p.X, 0f, p.Z), Quaternion.LookRotation(new Vector3(p.DirX, 0f, p.DirZ) + new Vector3(0f, 0f, 1e-4f), Vector3.up));
            go.isStatic = true;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            RenderOrder.ApplyUnder(go);
        }

        private static readonly Dictionary<string, GameObject> PropModels = new Dictionary<string, GameObject>();

        /// <summary>Boîtes englobantes des bâtiments, rangées par cases de 20 m (le front de rue ne les chevauche pas).</summary>
        private static Dictionary<Vector2Int, List<Rect>> BuildingIndex(WorldData data)
        {
            var index = new Dictionary<Vector2Int, List<Rect>>();
            foreach (var b in data.buildings)
            {
                if (b.xz.Length < 6) continue;
                float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
                for (var i = 0; i < b.xz.Length; i += 2)
                {
                    minX = Mathf.Min(minX, b.xz[i]); maxX = Mathf.Max(maxX, b.xz[i]);
                    minZ = Mathf.Min(minZ, b.xz[i + 1]); maxZ = Mathf.Max(maxZ, b.xz[i + 1]);
                }
                var rect = Rect.MinMaxRect(minX, minZ, maxX, maxZ);
                for (var cx = Mathf.FloorToInt(minX / 20f); cx <= Mathf.FloorToInt(maxX / 20f); cx++)
                    for (var cz = Mathf.FloorToInt(minZ / 20f); cz <= Mathf.FloorToInt(maxZ / 20f); cz++)
                    {
                        var key = new Vector2Int(cx, cz);
                        if (!index.TryGetValue(key, out var list)) index[key] = list = new List<Rect>();
                        list.Add(rect);
                    }
            }
            return index;
        }

        private static float SegmentDistance(float x, float z, float ax, float az, float bx, float bz)
        {
            float ex = bx - ax, ez = bz - az;
            var len2 = ex * ex + ez * ez;
            var t = len2 > 1e-6f ? Mathf.Clamp01(((x - ax) * ex + (z - az) * ez) / len2) : 0f;
            float dx = ax + ex * t - x, dz = az + ez * t - z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Collisionneurs simples des troncs et poteaux (on peut les percuter) ; étals et palmes sans collision.</summary>
        private static void AddObstacles(Transform root, List<Prop> props)
        {
            var group = new GameObject("Obstacles des bas-côtés").transform;
            group.SetParent(root, false);
            foreach (var p in props)
            {
                if (p.Kind == PropKind.Stall || RoadsideProps.IsModel(p.Kind)) continue;
                var go = new GameObject(p.Kind.ToString());
                go.transform.SetParent(group, false);
                go.transform.position = new Vector3(p.X, 2f, p.Z);
                go.isStatic = true;
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = p.Kind == PropKind.Pole ? 0.15f : 0.3f * p.Scale;
                capsule.height = 4f;
            }
        }

        private static CityStyleConfig LoadStyle()
        {
            var text = Resources.Load<TextAsset>("Data/city_style");
            return text != null ? JsonUtility.FromJson<CityStyleConfig>(text.text) : new CityStyleConfig();
        }

        /// <summary>Lampadaire double tous les <see cref="lampSpacing"/> m : mât au milieu du muret, deux bras vers les chaussées.</summary>
        private void AddLamps(Dictionary<Vector2Int, MeshSet> lamps, float[] xz)
        {
            var cum = WorldGeometry.CumulativeLengths(xz);
            var length = cum[cum.Length - 1];
            if (length < lampSpacing * 0.5f || lampSpacing <= 0f) return;
            for (var d = lampSpacing * 0.5f; d < length; d += lampSpacing)
            {
                WorldGeometry.SampleAlong(xz, cum, d, out var x, out var z, out var dx, out var dz);
                var mesh = GetSet(lamps, Cell(x, z))[CitySlot.Lamp];
                float rx = dz, rz = -dx; // perpendiculaire au muret
                WorldGeometry.AddBox(mesh, x, lampHeight / 2f, z, 0.18f, lampHeight, 0.18f, dx, dz);
                foreach (var side in new[] { -1f, 1f })
                {
                    // Bras de 2,4 m vers chaque chaussée, légèrement plus bas que le haut du mât, et la tête de lampe au bout.
                    WorldGeometry.AddBox(mesh, x + rx * side * 1.2f, lampHeight - 0.3f, z + rz * side * 1.2f, 0.1f, 0.1f, 2.4f, rx, rz);
                    WorldGeometry.AddBox(mesh, x + rx * side * 2.4f, lampHeight - 0.45f, z + rz * side * 2.4f, 0.25f, 0.15f, 0.6f, rx, rz);
                }
            }
        }

        private Vector2Int Cell(float x, float z) =>
            new Vector2Int(Mathf.FloorToInt(x / chunkSize), Mathf.FloorToInt(z / chunkSize));

        private static MeshSet GetSet(Dictionary<Vector2Int, MeshSet> map, Vector2Int key)
        {
            if (!map.TryGetValue(key, out var m)) map[key] = m = new MeshSet();
            return m;
        }

        /// <summary>Sols à plat (chaussée, trottoirs, sol de marché) : aucune ombre portée utile, donc hors de la passe d'ombres.</summary>
        private static bool NoShadow(int slot) => false;

        /// <summary>Bas-côtés : troncs, poteaux, étals et feuillages projettent ; touffes d'herbe et décalques au sol, non.</summary>
        private static bool RoadsideShadow(int slot) => slot != (int)CitySlot.GrassCard && (slot < (int)CitySlot.Grime || slot > (int)CitySlot.Puddle);

        /// <summary>
        /// Un objet par bloc : un maillage à sous-maillages (un par matériau), statique. <paramref name="castsShadow"/> (par rang de
        /// matériau) sépare ce qui projette une ombre de ce qui n'en projette pas : le second maillage reste hors de la passe d'ombres
        /// (lot 13 : la passe d'ombres redessinait tout le monde fixe, sols et herbes compris).
        /// </summary>
        private void Emit(Transform root, string name, Dictionary<Vector2Int, MeshSet> chunks, bool collider, System.Func<int, bool> castsShadow = null, int layer = 0)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var materials = new List<Material>();
            var submeshes = new List<int[]>();
            foreach (var kv in chunks)
                foreach (var casting in new[] { true, false })
                {
                    verts.Clear();
                    uvs.Clear();
                    materials.Clear();
                    submeshes.Clear();
                    foreach (var slot in kv.Value.Slots)
                    {
                        var data = slot.Value;
                        if (data.Vertices.Count == 0) continue;
                        if ((castsShadow == null || castsShadow(slot.Key)) != casting) continue;
                        var offset = verts.Count;
                        for (var i = 0; i < data.Vertices.Count; i++)
                        {
                            var v = data.Vertices[i];
                            verts.Add(new Vector3(v.X, v.Y, v.Z));
                            var uv = data.Uvs[i];
                            uvs.Add(new Vector2(uv.U, uv.V));
                        }
                        var tris = new int[data.Triangles.Count];
                        for (var i = 0; i < tris.Length; i++) tris[i] = data.Triangles[i] + offset;
                        submeshes.Add(tris);
                        materials.Add(CityMaterials.Slot(slot.Key, Fallback((CitySlot)slot.Key)));
                    }
                    if (verts.Count == 0) continue;
                    var mesh = new Mesh
                    {
                        name = $"{name} {kv.Key.x},{kv.Key.y}",
                        indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                    };
                    mesh.SetVertices(verts);
                    mesh.SetUVs(0, uvs);
                    mesh.subMeshCount = submeshes.Count;
                    for (var i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
                    mesh.RecalculateNormals();
                    mesh.RecalculateTangents(); // cartes de normales
                    mesh.RecalculateBounds();

                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(group, false);
                    go.isStatic = true;
                    go.layer = layer;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = materials.ToArray();
                    if (!casting) renderer.shadowCastingMode = ShadowCastingMode.Off;
                    if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
                }
        }

        /// <summary>Matériau de secours (scène d'avant l'habillage) si celui de Resources/Art/Materials manque.</summary>
        private Material Fallback(CitySlot slot) => slot switch
        {
            CitySlot.RoadPaved => mainRoadMaterial != null ? mainRoadMaterial : roadMaterial,
            CitySlot.RoadDirt => roadMaterial,
            _ => buildingMaterial,
        };
    }
}
