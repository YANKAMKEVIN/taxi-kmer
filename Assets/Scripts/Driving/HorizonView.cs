using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Collines lointaines (deux anneaux de <see cref="HorizonRidge"/>, le plus loin plus clair) qui suivent la caméra en
    /// plan : elles se fondent dans la brume (le brouillard du jeu les teinte). Sans collision, sans ombre.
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
            var far = camera != null ? Mathf.Max(200f, camera.farClipPlane) : 450f;
            view.Ring("Collines proches", far * 0.78f, 38f, 8f, 30f, 1, new Color(0.34f, 0.5f, 0.42f));
            view.Ring("Collines lointaines", far * 0.92f, 60f, 20f, 52f, 2, new Color(0.46f, 0.6f, 0.62f));
            return view;
        }

        private void Ring(string name, float radius, float baseY, float minH, float maxH, int seed, Color colour)
        {
            var data = new MeshData();
            HorizonRidge.Build(data, radius, -15f, minH, maxH, 96, seed);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name };
            var verts = new Vector3[data.Vertices.Count];
            for (var i = 0; i < verts.Length; i++) verts[i] = new Vector3(data.Vertices[i].X, data.Vertices[i].Y, data.Vertices[i].Z);
            mesh.vertices = verts;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var material = new Material(shader) { color = colour };
            material.SetColor("_BaseColor", colour);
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
