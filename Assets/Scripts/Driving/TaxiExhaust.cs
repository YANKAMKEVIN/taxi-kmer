using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Gaz d'échappement du taxi : petit filet gris au pot, plus fourni quand on accélère (rien à l'arrêt moteur coupé ni au
    /// niveau Bas). Un seul système de particules en espace monde, matériau partagé avec la poussière.
    /// </summary>
    public sealed class TaxiExhaust : MonoBehaviour
    {
        private ParticleSystem _ps;
        private TaxiCar _car;

        public static void Attach(TaxiCar car)
        {
            if (car.GetComponent<TaxiExhaust>() != null) return;
            car.gameObject.AddComponent<TaxiExhaust>()._car = car;
        }

        private void Start()
        {
            var material = SoftParticles.Get();
            if (material == null) { enabled = false; return; }
            var go = new GameObject("Échappement");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.55f, 0.3f, -2.15f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // le cône (axe +Z) part vers l'arrière
            _ps = go.AddComponent<ParticleSystem>();
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.5f);
            main.startColor = new Color(0.55f, 0.56f, 0.6f, 0.7f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 60;
            var emission = _ps.emission;
            emission.rateOverTime = 0f;
            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.03f;
            var size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 3f)));
            var color = _ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _ps.Play();
        }

        private void Update()
        {
            if (_ps == null || _car == null) return;
            var low = QualitySettings.names.Length > 0 && QualitySettings.names[QualitySettings.GetQualityLevel()] == "Bas";
            var throttle = Mathf.Max(Mathf.Abs(_car.Command.Throttle), Mathf.Clamp01(_car.SpeedKmh / 30f)); // même sans pied sur l'accélérateur, le pot fume tant que ça roule
            var emission = _ps.emission;
            emission.rateOverTime = low ? 0f : 5f + 22f * throttle;
        }
    }
}
