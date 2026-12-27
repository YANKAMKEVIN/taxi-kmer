using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// La rue vit (lot « visible 9 ») : fumée des grills du marché (une poignée d'émetteurs doux, en espace monde) et
    /// quelques oiseaux qui tournent haut dans le ciel. Tout est très léger et coupé au niveau Bas.
    /// </summary>
    public sealed class StreetLife : MonoBehaviour
    {
        private readonly List<ParticleSystem> _smokes = new List<ParticleSystem>();
        private readonly List<Transform> _birds = new List<Transform>();
        private readonly List<Transform[]> _wings = new List<Transform[]>();
        private Transform _camera;
        private Vector3 _center;
        private bool _low = true;
        private bool _snapped;

        public const int MaxGrills = 8;

        public static StreetLife Create(Transform parent, IReadOnlyList<Vector3> grills, Camera camera)
        {
            var go = new GameObject("La rue vit");
            go.transform.SetParent(parent, false);
            var life = go.AddComponent<StreetLife>();
            life._camera = camera != null ? camera.transform : null;
            if (life._camera != null) life._center = life._camera.position;
            var material = SoftParticles.Get();
            if (material != null && grills != null)
            {
                var step = Mathf.Max(1, Mathf.CeilToInt(grills.Count / (float)MaxGrills));
                for (var i = 0; i < grills.Count && life._smokes.Count < MaxGrills; i += step) life._smokes.Add(NewSmoke(go.transform, grills[i], material));
            }
            Debug.Log($"[TaxiKmer] La rue vit : {life._smokes.Count} fumées de grill, 7 oiseaux.");
            life.MakeBirds(7);
            return life;
        }

        /// <summary>Colonne de fumée grise qui s'élève des braises, s'élargit, dérive au vent et s'efface.</summary>
        private static ParticleSystem NewSmoke(Transform parent, Vector3 position, Material material)
        {
            var go = new GameObject("Fumée du grill");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
            main.startColor = new Color(0.86f, 0.86f, 0.88f, 0.75f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 60;
            main.cullingMode = ParticleSystemCullingMode.Automatic;
            var emission = ps.emission;
            emission.rateOverTime = 12f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // vers le haut
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 3.2f)));
            var drift = ps.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            drift.y = new ParticleSystem.MinMaxCurve(0f, 0f); // même mode (deux constantes) sur les trois axes, sinon Unity refuse
            drift.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.8f, 0.82f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            AddEmbers(go.transform, material);
            return ps;
        }

        /// <summary>Braises : une plaque orange vif sur le fût et quelques étincelles qui montent et s'éteignent.</summary>
        private static void AddEmbers(Transform smoke, Material material)
        {
            var glow = new GameObject("Braises");
            glow.transform.SetParent(smoke, false);
            glow.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            var mesh = new Mesh { name = "Braises" };
            mesh.vertices = new[] { new Vector3(-0.27f, 0f, -0.19f), new Vector3(0.27f, 0f, -0.19f), new Vector3(0.27f, 0f, 0.19f), new Vector3(-0.27f, 0f, 0.19f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            glow.AddComponent<MeshFilter>().sharedMesh = mesh;
            var gr = glow.AddComponent<MeshRenderer>();
            gr.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(1f, 0.38f, 0.06f) };
            gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gr.receiveShadows = false;
            var sparks = new GameObject("Étincelles");
            sparks.transform.SetParent(smoke, false);
            sparks.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            var ps = sparks.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
            main.startColor = new Color(1f, 0.55f, 0.12f, 1f);
            main.maxParticles = 20;
            var emission = ps.emission;
            emission.rateOverTime = 8f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.45f, 0.01f, 0.3f);
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.7f, 0.2f), 0f), new GradientColorKey(new Color(0.8f, 0.15f, 0.02f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var r = sparks.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

        /// <summary>
        /// Oiseaux en vol groupé : corps fin, deux ailes en V à deux segments (bras puis main) qui battent. Gris sombre, petits,
        /// loin et assez haut pour se lire comme une silhouette d'oiseau plutôt qu'un éclat.
        /// </summary>
        private void MakeBirds(int count)
        {
            var wingMesh = new Mesh { name = "Aile" };
            // Aile gauche à plat (+X = bout d'aile) : épaule, bord d'attaque coudé, pointe effilée vers l'arrière, bord de fuite.
            wingMesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0.16f), new Vector3(0f, 0f, -0.14f),          // 0, 1 : épaule (devant, derrière)
                new Vector3(0.55f, 0f, 0.12f), new Vector3(0.5f, 0f, -0.2f),      // 2, 3 : coude
                new Vector3(1.05f, 0f, -0.18f), new Vector3(0.95f, 0f, -0.3f),    // 4, 5 : pointe (effilée vers l'arrière)
            };
            wingMesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5, 1, 2, 0, 3, 2, 1, 3, 4, 2, 5, 4, 3 };
            wingMesh.RecalculateBounds();
            var bodyMesh = new Mesh { name = "Corps d'oiseau" };
            bodyMesh.vertices = new[] { new Vector3(0f, 0f, 0.38f), new Vector3(-0.07f, 0f, -0.05f), new Vector3(0.07f, 0f, -0.05f), new Vector3(0f, 0f, -0.34f), new Vector3(0f, 0.06f, 0.0f) };
            bodyMesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 4, 0, 4, 2, 4, 1, 3, 4, 3, 2, 1, 2, 0, 3, 2, 1 };
            bodyMesh.RecalculateBounds();
            // File propre aux oiseaux (après l'horizon, avant décalques et fumées) : ils ne s'entremêlent plus avec les particules.
            var material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.3f, 0.32f, 0.36f).linear, renderQueue = TaxiKmer.World.RenderOrder.Birds };
            for (var i = 0; i < count; i++)
            {
                var bird = new GameObject("Oiseau " + i).transform;
                bird.SetParent(transform, false);
                var body = new GameObject("Corps");
                body.transform.SetParent(bird, false);
                body.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                body.AddComponent<MeshRenderer>().sharedMaterial = material;
                var pair = new Transform[2];
                for (var side = 0; side < 2; side++)
                {
                    var wing = new GameObject(side == 0 ? "Aile gauche" : "Aile droite");
                    wing.transform.SetParent(bird, false);
                    wing.transform.localScale = new Vector3(side == 0 ? -1f : 1f, 1f, 1f);
                    wing.AddComponent<MeshFilter>().sharedMesh = wingMesh;
                    var mr = wing.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    pair[side] = wing.transform;
                }
                foreach (var mr in bird.GetComponentsInChildren<MeshRenderer>()) { mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; }
                bird.localScale = Vector3.one * (1.15f + (i % 3) * 0.12f);
                _birds.Add(bird);
                _wings.Add(pair);
            }
        }

        private void Update()
        {
            var quality = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "";
            var low = quality == "Bas";
            if (low != _low)
            {
                _low = low;
                foreach (var s in _smokes) if (s != null) s.gameObject.SetActive(!low);
                foreach (var b in _birds) b.gameObject.SetActive(!low);
            }
            if (low) return;
            if (_camera != null)
            {
                var target = new Vector3(_camera.position.x, 0f, _camera.position.z);
                _center = _snapped ? Vector3.Lerp(_center, target, 1.2f * Time.deltaTime) : target; // la volée suit le joueur
                _snapped = true;
            }
            var t = Time.time;
            var ahead = _camera != null ? Vector3.ProjectOnPlane(_camera.forward, Vector3.up).normalized : Vector3.forward;
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward;
            // La volée garde un cap lent autour d'un point devant le joueur (≈ 85 m, 22 m de haut), en formation lâche.
            var anchor = _center + ahead * 85f + Vector3.up * 24f;
            var turn = t * 0.07f;
            for (var i = 0; i < _birds.Count; i++)
            {
                var offset = new Vector3(Mathf.Cos(turn + i * 0.9f) * (9f + i * 1.8f), Mathf.Sin(t * 0.25f + i) * 1.4f + (i % 3) * 1.2f, Mathf.Sin(turn + i * 0.9f) * (6f + i * 1.4f));
                var p = anchor + offset;
                var tangent = new Vector3(-Mathf.Sin(turn + i * 0.9f), 0f, Mathf.Cos(turn + i * 0.9f));
                _birds[i].SetPositionAndRotation(p, Quaternion.LookRotation(tangent, Vector3.up));
                var glide = Mathf.Sin(t * 0.35f + i * 1.7f) > 0.55f ? 0.1f : 1f; // de temps en temps il plane
                var flap = Mathf.Sin(t * (4.2f + (i % 3) * 0.35f) + i * 0.6f) * 32f * glide;
                _wings[i][0].localRotation = Quaternion.Euler(0f, 0f, -(14f + flap)); // dièdre en V + battement
                _wings[i][1].localRotation = Quaternion.Euler(0f, 0f, 14f + flap);
            }
        }
    }
}
