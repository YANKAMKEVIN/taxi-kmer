using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Modèle de véhicule Blender (carrosserie « Body » + roues « Wheel_* »), œuvre du projet (tools/art/blender).
    /// Matériaux repérés par leur nom ; avant = +z, origine au sol. Chargé une fois et partagé.
    /// </summary>
    public sealed class VehicleAsset
    {
        private static readonly Dictionary<string, VehicleAsset> Cache = new Dictionary<string, VehicleAsset>();
        public Mesh Body;
        public string[] BodyMaterials = new string[0];
        public string[] WheelMaterials = new string[0];
        private Mesh _wheelA, _wheelB;

        public bool Available => Body != null;

        /// <summary>Roue dont le flanc décoré regarde vers l'extérieur du côté demandé (gauche = x négatif).</summary>
        public Mesh Wheel(bool left) => left ? (_wheelB ?? _wheelA) : (_wheelA ?? _wheelB);

        /// <summary>Rang du matériau de ce nom parmi ceux de la carrosserie, -1 s'il n'y est pas.</summary>
        public int IndexOf(string material) => System.Array.IndexOf(BodyMaterials, material);

        public static VehicleAsset Get(string path)
        {
            if (Cache.TryGetValue(path, out var a)) return a;
            a = new VehicleAsset();
            Cache[path] = a;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return a;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
                var names = new string[mats.Length];
                for (var i = 0; i < mats.Length; i++) names[i] = mats[i] != null ? mats[i].name : "";
                switch (mf.name)
                {
                    case "Body": a.Body = mf.sharedMesh; a.BodyMaterials = names; break;
                    case "Wheel_FL": case "Wheel_F": a._wheelA = mf.sharedMesh; a.WheelMaterials = names; break;
                    case "Wheel_FR": case "Wheel_R": a._wheelB = mf.sharedMesh; break;
                }
            }
            return a;
        }
    }
}
