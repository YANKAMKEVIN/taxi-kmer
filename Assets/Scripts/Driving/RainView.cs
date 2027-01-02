using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// La pluie qu'on voit (lot « visible 10 ») : traînées qui tombent autour de la caméra, et un voile sombre et brillant sur
    /// la chaussée et la terre (sol mouillé). Monte et descend en fondu comme le son de la pluie. Au niveau Bas : voile et quelques gouttes (450 par seconde), sans éclaboussures.
    /// </summary>
    public sealed class RainView : MonoBehaviour
    {
        /// <summary>Force la pluie (captures et tests) quel que soit le temps de la journée.</summary>
        public static bool Forced;

        /// <summary>Force le sec (mesures de coût comparables) même si la journée est pluvieuse ; sans effet si <see cref="Forced"/>.</summary>
        public static bool ForcedDry;

        private ParticleSystem _rain;
        private ParticleSystem _splash;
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
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
                main.startColor = new Color(0.82f, 0.88f, 0.96f, 0.6f);
                main.gravityModifier = 0f;
                main.maxParticles = 4400;
                var emission = _rain.emission;
                emission.rateOverTime = 0f;
                var shape = _rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(64f, 1f, 64f);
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
            if (material != null) BuildSplashes(material);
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
            _wetMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.03f, 0.05f, 0.09f, 0f), renderQueue = 2997 }; // sa propre file, avant les décalques (2998, 2999) : pas d'entrelacement
            mr.sharedMaterial = _wetMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _wet = wet.transform;
            _wet.gameObject.SetActive(false);
        }

        /// <summary>Éclaboussures : petites bouffées blanches très brèves, posées au sol autour de la caméra.</summary>
        private void BuildSplashes(Material material)
        {
            var go = new GameObject("Éclaboussures");
            go.transform.SetParent(transform, false);
            _splash = go.AddComponent<ParticleSystem>();
            var main = _splash.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.2f);
            main.startColor = new Color(0.85f, 0.9f, 1f, 0.5f);
            main.maxParticles = 300;
            var emission = _splash.emission;
            emission.rateOverTime = 0f;
            var shape = _splash.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(34f, 0.01f, 34f);
            var size = _splash.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(1f, 1.6f)));
            var color = _splash.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _splash.Play();
        }

        private void Update()
        {
            var target = Forced || (StreetViewRaining && !ForcedDry) ? 1f : 0f;
            _level = Mathf.MoveTowards(_level, target, Time.deltaTime / 3f);
            TaxiKmer.Core.World.SkyOvercast.Level = _level;
            if (_camera == null) return;
            var low = QualitySettings.names.Length > 0 && QualitySettings.names[QualitySettings.GetQualityLevel()] == "Bas";
            if (_rain != null)
            {
                _rain.transform.position = _camera.position + Vector3.up * 14f;
                var emission = _rain.emission;
                emission.rateOverTime = low ? 450f * _level :  (QualitySettings.names[QualitySettings.GetQualityLevel()] == "Haut" ? 4200f : 1500f) * _level; // Moyen : plafonné pour le coût
                if (_splash != null) { var se = _splash.emission; se.rateOverTime = low ? 0f : 520f * _level; _splash.transform.position = new Vector3(_camera.position.x, 0.12f, _camera.position.z); }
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

        private void OnDestroy() => TaxiKmer.Core.World.SkyOvercast.Level = 0f;

        /// <summary>Renseigné par la vue de rue à chaque image : la journée est-elle sous la pluie ?</summary>
        public bool StreetViewRaining { get; set; }
    }
}
