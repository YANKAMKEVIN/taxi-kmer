using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Pièce en primitive Unity (cube, cylindre…) sans collider, teintée par un bloc de propriétés : silhouettes,
    /// anneaux, stations et postes de contrôle provisoires.
    /// </summary>
    public static class PropParts
    {
        public static GameObject Make(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color,
            Material material, MaterialPropertyBlock block)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (material != null) r.sharedMaterial = material;
            block.SetColor("_BaseColor", color);
            r.SetPropertyBlock(block);
            return go;
        }
    }
}
