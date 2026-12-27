using System.Collections.Generic;
using TaxiKmer.Core.Traffic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Affichage du trafic et des piétons (jalon 2) : blocs provisoires (voitures de couleurs variées, taxis jaunes,
    /// mototaxis avec leur conducteur, piétons en silhouettes), placés chaque image d'après <see cref="CityLife"/>.
    /// Les objets sont réutilisés (réserve par type) ; les véhicules ont un collider cinématique pour que le taxi du
    /// joueur les heurte. Les piétons ont une zone de contact (déclencheur) : le taxi qui les touche les renverse
    /// (voir <see cref="TaxiHitDetector"/> et la règle de Kevin dans Core/Incidents). Chaque véhicule porte un
    /// <see cref="TrafficVehicleMarker"/> : un choc avec le taxi devient un accrochage (jalon 6, Core/Road/TrafficCrash).
    /// </summary>
    public sealed class TrafficView : MonoBehaviour
    {
        /// <summary>Matériau blanc de base ; une copie par couleur est créée et gardée (compatible avec le SRP Batcher).</summary>
        public Material baseMaterial;

        public CityLife City { get; set; }

        private readonly Dictionary<int, Body> _vehicles = new Dictionary<int, Body>();
        private readonly Dictionary<int, Body> _people = new Dictionary<int, Body>();
        private readonly Dictionary<VehicleKind, Stack<Body>> _freeVehicles = new Dictionary<VehicleKind, Stack<Body>>();
        private readonly Stack<Body> _freePeople = new Stack<Body>();
        private readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<LightHead> _lights = new List<LightHead>();
        private int _decorated;
        private static readonly Color PlateOrange = new Color(0.95f, 0.52f, 0.08f);
        private static readonly Color Trim = new Color(0.12f, 0.12f, 0.13f);
        private static readonly Color RoundelBlue = new Color(0.1f, 0.25f, 0.6f);
        private static readonly Color RoundelWhite = new Color(0.95f, 0.95f, 0.95f);
        private bool _lightsBuilt;

        /// <summary>Tête de feu tricolore : trois lampes, allumées selon la couleur pour l'axe.</summary>
        private sealed class LightHead
        {
            public int Id;
            public Renderer Red, Amber, Green;
            public LightColor? Shown;
        }

        private static readonly Color RedOn = new Color(1f, 0.08f, 0.05f);
        private static readonly Color AmberOn = new Color(1f, 0.65f, 0.05f);
        private static readonly Color GreenOn = new Color(0.1f, 1f, 0.3f);
        private static readonly Color LampOff = new Color(0.12f, 0.12f, 0.12f);

        private sealed class Body
        {
            public GameObject Root;
            public Renderer Paint;
            /// <summary>Rang de la peinture (et du bandeau de couleur, -1 s'il n'y en a pas) parmi les matériaux de la carrosserie.</summary>
            public int PaintIndex, StripeIndex = -1;
            /// <summary>Mototaxi : conducteur (rhabillé à la sortie de la réserve, puis fusionné en pose assise).</summary>
            public PersonParts Driver, PassengerParts;
            public int DriverLook;
            /// <summary>Rendu lointain (un seul maillage) ; null si le modèle ne s'y prête pas.</summary>
            public VehicleLod Lod;
            public VehicleKind Kind;
            /// <summary>Pivots de roue (berline modélisée) : tournent selon la vitesse.</summary>
            public List<Transform> Wheels;
            public float SpinDegrees;
            /// <summary>Mototaxi : passager assis derrière le conducteur (affiché s'il en a un).</summary>
            public GameObject Passenger;
            /// <summary>Piéton : silhouette habillée, jambes qui se balancent.</summary>
            public PersonParts Person;
        }

        private static readonly Color[] CarPaints =
        {
            new Color(0.92f, 0.92f, 0.9f), new Color(0.65f, 0.67f, 0.7f), new Color(0.1f, 0.1f, 0.11f),
            new Color(0.6f, 0.08f, 0.08f), new Color(0.12f, 0.22f, 0.45f), new Color(0.35f, 0.36f, 0.38f),
            new Color(0.75f, 0.72f, 0.62f), new Color(0.2f, 0.35f, 0.25f),
            new Color(0.55f, 0.4f, 0.22f), new Color(0.08f, 0.35f, 0.4f), new Color(0.45f, 0.1f, 0.2f),
            new Color(0.82f, 0.82f, 0.8f), new Color(0.3f, 0.3f, 0.45f),
        };

        private static readonly Color[] MotoPaints =
        {
            new Color(0.72f, 0.1f, 0.08f), new Color(0.08f, 0.08f, 0.09f), new Color(0.1f, 0.25f, 0.6f),
            new Color(0.1f, 0.45f, 0.2f), new Color(0.85f, 0.45f, 0.08f), new Color(0.75f, 0.75f, 0.72f),
        };

        private static readonly Color[] Stripes =
        {
            new Color(0.1f, 0.5f, 0.22f), new Color(0.12f, 0.3f, 0.7f), new Color(0.8f, 0.15f, 0.12f),
            new Color(0.9f, 0.55f, 0.08f), new Color(0.15f, 0.15f, 0.16f),
        };

        private static readonly Color[] Shirts =
        {
            new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.15f, 0.6f, 0.3f),
            new Color(0.95f, 0.6f, 0.1f), new Color(0.55f, 0.25f, 0.6f), new Color(0.9f, 0.9f, 0.85f),
            new Color(0.1f, 0.1f, 0.12f), new Color(0.0f, 0.55f, 0.6f), new Color(0.8f, 0.5f, 0.6f),
        };

        private static readonly Color TaxiYellow = new Color(0.98f, 0.78f, 0.05f);
        private static readonly Color Glass = new Color(0.08f, 0.1f, 0.12f);
        private static readonly Color Rubber = new Color(0.06f, 0.06f, 0.06f);
        private static readonly Color Skin = new Color(0.35f, 0.22f, 0.14f);

        private void LateUpdate()
        {
            if (City == null) return;
            if (!_lightsBuilt) BuildLights();
            SyncLights();
            SyncVehicles();
            SyncPeople();
            SyncCrowdLod();
        }

        // ---------- Feux tricolores ----------

        /// <summary>Un poteau par sens et par feu, à droite de la chaussée, à la ligne d'arrêt, tourné vers le trafic.</summary>
        private void BuildLights()
        {
            _lightsBuilt = true;
            var paths = City.Traffic.Paths;
            for (var p = 0; p < paths.Count; p++)
                foreach (var l in paths[p].Lights)
                {
                    var along = City.Traffic.StopLine(p, l) + 1f;
                    paths[p].Sample(along, 4.6f, out var x, out var z, out var dx, out var dz);
                    var root = new GameObject($"Feu {l.Id}");
                    root.transform.SetParent(transform, false);
                    root.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.LookRotation(new Vector3(-dx, 0f, -dz), Vector3.up));
                    Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), new Vector3(0.14f, 1.6f, 0.14f), new Color(0.2f, 0.2f, 0.2f));
                    Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 3.6f, 0f), new Vector3(0.4f, 1.15f, 0.3f), new Color(0.05f, 0.05f, 0.05f));
                    var head = new LightHead
                    {
                        Id = l.Id,
                        Red = Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 4.0f, 0.16f), Vector3.one * 0.26f, LampOff),
                        Amber = Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 3.6f, 0.16f), Vector3.one * 0.26f, LampOff),
                        Green = Part(root.transform, PrimitiveType.Sphere, new Vector3(0f, 3.2f, 0.16f), Vector3.one * 0.26f, LampOff),
                    };
                    foreach (var r in new[] { head.Red, head.Amber, head.Green })
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    _lights.Add(head);
                }
        }

        private void SyncLights()
        {
            foreach (var h in _lights)
            {
                var c = City.Traffic.LightFor(h.Id);
                if (h.Shown == c) continue;
                h.Shown = c;
                h.Red.sharedMaterial = MaterialFor(c == LightColor.Red ? RedOn : LampOff);
                h.Amber.sharedMaterial = MaterialFor(c == LightColor.Amber ? AmberOn : LampOff);
                h.Green.sharedMaterial = MaterialFor(c == LightColor.Green ? GreenOn : LampOff);
            }
        }

        // ---------- Véhicules ----------

        private void SyncVehicles()
        {
            _seen.Clear();
            var cam = Camera.main;
            var hasCam = cam != null;
            var camPos = hasCam ? cam.transform.position : Vector3.zero;
            foreach (var v in City.Traffic.Vehicles)
            {
                _seen.Add(v.Id);
                if (!_vehicles.TryGetValue(v.Id, out var body))
                {
                    body = TakeVehicle(v.Kind);
                    _vehicles[v.Id] = body;
                    body.Root.GetComponent<TrafficVehicleMarker>().Id = v.Id;
                    var paint = v.Kind == VehicleKind.Taxi ? Jitter(TaxiYellow, v.Id)
                        : v.Kind == VehicleKind.Moto ? MotoPaints[v.Id % MotoPaints.Length]
                        : v.Kind == VehicleKind.Minibus ? new Color(0.9f, 0.9f, 0.88f)
                        : Jitter(CarPaints[v.Id % CarPaints.Length], v.Id);
                    if (body.Paint != null)
                    {
                        var mats = body.Paint.sharedMaterials;
                        var at = Mathf.Clamp(body.PaintIndex, 0, mats.Length - 1);
                        mats[at] = VehicleModels.Dirty(VehicleModels.Glossy(MaterialFor(paint), VehicleModels.PaintSmoothness, VehicleModels.PaintMetallic), v.Id);
                        if (body.StripeIndex >= 0) mats[body.StripeIndex] = MaterialFor(Stripes[v.Id % Stripes.Length]);
                        body.Paint.sharedMaterials = mats;
                    }
                    body.Lod?.SyncMaterials();
                    if (body.Driver != null) DressSeated(body.Driver, body.DriverLook, Shirts[v.Id % Shirts.Length]); // le haut change avec le véhicule
                }
                if (body.Passenger != null && body.Passenger.activeSelf != v.Passengers > 0) body.Passenger.SetActive(v.Passengers > 0);
                var far = false;
                if (body.Driver != null && hasCam)
                {
                    float rx = v.X - camPos.x, rz = v.Z - camPos.z;
                    var rsq = ForcedLod.HasValue ? 0f : rx * rx + rz * rz;
                    PeopleMeshes.SetDistance(body.Driver, rsq);
                    if (body.PassengerParts != null) PeopleMeshes.SetDistance(body.PassengerParts, rsq);
                }
                if (body.Lod != null && hasCam)
                {
                    float ddx = v.X - camPos.x, ddz = v.Z - camPos.z;
                    if (ForcedLod.HasValue) { body.Lod.SetFar(ForcedLod.Value); if (body.Lod.Distant) body.Lod.SetDistant(false); } else body.Lod.SetDistance(ddx * ddx + ddz * ddz);
                    far = body.Lod.Far;
                }
                if (!far && body.Wheels != null && body.Wheels.Count > 0) // roues lointaines : fondues dans le rendu unique, elles ne tournent plus
                {
                    body.SpinDegrees = Mathf.Repeat(body.SpinDegrees + v.Speed * Time.deltaTime / VehicleModels.WheelRadius * Mathf.Rad2Deg, 360f);
                    var spin = Quaternion.Euler(body.SpinDegrees, 0f, 0f);
                    foreach (var hub in body.Wheels) hub.localRotation = spin;
                }
                var dir = new Vector3(v.DirX, 0f, v.DirZ);
                body.Root.transform.SetPositionAndRotation(new Vector3(v.X, 0f, v.Z),
                    dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir, Vector3.up) : body.Root.transform.rotation);
            }
            _gone.Clear();
            foreach (var kv in _vehicles) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var id in _gone)
            {
                var body = _vehicles[id];
                _vehicles.Remove(id);
                body.Root.SetActive(false);
                Free(body.Kind).Push(body);
            }
        }

        private Stack<Body> Free(VehicleKind kind)
        {
            if (!_freeVehicles.TryGetValue(kind, out var stack)) _freeVehicles[kind] = stack = new Stack<Body>();
            return stack;
        }

        private Body TakeVehicle(VehicleKind kind)
        {
            var free = Free(kind);
            if (free.Count > 0)
            {
                var b = free.Pop();
                b.Root.SetActive(true);
                return b;
            }
            return kind == VehicleKind.Moto ? BuildMoto() : kind == VehicleKind.Minibus ? BuildMinibus() : BuildCar(kind);
        }

        /// <summary>Teinte légèrement différente d'un véhicule à l'autre (5 pas, pour ne pas multiplier les matériaux).</summary>
        private static Color Jitter(Color c, int id)
        {
            var step = (id * 7 % 5) - 2; // -2..2
            Color.RGBToHSV(c, out var h, out var sat, out var val);
            return Color.HSVToRGB(Mathf.Repeat(h + step * 0.006f, 1f), Mathf.Clamp01(sat * (1f - step * 0.04f)), Mathf.Clamp01(val * (1f + step * 0.035f)));
        }

        /// <summary>Matériau d'un modèle de véhicule (Blender) d'après son nom ; la peinture et le bandeau sont remplacés au spawn.</summary>
        private Material ModelMaterial(string n) => n switch
        {
            "Paint" => VehicleModels.Glossy(MaterialFor(Color.white), VehicleModels.PaintSmoothness, VehicleModels.PaintMetallic),
            "Stripe" => MaterialFor(Stripes[0]),
            "Glass" => VehicleModels.Glossy(MaterialFor(Glass), VehicleModels.GlassSmoothness, VehicleModels.GlassMetallic),
            "Trim" => MaterialFor(new Color(0.08f, 0.08f, 0.09f)),
            "Headlight" => MaterialFor(new Color(0.95f, 0.93f, 0.85f)),
            "Taillight" => MaterialFor(new Color(0.7f, 0.08f, 0.06f)),
            "Interior" => MaterialFor(VehicleModels.InteriorColor),
            "Rim" => MaterialFor(VehicleModels.RimColor),
            _ => MaterialFor(Rubber),
        };

        /// <summary>Véhicule d'un modèle Blender : carrosserie, roues qui tournent (pivots posés aux essieux), boîte de collision.</summary>
        private Body BuildModelled(VehicleAsset asset, string name, VehicleKind kind, (float x, float z)[] wheelPositions, float wheelRadius)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            var shape = new GameObject("Carrosserie");
            shape.transform.SetParent(root.transform, false);
            shape.AddComponent<MeshFilter>().sharedMesh = asset.Body;
            var paint = shape.AddComponent<MeshRenderer>();
            paint.sharedMaterials = VehicleModels.Resolve(asset.BodyMaterials, ModelMaterial);
            var wheelMaterials = VehicleModels.Resolve(asset.WheelMaterials, ModelMaterial);
            var wheels = new List<Transform>();
            foreach (var (x, z) in wheelPositions)
            {
                var hub = new GameObject("Roue").transform;
                hub.SetParent(root.transform, false);
                hub.localPosition = new Vector3(x, wheelRadius, z);
                var mesh = new GameObject("Roue 3D");
                mesh.transform.SetParent(hub, false);
                mesh.transform.localRotation = TaxiCar.WheelVisualRotation;
                mesh.AddComponent<MeshFilter>().sharedMesh = asset.Wheel(x < 0f);
                mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMaterials;
                wheels.Add(hub);
            }
            return new Body { Root = root, Paint = paint, Kind = kind, Wheels = wheels, PaintIndex = Mathf.Max(0, asset.IndexOf("Paint")), StripeIndex = asset.IndexOf("Stripe") };
        }

        /// <summary>Rendu lointain du véhicule (carrosserie + roues + décor en un seul maillage), partagé par type.</summary>
        private void AttachLod(Body body, string key, string[] bodyMaterialNames, MeshRenderer decor)
        {
            TaxiKmer.World.RenderOrder.ApplyUnder(body.Root); // matériaux du modèle : file de rendu de leur variante
            body.Lod = VehicleLod.Attach(body.Root.transform, key, body.Paint as MeshRenderer, bodyMaterialNames, body.Wheels, decor, _materialFor ??= MaterialFor);
        }

        private const string MinibusPath = "Models/Vehicles/minibus", MotoPath = "Models/Vehicles/moto";

        /// <summary>Minibus (« clando ») : fourgon blanc à bandeau de couleur, vitres teintées, galerie de toit. Origine au sol, avant = +z.</summary>
        private Body BuildMinibus()
        {
            var asset = VehicleAsset.Get(MinibusPath);
            if (!asset.Available) return BuildCar(VehicleKind.Car);
            var body = BuildModelled(asset, "Minibus", VehicleKind.Minibus,
                new[] { (-0.81f, 1.55f), (0.81f, 1.55f), (-0.81f, -1.7f), (0.81f, -1.7f) }, 0.34f);
            var decor = Decorate(body.Root.transform, 5.32f, 1.9f, false, _decorated++);
            AttachLod(body, "minibus", asset.BodyMaterials, decor);
            AddKinematicBox(body.Root, new Vector3(0f, 1.1f, 0f), new Vector3(1.9f, 2.0f, 5.3f));
            GroundShadow.Add(body.Root.transform, 1.3f, 3.3f);
            return body;
        }

        /// <summary>Berline en blocs : caisse peinte, habitacle vitré, bas de caisse et roues sombres. Origine au sol, avant = +z.</summary>
        private Body BuildCar(VehicleKind kind)
        {
            var root = new GameObject(kind == VehicleKind.Taxi ? "Taxi concurrent" : "Voiture");
            root.transform.SetParent(transform, false);
            var shape = new GameObject("Carrosserie");
            shape.transform.SetParent(root.transform, false);
            var wheels = new List<Transform>();
            MeshRenderer paint;
            if (VehicleModels.Available)
            {
                // Vrai modèle 3D de berline (Blender) : carrosserie, habitacle, roues séparées qui tournent avec la vitesse.
                Material Pick(string n) => ModelMaterial(n);
                shape.AddComponent<MeshFilter>().sharedMesh = VehicleModels.Body;
                paint = shape.AddComponent<MeshRenderer>();
                paint.sharedMaterials = VehicleModels.Resolve(VehicleModels.BodyMaterialNames, Pick);
                var wheelMaterials = VehicleModels.Resolve(VehicleModels.WheelMaterialNames, Pick);
                foreach (var front in new[] { 1f, -1f })
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var hub = new GameObject("Roue").transform; // pivote autour de l'axe (x) selon la distance parcourue
                        hub.SetParent(root.transform, false);
                        hub.localPosition = new Vector3(side * 0.74f, VehicleModels.WheelRadius, front > 0 ? 1.35f : -1.25f);
                        var mesh = new GameObject("Roue 3D");
                        mesh.transform.SetParent(hub, false);
                        mesh.transform.localRotation = TaxiCar.WheelVisualRotation; // maillage dont l'axe est y
                        mesh.AddComponent<MeshFilter>().sharedMesh = VehicleModels.Wheel(side < 0);
                        mesh.AddComponent<MeshRenderer>().sharedMaterials = wheelMaterials;
                        wheels.Add(hub);
                    }
            }
            else
            {
                shape.AddComponent<MeshFilter>().sharedMesh = VehicleMeshes.TrafficSedan;
                paint = shape.AddComponent<MeshRenderer>();
                paint.sharedMaterials = new[]
                {
                    MaterialFor(Color.white), MaterialFor(Glass), MaterialFor(new Color(0.08f, 0.08f, 0.09f)),
                    MaterialFor(new Color(0.95f, 0.93f, 0.85f)), MaterialFor(new Color(0.7f, 0.08f, 0.06f)), MaterialFor(Rubber),
                };
            }
            // Taxis de Yaoundé (photos de référence) : pas d'enseigne sur le toit, mais baguette sombre et pastille numérotée.
            var decor = Decorate(root.transform, VehicleModels.Available ? 4.5f : 4.3f, 1.74f, kind == VehicleKind.Taxi, _decorated++);
            AddKinematicBox(root, new Vector3(0f, 0.75f, 0f), new Vector3(1.74f, 1.3f, 4.3f));
            GroundShadow.Add(root.transform, 1.15f, 2.75f);
            var car = new Body { Root = root, Paint = paint, Kind = kind, Wheels = wheels, PaintIndex = VehicleModels.Available ? Mathf.Max(0, System.Array.IndexOf(VehicleModels.BodyMaterialNames, "Paint")) : 0 };
            if (VehicleModels.Available) AttachLod(car, kind == VehicleKind.Taxi ? "taxi" : "voiture", VehicleModels.BodyMaterialNames, decor);
            return car;
        }

        /// <summary>Mototaxi : moto sombre, conducteur assis (chemise de couleur). Origine au sol, avant = +z.</summary>
        private Body BuildMoto()
        {
            var asset = VehicleAsset.Get(MotoPath);
            Body moto = null;
            GameObject root;
            if (asset.Available)
            {
                moto = BuildModelled(asset, "Mototaxi", VehicleKind.Moto, new[] { (0f, 0.64f), (0f, -0.64f) }, 0.3f);
                root = moto.Root;
                AttachLod(moto, "moto", asset.BodyMaterials, null);
                GroundShadow.Add(root.transform, 0.75f, 1.7f);
            }
            else
            {
                root = new GameObject("Mototaxi");
                root.transform.SetParent(transform, false);
                GroundShadow.Add(root.transform, 0.6f, 1.2f);
                Part(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.32f, 0.45f, 1.7f), new Color(0.15f, 0.15f, 0.17f));
                foreach (var z in new[] { -0.65f, 0.65f })
                {
                    var wheel = Part(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.32f, z), new Vector3(0.64f, 0.06f, 0.64f), Rubber);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }
            }
            // Conducteur et passager assis : silhouettes habillées, jambes repliées vers l'avant.
            var driver = Seated(root.transform, "Conducteur", asset.Available ? -0.2f : -0.05f, _decorated++);
            var passengerParts = Seated(root.transform, "Passager", asset.Available ? -0.62f : -0.55f, _decorated++);
            var passenger = passengerParts.Root;
            passenger.SetActive(false);
            AddKinematicBox(root, new Vector3(0f, 0.8f, 0f), new Vector3(0.6f, 1.6f, 2f));
            moto ??= new Body { Root = root, Kind = VehicleKind.Moto };
            moto.Driver = driver; moto.DriverLook = _decorated - 2; moto.Passenger = passenger; moto.PassengerParts = passengerParts;
            return moto;
        }

        /// <summary>Personne assise sur la moto : bassin sur la selle, jambes à l'horizontale vers l'avant.</summary>
        private PersonParts Seated(Transform parent, string name, float z, int look)
        {
            var p = PeopleMeshes.Build(parent, name);
            p.Root.transform.localPosition = new Vector3(0f, (VehicleAsset.Get(MotoPath).Available ? 0.93f : 0.85f) - Core.World.PersonBuilder.HipHeight, z);
            DressSeated(p, look, Shirts[look % Shirts.Length]);
            _riders.Add(p);
            return p;
        }

        /// <summary>
        /// Habille une personne assise sur la moto, la met en pose (jambes repliées) puis la fusionne en un seul maillage : elle ne
        /// bouge jamais, donc la fusion vaut à toute distance (9 rendus → 1, même géométrie, mêmes couleurs).
        /// </summary>
        private void DressSeated(PersonParts p, int look, Color shirt)
        {
            PeopleMeshes.Dress(p, 1, look * 3 + 1, shirt, _materialFor ??= MaterialFor); // pas de pagne sur la moto
            var modelled = VehicleAsset.Get(MotoPath).Available;
            p.LegL.localRotation = p.LegR.localRotation = Quaternion.Euler(modelled ? -50f : -75f, 0f, 0f);
            if (p.ShinL != null && p.ShinL.gameObject.activeSelf) p.ShinL.localRotation = p.ShinR.localRotation = Quaternion.Euler(70f, 0f, 0f); // genoux pliés sur la selle
            p.PoseKey = modelled ? "assis" : "assis-blocs";
            PeopleMeshes.SetFar(p, true, _materialFor ??= MaterialFor);
        }

        private static void AddKinematicBox(GameObject root, Vector3 center, Vector3 size)
        {
            root.AddComponent<TrafficVehicleMarker>(); // le taxi qui le heurte sait lequel (accrochages, jalon 6)
            var col = root.AddComponent<BoxCollider>();
            col.center = center;
            col.size = size;
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.None;
        }

        /// <summary>
        /// Détails d'après les photos de référence (taxis de Yaoundé, CC BY-SA, docs/references/photos/Lot07) : plaques
        /// orange devant et derrière pour toutes les voitures ; pour un taxi, baguette sombre sur les flancs et pastille
        /// bleu et blanc (son numéro) sur les portières avant. Origine du véhicule au sol, avant = +z.
        /// </summary>
        public MeshRenderer Decorate(Transform root0, float length, float width, bool taxi, int seed)
        {
            // Toutes les pièces sous un même objet « Décor », fusionnées à la fin en un seul maillage (un seul rendu par véhicule).
            var root = new GameObject("Décor").transform;
            root.SetParent(root0, false);
            var key = $"{length:0.00}|{width:0.00}|{(taxi ? 1 : 0)}";
            foreach (var end in new[] { -1f, 1f })
                Part(root, PrimitiveType.Cube, new Vector3(0f, 0.52f, end * (length / 2f + 0.1f)), new Vector3(0.36f, 0.11f, 0.02f), PlateOrange) // sur le pare-chocs
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!taxi) return VehicleLod.MergeDecor(root, key, _materialFor ??= MaterialFor);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (width / 2f + 0.006f);
                Part(root, PrimitiveType.Cube, new Vector3(x, 0.62f, -0.1f), new Vector3(0.012f, 0.05f, length * 0.78f), Trim)
                    .shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Pastille : disque bleu, cœur blanc (un cylindre aplati, tourné vers le côté).
                var outer = Part(root, PrimitiveType.Cylinder, new Vector3(x + side * 0.004f, 0.86f, 0.45f), new Vector3(0.3f, 0.004f, 0.3f), RoundelBlue);
                outer.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                outer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var inner = Part(root, PrimitiveType.Cylinder, new Vector3(x + side * 0.009f, 0.86f, 0.45f), new Vector3(0.2f, 0.004f, 0.2f), RoundelWhite);
                inner.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                inner.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return VehicleLod.MergeDecor(root, key, _materialFor ??= MaterialFor);
        }

        // ---------- Foule des marchés et carrefours ----------

        /// <summary>Personnes debout (clients, badauds en groupes), immobiles : posées une fois, regardant leur point d'intérêt.</summary>
        public void AddCrowd(IReadOnlyList<Core.World.CrowdSpot> spots)
        {
            var root = new GameObject("Foule").transform;
            root.SetParent(transform, false);
            foreach (var s in spots)
            {
                var person = PeopleMeshes.Build(root, "Passant");
                var corpulence = s.Look % 7 < 2 ? 0 : s.Look % 7 > 4 ? 2 : 1;
                PeopleMeshes.Dress(person, corpulence, s.Look, Shirts[s.Look % Shirts.Length], _materialFor ??= MaterialFor);
                var face = new Vector3(s.FaceX, 0f, s.FaceZ);
                person.Root.transform.SetPositionAndRotation(new Vector3(s.X, 0f, s.Z),
                    face.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(face, Vector3.up) : Quaternion.identity);
                GroundShadow.Add(person.Root.transform, 0.5f, 0.5f);
                PeopleMeshes.SetFar(person, true, _materialFor ??= MaterialFor); // immobile : un seul maillage fusionné dès le départ
                _crowd.Add(person);
            }
        }

        private readonly List<PersonParts> _crowd = new List<PersonParts>();
        private readonly List<PersonParts> _riders = new List<PersonParts>();

        /// <summary>
        /// Mise au point et planches de comparaison : force toutes les fusions (vrai) ou toutes les pièces détaillées (faux), quelle que
        /// soit la distance ; null = comportement du jeu.
        /// </summary>
        public bool? ForcedLod
        {
            get => _forcedLod;
            set
            {
                _forcedLod = value;
                // Foule et passagers de moto : fusionnés en permanence dans le jeu.
                foreach (var p in _crowd) { PeopleMeshes.SetDistance(p, 0f); PeopleMeshes.SetFar(p, value ?? true, _materialFor ??= MaterialFor); }
                foreach (var p in _riders) PeopleMeshes.SetFar(p, value ?? true, _materialFor ??= MaterialFor);
            }
        }
        private bool? _forcedLod;
        private int _lodTick;

        /// <summary>Foule immobile : le disque d'ombre des silhouettes lointaines n'est plus dessiné (revérifié toutes les 20 images).</summary>
        private void SyncCrowdLod()
        {
            if (_crowd.Count == 0 || ++_lodTick % 20 != 0) return;
            var cam = Camera.main;
            if (cam == null) return;
            var camPos = cam.transform.position;
            var shadowSqr = PeopleMeshes.ShadowMeters * PeopleMeshes.ShadowMeters;
            foreach (var person in _crowd)
            {
                var d = person.Root.transform.position - camPos; d.y = 0f;
                PeopleMeshes.SetShadowFar(person, d.sqrMagnitude > shadowSqr);
                PeopleMeshes.SetDistance(person, ForcedLod.HasValue ? 0f : d.sqrMagnitude);
            }
        }

        // ---------- Piétons ----------

        private void SyncPeople()
        {
            _seen.Clear();
            var cam = Camera.main;
            var camPos = cam != null ? cam.transform.position : Vector3.zero;
            var farSqr = PeopleMeshes.FarMeters * PeopleMeshes.FarMeters;
            var shadowSqr = PeopleMeshes.ShadowMeters * PeopleMeshes.ShadowMeters;
            foreach (var p in City.Pedestrians.People)
            {
                _seen.Add(p.Id);
                if (!_people.TryGetValue(p.Id, out var body))
                {
                    body = TakePerson();
                    _people[p.Id] = body;
                    body.Root.GetComponent<PedestrianMarker>().Id = p.Id;
                    var corpulence = p.Look % 7 < 2 ? 0 : p.Look % 7 > 4 ? 2 : 1;
                    PeopleMeshes.Dress(body.Person, corpulence, p.Look, Shirts[p.Look % Shirts.Length], _materialFor ??= MaterialFor);
                    body.Root.transform.position = new Vector3(p.X, 0f, p.Z);
                }
                var face = new Vector3(p.FaceX, 0f, p.FaceZ);
                var at = new Vector3(p.X, 0f, p.Z);
                var dsq = (at - camPos).sqrMagnitude;
                PeopleMeshes.SetFar(body.Person, ForcedLod ?? (cam != null && dsq > farSqr), _materialFor ??= MaterialFor);
                PeopleMeshes.SetShadowFar(body.Person, cam != null && dsq > shadowSqr);
                if (cam != null) PeopleMeshes.SetDistance(body.Person, ForcedLod.HasValue ? 0f : dsq);
                PeopleMeshes.Walk(body.Person, (at - body.Root.transform.position).magnitude, p.Speed);
                body.Root.transform.SetPositionAndRotation(at,
                    face.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(face, Vector3.up) : body.Root.transform.rotation);
            }
            _gone.Clear();
            foreach (var kv in _people) if (!_seen.Contains(kv.Key)) _gone.Add(kv.Key);
            foreach (var id in _gone)
            {
                var body = _people[id];
                _people.Remove(id);
                body.Root.SetActive(false);
                _freePeople.Push(body);
            }
        }

        private Body TakePerson()
        {
            if (_freePeople.Count > 0)
            {
                var b = _freePeople.Pop();
                b.Root.SetActive(true);
                return b;
            }
            var root = new GameObject("Piéton");
            root.transform.SetParent(transform, false);
            root.AddComponent<PedestrianMarker>();
            var contact = root.AddComponent<CapsuleCollider>();
            contact.isTrigger = true;
            contact.center = new Vector3(0f, 0.9f, 0f);
            contact.radius = 0.3f;
            contact.height = 1.8f;
            var person = PeopleMeshes.Build(root.transform, "Silhouette");
            GroundShadow.Add(root.transform, 0.55f, 0.55f);
            return new Body { Root = root, Person = person };
        }

        // ---------- Outils ----------

        private Renderer Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = MaterialFor(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        private System.Func<Color, Material> _materialFor;

        /// <summary>Matériau de cette couleur (partagé, créé à la demande) : aussi pour les clients de la scène.</summary>
        public Material Paint(Color color) => MaterialFor(color);

        private Material MaterialFor(Color color)
        {
            if (_materials.TryGetValue(color, out var m)) return m;
            if (baseMaterial == null) return null;
            m = new Material(baseMaterial) { name = $"Trafic {ColorUtility.ToHtmlStringRGB(color)}" };
            m.SetColor("_BaseColor", color);
            _materials[color] = m;
            return TaxiKmer.World.RenderOrder.Apply(m);
        }

        private void OnDestroy()
        {
            foreach (var m in _materials.Values) Destroy(m);
            _materials.Clear();
        }
    }
}
