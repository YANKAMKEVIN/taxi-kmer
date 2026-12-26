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
            Debug.Log($"[TaxiKmer] La rue vit : {life._smokes.Count} fumées de grill, 6 oiseaux.");
            life.MakeBirds(6);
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
            return ps;
        }

        private void MakeBirds(int count)
        {
            var mesh = new Mesh { name = "Aile" };
            mesh.vertices = new[] { new Vector3(0f, 0f, 0.35f), new Vector3(0f, 0f, -0.25f), new Vector3(1.1f, 0f, -0.05f) };
            mesh.triangles = new[] { 0, 1, 2, 2, 1, 0 };
            mesh.RecalculateBounds();
            var material = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.1f, 0.1f, 0.12f).linear };
            for (var i = 0; i < count; i++)
            {
                var bird = new GameObject("Oiseau " + i).transform;
                bird.SetParent(transform, false);
                var pair = new Transform[2];
                for (var s = 0; s < 2; s++)
                {
                    var wing = new GameObject(s == 0 ? "Aile gauche" : "Aile droite");
                    wing.transform.SetParent(bird, false);
                    wing.transform.localScale = new Vector3(s == 0 ? -1f : 1f, 1f, 1f);
                    wing.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = wing.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = material;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    pair[s] = wing.transform;
                }
                bird.localScale = Vector3.one * (1.2f + (i % 3) * 0.3f);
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
            if (_camera != null) _center = Vector3.Lerp(_center, new Vector3(_camera.position.x, 0f, _camera.position.z), 0.2f * Time.deltaTime);
            var t = Time.time;
            for (var i = 0; i < _birds.Count; i++)
            {
                // Chaque oiseau tourne autour du centre : rayon, hauteur et sens propres, battements d'ailes décalés.
                var dir = i % 2 == 0 ? 1f : -1f;
                var angle = dir * t * (0.05f + 0.01f * i) + i * 1.9f;
                var radius = 55f + i * 14f;
                var height = 30f + (i % 3) * 9f + Mathf.Sin(t * 0.3f + i) * 2.5f;
                var p = _center + new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                var tangent = new Vector3(-Mathf.Sin(angle) * dir, 0f, Mathf.Cos(angle) * dir);
                _birds[i].SetPositionAndRotation(p, Quaternion.LookRotation(tangent, Vector3.up));
                var flap = Mathf.Sin(t * (6f + i * 0.4f) + i) * 28f;
                var glide = Mathf.Sin(t * 0.4f + i * 2f) > 0.6f ? 0.15f : 1f; // de temps en temps, il plane
                _wings[i][0].localRotation = Quaternion.Euler(0f, 0f, -flap * glide);
                _wings[i][1].localRotation = Quaternion.Euler(0f, 0f, flap * glide);
            }
        }
    }
}
