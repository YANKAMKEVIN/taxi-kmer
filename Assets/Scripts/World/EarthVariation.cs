using UnityEngine;

namespace TaxiKmer.World
{
    /// <summary>
    /// Variation de la terre à grande échelle (lot « visible 9 ») : un seul grand décalque sous les routes, dont la texture
    /// tuilable (tools/art/earthvar.py) alterne zones plus claires et plus sombres par plaques de dizaines de mètres, sans
    /// bord net ni taches empilées. Une face, un matériau « TaxiKmer/Decal » (déjà inclus par les matériaux du monde).
    /// </summary>
    public static class EarthVariation
    {
        public const float TileMeters = 220f;
        public const float Y = 0.005f;

        public static GameObject Create(Transform parent, float minX, float minZ, float maxX, float maxZ)
        {
            var texture = Resources.Load<Texture2D>("Art/Textures/earthvar");
            var shader = Shader.Find("TaxiKmer/Decal");
            if (texture == null || shader == null) return null;
            texture.wrapMode = TextureWrapMode.Repeat;
            var material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2((maxX - minX) / TileMeters, (maxZ - minZ) / TileMeters));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Light", 0.8f);
            material.SetFloat("_OffF", 0f); // pas de décalage de profondeur : les routes (0,03 m) restent au-dessus, même au loin
            material.SetFloat("_OffU", 0f);
            var go = new GameObject("Variation de la terre");
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = "Variation de la terre" };
            mesh.vertices = new[] { new Vector3(minX, Y, minZ), new Vector3(maxX, Y, minZ), new Vector3(maxX, Y, maxZ), new Vector3(minX, Y, maxZ) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
