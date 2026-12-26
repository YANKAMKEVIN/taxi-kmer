using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// La pluie qu'on voit (lot « visible 10 ») : traînées qui tombent autour de la caméra, et un voile sombre et brillant sur
    /// la chaussée et la terre (sol mouillé). Monte et descend en fondu comme le son de la pluie. Au niveau Bas : voile seul.
    /// </summary>
    public sealed class RainView : MonoBehaviour
    {
        /// <summary>Force la pluie (captures et tests) quel que soit le temps de la journée.</summary>
        public static bool Forced;

        private ParticleSystem _rain;
        private Transform _wet;
        private Material _wetMaterial;
        private Transform _camera;
        private float _level;
        public float Level => _level;

        public static RainView Create(Transform parent, Camera camera)
        {
            var go = new GameObject("La pluie");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RainView>();
            view._camera = camera != null ? camera.transform : null;
            view.Build();
            return view;
        }

        private void Build()
        {
            var material = SoftParticles.Get();
            if (material != null)
            {
                var go = new GameObject("Traînées de pluie");
                go.transform.SetParent(transform, false);
                _rain = go.AddComponent<ParticleSystem>();
                var main = _rain.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = 0.9f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.04f);
                main.startColor = new Color(0.82f, 0.88f, 0.96f, 0.6f);
                main.gravityModifier = 0f;
                main.maxParticles = 2400;
                var emission = _rain.emission;
                emission.rateOverTime = 0f;
                var shape = _rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(60f, 1f, 60f);
                var velocity = _rain.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                velocity.y = new ParticleSystem.MinMaxCurve(-26f, -22f);
                velocity.z = new ParticleSystem.MinMaxCurve(0f, 0.5f);
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = material;
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.lengthScale = 3f;
                r.velocityScale = 0.03f;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                _rain.Play();
            }
            // Sol mouillé : un grand carré sombre et bleuté, un peu transparent, juste au-dessus de la chaussée (0,03 m)
            // et sous les trottoirs (0,13 m) ; il suit la caméra.
            var wet = new GameObject("Sol mouillé");
            wet.transform.SetParent(transform, false);
            var mesh = new Mesh { name = "Sol mouillé" };
            const float h = 120f;
            mesh.vertices = new[] { new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(h, 0f, h), new Vector3(-h, 0f, h) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            wet.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = wet.AddComponent<MeshRenderer>();
            _wetMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.03f, 0.05f, 0.09f, 0f), renderQueue = 2999 };
            mr.sharedMaterial = _wetMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _wet = wet.transform;
            _wet.gameObject.SetActive(false);
        }

        private void Update()
        {
            var target = Forced || StreetViewRaining ? 1f : 0f;
            _level = Mathf.MoveTowards(_level, target, Time.deltaTime / 2f);
            if (_camera == null) return;
            var low = QualitySettings.names.Length > 0 && QualitySettings.names[QualitySettings.GetQualityLevel()] == "Bas";
            if (_rain != null)
            {
                _rain.transform.position = _camera.position + Vector3.up * 14f;
                var emission = _rain.emission;
                emission.rateOverTime = low ? 0f : 1800f * _level;
            }
            _wet.gameObject.SetActive(_level > 0.01f);
            if (_level > 0.01f)
            {
                _wet.position = new Vector3(_camera.position.x, 0.1f, _camera.position.z);
                var c = _wetMaterial.color;
                c.a = 0.46f * _level;
                _wetMaterial.color = c;
            }
        }

        /// <summary>Renseigné par la vue de rue à chaque image : la journée est-elle sous la pluie ?</summary>
        public bool StreetViewRaining { get; set; }
    }
}
