using UnityEngine;

namespace TaxiKmer.Rendering
{
    /// <summary>
    /// Dôme de nuages qui dérivent, centré sur la caméra et dimensionné sur sa distance d'affichage (matériau « Clouds »,
    /// shader TaxiKmer/Clouds). Créé par <see cref="DayLightView"/> ; version allégée au niveau Bas (shader).
    /// </summary>
    public sealed class CloudLayer : MonoBehaviour
    {
        private Camera _camera;
        private Mesh _mesh;

        public static CloudLayer Create(Transform parent)
        {
            var material = Resources.Load<Material>("Art/Materials/Clouds");
            if (material == null) return null;
            var go = new GameObject("Nuages");
            go.transform.SetParent(parent, false);
            var layer = go.AddComponent<CloudLayer>();
            layer._mesh = BuildDome();
            go.AddComponent<MeshFilter>().sharedMesh = layer._mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return layer;
        }

        /// <summary>Dôme plat : anneaux de rayon 0 → 1 (u = rayon), hauteur de 0,5 au zénith à 0,18 au bord.</summary>
        private static Mesh BuildDome()
        {
            const int rings = 6, segs = 24;
            var verts = new Vector3[1 + rings * segs];
            var uvs = new Vector2[verts.Length];
            verts[0] = new Vector3(0f, 0.35f, 0f);
            for (var r = 1; r <= rings; r++)
            {
                var t = r / (float)rings;
                for (var s = 0; s < segs; s++)
                {
                    var a = s * Mathf.PI * 2f / segs;
                    var i = 1 + (r - 1) * segs + s;
                    verts[i] = new Vector3(Mathf.Cos(a) * t, Mathf.Lerp(0.35f, 0.07f, Mathf.Pow(t, 0.7f)), Mathf.Sin(a) * t);
                    uvs[i] = new Vector2(t, 0f);
                }
            }
            var tris = new System.Collections.Generic.List<int>();
            for (var s = 0; s < segs; s++) { tris.Add(0); tris.Add(1 + (s + 1) % segs); tris.Add(1 + s); }
            for (var r = 1; r < rings; r++)
                for (var s = 0; s < segs; s++)
                {
                    int a = 1 + (r - 1) * segs + s, b = 1 + (r - 1) * segs + (s + 1) % segs, c = a + segs, d = b + segs;
                    tris.Add(a); tris.Add(b); tris.Add(d); tris.Add(a); tris.Add(d); tris.Add(c);
                }
            var mesh = new Mesh { name = "Dôme de nuages" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(4f, 2f, 4f));
            return mesh;
        }

        private void LateUpdate()
        {
            if (_camera == null || !_camera.isActiveAndEnabled) _camera = Camera.main;
            if (_camera == null) return;
            var far = Mathf.Clamp(_camera.farClipPlane * 0.85f, 200f, 1200f);
            transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, _camera.transform.position.z);
            transform.localScale = new Vector3(far, far, far);
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(4f, 2f, 4f));
        }
    }
}
