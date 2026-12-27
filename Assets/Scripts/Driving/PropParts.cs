using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Pièce en primitive Unity (cube, cylindre…) sans collider, teintée : silhouettes, anneaux, stations et postes de
    /// contrôle provisoires. La teinte passe par un matériau partagé par couleur, pas par un bloc de propriétés : un bloc
    /// sort l'objet des lots du pipeline (un changement de passe par pièce).
    /// </summary>
    public static class PropParts
    {
        private static readonly Dictionary<(int, Color32), Material> Tinted = new Dictionary<(int, Color32), Material>();

        public static GameObject Make(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color,
            Material material, MaterialPropertyBlock block)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Tint(material != null ? material : r.sharedMaterial, color);
            return go;
        }

        /// <summary>Matériau de cette teinte (créé une fois par couple matériau, couleur).</summary>
        public static Material Tint(Material source, Color color)
        {
            if (source == null) return null;
            var key = (source.GetInstanceID(), (Color32)color);
            if (Tinted.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(source) { name = source.name + " teinté" };
            m.SetColor("_BaseColor", color);
            Tinted[key] = TaxiKmer.World.RenderOrder.Apply(m);
            return m;
        }
    }
}
