using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Poussière soulevée par les roues arrière du taxi : nuage tiède et doux qui s'étale et s'efface, plus dense avec la
    /// vitesse (rien à l'arrêt ni en dessous de 6 km/h). Un seul système de particules en espace monde ; coupé au niveau Bas.
    /// </summary>
    public sealed class TaxiDust : MonoBehaviour
    {
        private ParticleSystem _ps;
        private TaxiCar _car;

        public static void Attach(TaxiCar car)
        {
            if (car.GetComponent<TaxiDust>() != null) return;
            car.gameObject.AddComponent<TaxiDust>()._car = car;
        }

        private void Start()
        {
            var material = Resources.Load<Material>("Art/Materials/Dust");
            if (material == null) { enabled = false; return; }
            var go = new GameObject("Poussière");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.15f, -1.9f);
            _ps = go.AddComponent<ParticleSystem>();
            var main = _ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
            main.startColor = new Color(0.78f, 0.58f, 0.42f, 0.28f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 120;
            var emission = _ps.emission;
            emission.rateOverTime = 0f;
            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.4f, 0.1f, 0.3f);
            var size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.6f)));
            var color = _ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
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
            var kmh = _car.SpeedKmh;
            var emission = _ps.emission;
            emission.rateOverTime = low || kmh < 6f ? 0f : Mathf.Lerp(4f, 26f, Mathf.Clamp01((kmh - 6f) / 50f));
        }
    }
}
