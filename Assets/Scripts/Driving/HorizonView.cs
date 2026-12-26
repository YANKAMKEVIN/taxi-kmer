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
            view.Ring("Collines du fond", far * 0.97f, 3, 30f, 58f, new Color(0.4f, 0.54f, 0.62f), 2990, true);
            view.Ring("Collines du milieu", far * 0.88f, 2, 18f, 40f, new Color(0.24f, 0.4f, 0.33f), 2991, false);
            view.Ring("Collines proches", far * 0.78f, 1, 10f, 26f, new Color(0.15f, 0.31f, 0.19f), 2992, false);
            view.Silhouettes(far * 0.775f, 1, 10f, 26f);
            return view;
        }

        private void Ring(string name, float radius, int seed, float minH, float maxH, Color colour, int queue, bool mont)
        {
            var data = new MeshData();
            HorizonRidge.Build(data, radius, -20f, minH, maxH, 540, seed);
            if (mont) HorizonRidge.AddPeak(data, radius, 1.1f, 0.2f, maxH * 1.3f, -20f);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            var verts = new Vector3[data.Vertices.Count];
            var cols = new Color[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                var v = data.Vertices[i];
                verts[i] = new Vector3(v.X, v.Y, v.Z);
                // Pied plus sombre, crête à peine éclaircie ; touffes d'arbres : la teinte varie par paquets de colonnes.
                var k = Mathf.InverseLerp(-20f, maxH, v.Y);
                var clump = Hash(Mathf.FloorToInt(Mathf.Atan2(v.Z, v.X) * 120f)) * 0.2f - 0.1f;
                var baseCol = Color.Lerp(colour * 0.78f, Color.Lerp(colour, new Color(0.75f, 0.85f, 0.9f), 0.03f), k);
                cols[i] = (baseCol * (1f + clump)).linear; // couleurs de sommet lues telles quelles : on les passe en linéaire (sinon délavées)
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

        private static float Hash(int n)
        {
            unchecked { var h = (uint)(n * 374761393 + 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 1023u) / 1023f; }
        }

        /// <summary>Toits plats, antennes et pylônes qui se découpent sur la crête la plus proche (quartiers au loin).</summary>
        private void Silhouettes(float radius, int seed, float minH, float maxH)
        {
            var data = new MeshData();
            for (var i = 0; i < 90; i++)
            {
                var a = (i + Hash(i * 7) * 0.8f) / 90f * Mathf.PI * 2f;
                var baseH = HorizonRidge.Height(a, minH, maxH, seed) - 1.5f;
                var w = 6f + Hash(i * 13) * 10f;          // largeur (m)
                var h = 2.5f + Hash(i * 17) * 4.5f;            // hauteur de l'immeuble
                var da = w / radius;
                if (Hash(i * 5) < 0.3f) continue;          // des trous : pas un mur continu
                Box(data, radius * 0.985f, a, da, baseH, baseH + h);
                if (Hash(i * 31) < 0.4f) Box(data, radius * 0.985f, a + da * 0.3f, 0.7f / radius, baseH + h, baseH + h + 8f + Hash(i * 3) * 12f); // antenne
                else if (Hash(i * 31) < 0.7f) Box(data, radius * 0.985f, a + da * 0.2f, da * 0.45f, baseH + h, baseH + h + 3f); // cage d'escalier
            }
            var go = new GameObject("Toits et antennes");
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Toits et antennes", indexFormat = IndexFormat.UInt32 };
            var verts = new Vector3[data.Vertices.Count];
            var cols = new Color[verts.Length];
            for (var i = 0; i < verts.Length; i++) { var v = data.Vertices[i]; verts[i] = new Vector3(v.X, v.Y, v.Z); cols[i] = new Color(0.11f, 0.2f, 0.15f, 1f).linear; }
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = 2993 };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void Box(MeshData m, float radius, float angle, float width, float y0, float y1)
        {
            float a0 = angle, a1 = angle + width;
            Vec3 P(float a, float y) => new Vec3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
            var inward = new Vec3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
            var i0 = m.AddVertex(P(a0, y0), 0f, 0f); var i1 = m.AddVertex(P(a1, y0), 1f, 0f);
            var i2 = m.AddVertex(P(a1, y1), 1f, 1f); var i3 = m.AddVertex(P(a0, y1), 0f, 1f);
            m.AddTriangle(i0, i3, i2, inward);
            m.AddTriangle(i0, i2, i1, inward);
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            var p = _camera.transform.position;
            transform.position = new Vector3(p.x, 0f, p.z);
        }
    }
}
