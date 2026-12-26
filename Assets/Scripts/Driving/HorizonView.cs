using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Collines lointaines de Yaoundé : trois plans de <see cref="HorizonRidge"/> dont le vert bleuit avec la distance, un
    /// mont isolé (le Fébé) sur le plan du fond, et sur la crête la plus proche de petits toits à deux pans, des cages
    /// d'escalier et des antennes. Les couleurs de sommet portent des taches d'arbres (bruit lisse en angle et en hauteur,
    /// sans bandes verticales). Shader « Sprites/Default » (toujours inclus, sans brouillard) : la brume est dans les teintes,
    /// passées en linéaire. Les plans suivent la caméra en plan ; sans collision ni ombre.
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

        /// <summary>Bruit lisse dans [-1, 1] : produit de sinusoïdes à fréquences basses (au plus 4 colonnes par période).</summary>
        private static float Noise(float angle, float y)
        {
            return 0.5f * Mathf.Sin(angle * 140f + y * 0.35f) * Mathf.Sin(angle * 83f - y * 0.5f)
                + 0.3f * Mathf.Sin(angle * 37f + y * 0.15f) + 0.2f * Mathf.Sin(angle * 11f - y * 0.05f);
        }

        private void Ring(string name, float radius, int seed, float minH, float maxH, Color colour, int queue, bool mont)
        {
            var data = new MeshData();
            HorizonRidge.BuildGrid(data, radius, -20f, minH, maxH, 540, seed, 5);
            if (mont) HorizonRidge.AddPeak(data, radius, 1.1f, 0.2f, maxH * 1.3f, -20f, 8);
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            var verts = new Vector3[data.Vertices.Count];
            var cols = new Color[verts.Length];
            for (var i = 0; i < verts.Length; i++)
            {
                var v = data.Vertices[i];
                verts[i] = new Vector3(v.X, v.Y, v.Z);
                var k = Mathf.InverseLerp(-20f, maxH, v.Y);
                var a = Mathf.Atan2(v.Z, v.X);
                // Pied plus sombre, crête à peine éclaircie ; taches d'arbres : plus foncé/plus clair par paquets, en hauteur aussi.
                var baseCol = Color.Lerp(colour * 0.78f, Color.Lerp(colour, new Color(0.75f, 0.85f, 0.9f), 0.03f), k);
                var tone = 1f + 0.16f * Noise(a, v.Y);
                cols[i] = (baseCol * tone).linear;
                cols[i].a = 1f;
            }
            mesh.vertices = verts;
            mesh.colors = cols;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = queue };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static float Hash(int n)
        {
            unchecked { var h = (uint)(n * 374761393 + 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 1023u) / 1023f; }
        }

        /// <summary>Petits toits à deux pans, cages d'escalier et antennes sur la crête proche, groupés en quartiers.</summary>
        private void Silhouettes(float radius, int seed, float minH, float maxH)
        {
            var data = new MeshData();
            var cols = new System.Collections.Generic.List<Color>();
            for (var i = 0; i < 260; i++)
            {
                var cluster = Mathf.Sin(i * 0.19f) + Mathf.Sin(i * 0.071f + 1f); // quartiers : des paquets, des vides
                if (cluster < 0.15f || Hash(i * 5) < 0.2f) continue;
                var a = i / 260f * Mathf.PI * 2f;
                var baseH = HorizonRidge.Height(a, minH, maxH, seed) - 1.2f;
                var w = 4f + Hash(i * 13) * 7f;
                var h = 2f + Hash(i * 17) * 3.5f;
                var da = w / radius;
                var shade = 0.8f + Hash(i * 29) * 0.5f;
                var wall = new Color(0.17f, 0.26f, 0.2f) * shade;
                var roof = Hash(i * 3) < 0.5f ? new Color(0.3f, 0.2f, 0.16f) * shade : new Color(0.24f, 0.27f, 0.3f) * shade; // tôle rouillée ou grise
                Box(data, cols, radius * 0.985f, a, da, baseH, baseH + h, wall);
                Gable(data, cols, radius * 0.985f, a, da, baseH + h, 0.9f + Hash(i * 7) * 1.2f, roof);
                var r = Hash(i * 31);
                if (r < 0.18f) Box(data, cols, radius * 0.985f, a + da * 0.5f, 0.35f / radius, baseH + h + 1f, baseH + h + 7f + Hash(i * 3) * 8f, wall * 0.8f); // antenne
                else if (r < 0.3f) Box(data, cols, radius * 0.985f, a + da * 0.2f, da * 0.35f, baseH + h, baseH + h + 1.6f, wall); // cage d'escalier
            }
            var go = new GameObject("Toits et antennes");
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Toits et antennes", indexFormat = IndexFormat.UInt32 };
            var verts = new Vector3[data.Vertices.Count];
            var colors = new Color[verts.Length];
            for (var i = 0; i < verts.Length; i++) { var v = data.Vertices[i]; verts[i] = new Vector3(v.X, v.Y, v.Z); colors[i] = cols[i].linear; colors[i].a = 1f; }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = data.Triangles.ToArray();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { renderQueue = 2993 };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Vec3 P(float radius, float a, float y) => new Vec3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);

        private static int V(MeshData m, System.Collections.Generic.List<Color> cols, Vec3 p, Color c) { cols.Add(c); return m.AddVertex(p, 0f, 0f); }

        private static void Box(MeshData m, System.Collections.Generic.List<Color> cols, float radius, float angle, float width, float y0, float y1, Color c)
        {
            var inward = new Vec3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
            var i0 = V(m, cols, P(radius, angle, y0), c * 0.85f); var i1 = V(m, cols, P(radius, angle + width, y0), c * 0.85f);
            var i2 = V(m, cols, P(radius, angle + width, y1), c); var i3 = V(m, cols, P(radius, angle, y1), c);
            m.AddTriangle(i0, i3, i2, inward);
            m.AddTriangle(i0, i2, i1, inward);
        }

        private static void Gable(MeshData m, System.Collections.Generic.List<Color> cols, float radius, float angle, float width, float y, float rise, Color c)
        {
            var inward = new Vec3(-Mathf.Cos(angle), 0f, -Mathf.Sin(angle));
            var i0 = V(m, cols, P(radius, angle - width * 0.06f, y), c); var i1 = V(m, cols, P(radius, angle + width * 1.06f, y), c);
            var i2 = V(m, cols, P(radius, angle + width * 0.5f, y + rise), c * 1.15f);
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
