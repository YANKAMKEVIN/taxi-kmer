using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Collines lointaines de Yaoundé : trois plans de <see cref="HorizonRidge"/> dont le vert bleuit avec la distance, plus
    /// un mont isolé (le Fébé) sur le plan du fond. Le shader est « Sprites/Default » (toujours inclus, sans brouillard) :
    /// la brume est dans les teintes. Les plans suivent la caméra en plan ; sans collision ni ombre.
    /// </summary>
    public sealed class HorizonView : MonoBehaviour
    {
        private Camera _camera;

        public static HorizonView Create(Transform parent, Camera camera)
        {
            var go = new GameObject("Horizon");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<HorizonView>();
            view._camera = camera;
            var far = camera != null ? Mathf.Max(250f, camera.farClipPlane) : 450f;
            // Du plus loin au plus près : les teintes passent du bleu brumeux au vert sombre. Les cimes dépassent les toits.
            view.Ring("Collines du fond", far * 0.97f, 3, 60f, 120f, 3, new Color(0.62f, 0.73f, 0.82f), 2990, true);
            view.Ring("Collines du milieu", far * 0.88f, 2, 40f, 85f, 2, new Color(0.42f, 0.58f, 0.58f), 2991, false);
            view.Ring("Collines proches", far * 0.78f, 1, 24f, 52f, 1, new Color(0.24f, 0.42f, 0.3f), 2992, false);
            return view;
        }

        private void Ring(string name, float radius, int seed, float minH, float maxH, int unusedPlane, Color colour, int queue, bool mont)
        {
            var data = new MeshData();
            HorizonRidge.Build(data, radius, -20f, minH, maxH, 192, seed);
            if (mont) HorizonRidge.AddPeak(data, radius, 1.1f, 0.22f, maxH * 1.25f, -20f);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            var verts = new Vector3[data.Vertices.Count];
            var cols = new Color[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                var v = data.Vertices[i];
                verts[i] = new Vector3(v.X, v.Y, v.Z);
                // Le haut de chaque plan s'éclaircit un peu (brume légère près de la crête), le pied est plus foncé.
                var k = Mathf.InverseLerp(-20f, maxH, v.Y);
                cols[i] = Color.Lerp(colour * 0.82f, Color.Lerp(colour, new Color(0.8f, 0.86f, 0.92f), 0.22f), k);
                cols[i].a = 1f;
            }
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Sprites/Default")) { renderQueue = queue };
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            var p = _camera.transform.position;
            transform.position = new Vector3(p.x, 0f, p.z);
        }
    }
}
