using TaxiKmer.Core.Driving;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Caméra derrière le taxi. Le joueur la tourne en glissant le doigt (voir <see cref="DriverControls"/>) ;
    /// elle revient derrière le taxi après un moment, et se rapproche si un bâtiment la cache.
    /// </summary>
    public sealed class ChaseCamera : MonoBehaviour
    {
        public TaxiCar target;

        public const string PrefKey = "taxikmer.vue";

        /// <summary>Vue intérieure (à la place du chauffeur) au lieu de la vue derrière le taxi ; gardée d'une partie à l'autre.</summary>
        public bool Interior
        {
            get => _interior;
            set
            {
                if (_interior == value) return;
                _interior = value;
                PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Apply();
            }
        }

        private bool _interior;
        private Camera _camera;
        private CockpitView _cockpit;

        private ChaseCameraLogic _logic;
        private ChaseCameraConfig _config;
        private float _heading;
        private bool _dragging;

        private void Awake()
        {
            _config = DriveData.Load().camera;
            _logic = new ChaseCameraLogic(_config);
        }

        private void Start()
        {
            _camera = GetComponent<Camera>();
            if (target != null)
            {
                _heading = target.transform.eulerAngles.y;
                _cockpit = target.GetComponent<CockpitView>();
                if (_cockpit == null) _cockpit = target.gameObject.AddComponent<CockpitView>();
            }
            _interior = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            Apply();
            Snap();
        }

        private void Apply()
        {
            if (_cockpit != null) _cockpit.Visible = _interior;
            // À l'intérieur, la planche de bord est à quelques centimètres : plan de coupe proche.
            if (_camera != null) _camera.nearClipPlane = _interior ? 0.05f : 0.3f;
        }

        /// <summary>Glissement du doigt pendant cette image, en fractions de la largeur d'écran.</summary>
        public void Drag(float dxScreens, float dyScreens)
        {
            _logic.Drag(dxScreens, dyScreens);
            _dragging = true;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var dt = Time.deltaTime;
            _logic.Update(dt, _dragging);
            _dragging = false;
            _heading = Mathf.LerpAngle(_heading, target.transform.eulerAngles.y, 1f - Mathf.Exp(-_config.followSharpness * dt));
            Place();
        }

        private void Snap()
        {
            if (target == null) return;
            _heading = target.transform.eulerAngles.y;
            Place();
        }

        private void Place()
        {
            if (_interior)
            {
                // Œil du chauffeur, regard vers l'avant ; le doigt tourne la tête (lacet) dans les limites de l'habitacle.
                // La caméra est rattachée au taxi : placée chaque image d'après sa position, elle traînait d'une image
                // et passait derrière le siège en roulant vite (vu le 30/11).
                if (transform.parent != target.transform) transform.SetParent(target.transform, false);
                var e = Core.World.CockpitBuilder.DriverEye;
                transform.localPosition = new Vector3(e.X, e.Y, e.Z);
                transform.localRotation = Quaternion.Euler(6f, Mathf.Clamp(_logic.YawOffsetDeg, -100f, 100f), 0f);
                return;
            }
            if (transform.parent != null) transform.SetParent(null, true);
            var pivot = target.transform.position + Vector3.up * _config.lookHeight;
            var rot = Quaternion.Euler(_logic.PitchDeg, _heading + _logic.YawOffsetDeg, 0f);
            var dir = rot * Vector3.back;
            var distance = _config.distance;
            // Ne pas passer derrière un mur : on se rapproche du taxi (on ignore les colliders du taxi lui-même).
            var hits = Physics.SphereCastAll(pivot, 0.3f, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.rigidbody != null && h.rigidbody.gameObject == target.gameObject) continue;
                if (h.distance > 0f) distance = Mathf.Min(distance, Mathf.Max(1.5f, h.distance));
            }
            transform.position = pivot + dir * distance;
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
        }
    }
}
