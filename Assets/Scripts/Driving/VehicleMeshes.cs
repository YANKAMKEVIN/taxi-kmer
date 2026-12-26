using System.Collections.Generic;
using TaxiKmer.Core.World;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Maillages des véhicules (Core/World/CarBodyBuilder), construits une fois et partagés : carrosserie de berline pour le
    /// taxi du joueur (ses roues tournent à part) et berline avec roues pour le trafic. Sous-maillages dans l'ordre
    /// peinture, vitres, garnitures, phares, feux (, pneus).
    /// </summary>
    public static class VehicleMeshes
    {
        private static Mesh s_body, s_traffic;

        public static Mesh PlayerBody => s_body != null ? s_body : s_body = ToMesh("Carrosserie de berline", CarBodyBuilder.Sedan(), 5);
        public static Mesh TrafficSedan => s_traffic != null ? s_traffic : s_traffic = ToMesh("Berline du trafic", CarBodyBuilder.Sedan(4.3f, 1.74f, true), 6);

        public static Mesh ToMesh(string name, MeshSet set, int slots)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var mesh = new Mesh { name = name, subMeshCount = slots };
            var tris = new List<int[]>();
            for (var s = 0; s < slots; s++)
            {
                var data = set.Get(s);
                var offset = verts.Count;
                for (var i = 0; i < data.Vertices.Count; i++)
                {
                    var v = data.Vertices[i];
                    verts.Add(new Vector3(v.X, v.Y, v.Z));
                    uvs.Add(new Vector2(data.Uvs[i].U, data.Uvs[i].V));
                }
                var t = new int[data.Triangles.Count];
                for (var i = 0; i < t.Length; i++) t[i] = data.Triangles[i] + offset;
                tris.Add(t);
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            for (var s = 0; s < slots; s++) mesh.SetTriangles(tris[s], s);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>
        /// Habille le taxi du joueur (construit en blocs par TaxiFactory) : les blocs de caisse sont cachés et remplacés par
        /// la carrosserie, avec leurs propres matériaux (peinture jaune, vitres, garnitures, phares, feux).
        /// </summary>
        public static void DressPlayerTaxi(Transform root)
        {
            if (root.Find("Carrosserie") != null) return;
            Material Hide(string block)
            {
                Material m = null;
                foreach (Transform child in root)
                {
                    if (child.name != block) continue;
                    var r = child.GetComponent<MeshRenderer>();
                    if (r == null) continue;
                    m = r.sharedMaterial;
                    r.enabled = false;
                }
                return m;
            }
            var paint = Hide("Caisse");
            Hide("Toit");
            var glass = Hide("Vitres");
            var trim = Hide("Pare-chocs avant");
            Hide("Pare-chocs arrière");
            var head = Hide("Phare");
            var tail = Hide("Feu arrière");
            if (paint == null) return; // pas un taxi de TaxiFactory
            var go = new GameObject("Carrosserie");
            go.transform.SetParent(root, false);
            GroundShadow.Add(root, 1.15f, 2.75f);
            if (VehicleModels.Available)
            {
                // Vrai modèle 3D (Blender) : carrosserie complète avec habitacle, roues séparées qui tournent.
                Material Pick(string n) => n switch
                {
                    "Paint" => VehicleModels.Dirty(VehicleModels.Glossy(paint, VehicleModels.PaintSmoothness, VehicleModels.PaintMetallic), 2),
                    "Glass" => VehicleModels.Glossy(glass ?? paint, VehicleModels.GlassSmoothness, VehicleModels.GlassMetallic),
                    "Trim" => trim ?? paint,
                    "Headlight" => head ?? paint,
                    "Taillight" => tail ?? paint,
                    "Interior" => VehicleModels.Derived(paint, "Habitacle", VehicleModels.InteriorColor, 0.1f),
                    "Rim" => VehicleModels.Derived(paint, "Jante", VehicleModels.RimColor, 0.5f, 0.6f),
                    _ => VehicleModels.Derived(paint, "Gomme", new Color(0.04f, 0.04f, 0.04f), 0.05f),
                };
                go.AddComponent<MeshFilter>().sharedMesh = VehicleModels.Body;
                go.AddComponent<MeshRenderer>().sharedMaterials = VehicleModels.Resolve(VehicleModels.BodyMaterialNames, Pick);
                return;
            }
            go.AddComponent<MeshFilter>().sharedMesh = PlayerBody;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { paint, glass ?? paint, trim ?? paint, head ?? paint, tail ?? paint };
        }

        /// <summary>
        /// Roues du modèle 3D à la place des cylindres (à appeler une fois les roues déclarées, donc au démarrage) : des
        /// visuels sans échelle, auxquels <see cref="TaxiCar"/> donne la pose du WheelCollider (axe de roue = y du maillage).
        /// </summary>
        public static void DressPlayerWheels(TaxiCar car)
        {
            if (!VehicleModels.Available) return;
            var body = car.transform.Find("Carrosserie");
            var bodyRenderer = body != null ? body.GetComponent<MeshRenderer>() : null;
            if (bodyRenderer == null || bodyRenderer.sharedMaterials.Length == 0) return;
            var paint = bodyRenderer.sharedMaterials[0];
            Material Pick(string n) => n == "Rim" ? VehicleModels.Derived(paint, "Jante", VehicleModels.RimColor, 0.5f, 0.6f)
                : n == "Trim" ? VehicleModels.Derived(paint, "Boulon", new Color(0.08f, 0.08f, 0.09f), 0.3f, 0.3f)
                : VehicleModels.Derived(paint, "Gomme", new Color(0.04f, 0.04f, 0.04f), 0.05f);
            for (var i = 0; i < car.wheels.Length; i++)
            {
                var w = car.wheels[i];
                if (w.visual == null || w.visual.name.StartsWith("Roue 3D")) continue;
                var oldRenderer = w.visual.GetComponent<MeshRenderer>();
                if (oldRenderer != null) oldRenderer.enabled = false;
                var rig = new GameObject("Roue 3D " + (w.front ? "avant " : "arrière ") + (w.left ? "gauche" : "droite")).transform;
                rig.SetParent(car.transform, false);
                rig.position = w.visual.position;
                rig.gameObject.AddComponent<MeshFilter>().sharedMesh = VehicleModels.Wheel(w.left);
                rig.gameObject.AddComponent<MeshRenderer>().sharedMaterials = VehicleModels.Resolve(VehicleModels.WheelMaterialNames, Pick);
                w.visual = rig;
                car.wheels[i] = w;
            }
        }
    }
}