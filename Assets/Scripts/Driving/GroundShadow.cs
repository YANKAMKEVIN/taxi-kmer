using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Ombre de contact : un disque sombre et doux sous un véhicule ou une personne (matériau « Shadow », décalque sans ombre
    /// propre). Ancre l'objet au sol même quand l'ombre portée du soleil est loin ou absente. Origine des racines = au sol.
    /// </summary>
    public static class GroundShadow
    {
        private static Mesh _quad;

        /// <summary>Ajoute l'ombre sous <paramref name="root"/> : demi-largeur et demi-longueur en mètres.</summary>
        public static void Add(Transform root, float halfWidth, float halfLength, float y = 0.07f)
        {
            if (root.Find("Ombre de contact") != null) return;
            var material = Resources.Load<Material>("Art/Materials/Shadow");
            if (material == null) return;
            if (_quad == null)
            {
                _quad = new Mesh { name = "Ombre de contact" };
                _quad.SetVertices(new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) });
                _quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                _quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
                _quad.RecalculateNormals();
            }
            var go = new GameObject("Ombre de contact");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.transform.localScale = new Vector3(halfWidth, 1f, halfLength);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
