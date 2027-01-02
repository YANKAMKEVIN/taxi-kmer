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
            // Grille 9 x 9 : l'alpha de sommet tombe à 0 sur le pourtour (fondu de 250 m) : pas de bord net, pas de dalle claire.
            const int n = 8;
            const float fadeM = 250f;
            var mesh = new Mesh { name = "Variation de la terre" };
            var verts = new Vector3[(n + 1) * (n + 1)];
            var uvs = new Vector2[verts.Length];
            var cols = new Color[verts.Length];
            var tris = new System.Collections.Generic.List<int>();
            for (var j = 0; j <= n; j++)
                for (var i = 0; i <= n; i++)
                {
                    var u = i / (float)n; var v = j / (float)n;
                    var x = Mathf.Lerp(minX, maxX, u); var z = Mathf.Lerp(minZ, maxZ, v);
                    var edge = Mathf.Min(Mathf.Min(x - minX, maxX - x), Mathf.Min(z - minZ, maxZ - z));
                    var k = j * (n + 1) + i;
                    verts[k] = new Vector3(x, Y, z); uvs[k] = new Vector2(u, v);
                    cols[k] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / fadeM)));
                    if (i < n && j < n) { tris.Add(k); tris.Add(k + n + 1); tris.Add(k + 1); tris.Add(k + 1); tris.Add(k + n + 1); tris.Add(k + n + 2); }
                }
            mesh.vertices = verts; mesh.uv = uvs; mesh.colors = cols; mesh.triangles = tris.ToArray();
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
