using System;
using TaxiKmer.Core.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TaxiKmer.Rendering
{
    /// <summary>
    /// Lumière et étalonnage de Yaoundé selon l'heure du jeu (direction artistique « réaliste stylisé poussé ») : soleil
    /// (direction, couleur, intensité, puis lune la nuit), ciel procédural, lumière ambiante, couleur du brouillard, et un
    /// volume de post-traitement global (tonalité, contraste, saturation, balance des blancs, vignette ; halo lumineux en
    /// qualité Haute seulement). Toute la règle est dans <see cref="DayLight"/> et daylight.json. Rien en qualité Basse
    /// sauf la lumière elle-même (le post-traitement est coupé).
    /// </summary>
    public sealed class DayLightView : MonoBehaviour
    {
        public const string Resource = "Data/daylight";

        /// <summary>Minute du jeu depuis minuit ; par défaut l'heure posée par la scène de conduite (<see cref="SceneClock"/>).</summary>
        public Func<float> MinuteSource = () => SceneClock.Minute;
        /// <summary>Le soleil de la scène (trouvé par son nom « Soleil » sinon).</summary>
        public Light sun;

        /// <summary>Dernier état appliqué (pour les tests et les captures).</summary>
        public DayLightState State { get; private set; }

        private DayLightConfig _config;
        private Volume _volume;
        private ColorAdjustments _color;
        private Bloom _bloom;
        private Material _sky;
        private string _qualityName = "";
        private float _nextReflection;
        private CloudLayer _clouds;

        /// <summary>Chaque scène qui a un « Soleil » reçoit la lumière du jour (Monde, et le jour suivant qui la recharge).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            Attach();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) => Attach();

        private static void Attach()
        {
            var go = GameObject.Find("Soleil");
            if (go != null && go.GetComponent<DayLightView>() == null) go.AddComponent<DayLightView>().sun = go.GetComponent<Light>();
        }

        public static DayLightConfig LoadConfig()
        {
            var asset = Resources.Load<TextAsset>(Resource);
            return asset != null ? JsonUtility.FromJson<DayLightConfig>(asset.text) : new DayLightConfig();
        }

        private void Awake()
        {
            _config = LoadConfig();
            if (sun == null)
            {
                var go = GameObject.Find("Soleil");
                if (go != null) sun = go.GetComponent<Light>();
            }
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Reflets du ciel sur la peinture et les vitres (matériaux brillants) : sonde par défaut tirée du ciel.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            if (RenderSettings.skybox != null)
            {
                _sky = new Material(RenderSettings.skybox) { name = "Ciel de Yaoundé" };
                RenderSettings.skybox = _sky;
            }
            BuildVolume();
            _clouds = CloudLayer.Create(transform.parent);
        }

        private void OnDestroy()
        {
            if (_volume != null && _volume.profile != null) Destroy(_volume.profile);
            if (_sky != null) Destroy(_sky);
            if (_clouds != null) Destroy(_clouds.gameObject);
        }

        /// <summary>Coupe tout le post-traitement (captures « sans » et comparaisons).</summary>
        public static bool PostOff { get => PostFxSwitch.Off; set => PostFxSwitch.Off = value; }
        private string _modeApplied = "?";
        private Tonemapping _tone;

        /// <summary>Active seulement les effets du mode demandé (PostFxSwitch.Mode) ; null = tout, comme en jeu.</summary>
        private void ApplyPostMode()
        {
            var mode = PostFxSwitch.Mode;
            if (_modeApplied == mode) return;
            _modeApplied = mode;
            bool Is(string m) => mode == null || mode == m;
            var low = _qualityName == "Bas";
            _volume.enabled = !low && mode != "none" && mode != "ssao";
            if (_tone != null) _tone.active = Is("tonemap");
            _color.active = Is("grade");
            _white.active = Is("grade");
            _smh.active = Is("grade");
            _vignette.active = Is("vignette") || mode == "grade";
            _bloom.active = !low && Is("bloom");
            // Occlusion ambiante : fonctionnalité de rendu de l'asset URP courant (réflexion).
            var urp = UniversalRenderPipeline.asset;
            var field = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (urp != null && field != null)
                foreach (var data in (ScriptableRendererData[])field.GetValue(urp))
                    if (data != null) foreach (var f in data.rendererFeatures) if (f != null) f.SetActive(Is("ssao") && _qualityName == "Haut"); // Moyen : sans occlusion ambiante (≈ +7 ms sur Mac pour un effet discret)
        }
        private WhiteBalance _white;
        private Vignette _vignette;
        private ShadowsMidtonesHighlights _smh;

        private void BuildVolume()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Étalonnage de Yaoundé";
            var tone = profile.Add<Tonemapping>(true);
            _tone = tone;
            tone.mode.Override(TonemappingMode.Neutral);
            _color = profile.Add<ColorAdjustments>(true);
            _color.contrast.Override(14f);
            _color.colorFilter.Override(Color.white);
            _color.saturation.Override(16f);
            _color.postExposure.Override(0f);
            var white = profile.Add<WhiteBalance>(true);
            _white = white;
            white.temperature.Override(6f); // un peu chaud : poussière rouge, soleil tropical
            var vignette = profile.Add<Vignette>(true);
            _vignette = vignette;
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.5f);
            _smh = profile.Add<ShadowsMidtonesHighlights>(true);
            _smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            _smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f));
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(1.1f);
            _bloom.intensity.Override(0.25f);
            _bloom.scatter.Override(0.6f);

            var go = new GameObject("Étalonnage");
            go.transform.SetParent(transform.parent, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.profile = profile;
        }

        /// <summary>Couvert (0..1), posé par la pluie : ciel gris, soleil baissé et ombres douces, brume.</summary>
        public static float Overcast => SkyOvercast.Level;

        private bool _fogCached;
        private float _fogStart, _fogEnd;
        private bool _fogWas;
        private Color _skyTint0;

        private void LateUpdate()
        {
            var minute = MinuteSource != null ? MinuteSource() : 12 * 60f;
            var s = DayLight.At(_config, minute);
            State = s;

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(Mathf.Max(s.Elevation, 1f), s.Azimuth, 0f);
                sun.color = ToColor(s.SunColor);
                sun.intensity = s.SunIntensity;
                sun.shadowStrength = s.Night ? 0.35f : 0.85f;
            }
            var o = Overcast;
            if (sun != null && o > 0f)
            {
                sun.intensity *= Mathf.Lerp(1f, 0.32f, o);
                sun.shadowStrength *= Mathf.Lerp(1f, 0.3f, o); // ombres adoucies
                sun.color = Color.Lerp(sun.color, new Color(0.72f, 0.76f, 0.84f), o * 0.7f);
            }
            var grey = new Color(0.5f, 0.54f, 0.6f);
            var dim = Mathf.Lerp(1f, 0.82f, o);
            RenderSettings.ambientSkyColor = Color.Lerp(ToColor(s.Sky), grey * ToColor(s.Sky).grayscale * 1.6f, o * 0.6f) * dim;
            RenderSettings.ambientEquatorColor = Color.Lerp(ToColor(s.Equator), grey * ToColor(s.Equator).grayscale * 1.5f, o * 0.6f) * dim;
            RenderSettings.ambientGroundColor = ToColor(s.Ground) * dim;
            if (!_fogCached) { _fogCached = true; _fogWas = RenderSettings.fog; _fogStart = RenderSettings.fogStartDistance; _fogEnd = RenderSettings.fogEndDistance; }
            RenderSettings.fogColor = Color.Lerp(ToColor(s.Fog), new Color(0.5f, 0.54f, 0.6f) * Mathf.Clamp(ToColor(s.Fog).grayscale * 1.3f, 0.3f, 0.8f), o);
            if (o > 0.01f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = Mathf.Lerp(_fogStart, 12f, o);
                RenderSettings.fogEndDistance = Mathf.Lerp(_fogEnd > _fogStart ? _fogEnd : 600f, 340f, o);
            }
            else if (_fogWas != RenderSettings.fog) RenderSettings.fog = _fogWas;
            if (_sky != null)
            {
                if (_sky.HasProperty("_Exposure")) _sky.SetFloat("_Exposure", Mathf.Lerp(0.04f, 1.25f, s.SkyBrightness) * Mathf.Lerp(1f, 0.7f, o));
                if (_sky.HasProperty("_SkyTint"))
                {
                    if (_skyTint0 == default) _skyTint0 = _sky.GetColor("_SkyTint");
                    _sky.SetColor("_SkyTint", Color.Lerp(_skyTint0, new Color(0.5f, 0.52f, 0.56f), o));
                    if (_sky.HasProperty("_AtmosphereThickness")) _sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.05f, 2.6f, o)); // ciel laiteux, sans disque de soleil net
                    if (_sky.HasProperty("_SunSize")) _sky.SetFloat("_SunSize", Mathf.Lerp(0.04f, 0f, o));
                }
                if (_sky.HasProperty("_AtmosphereThickness")) _sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(1.6f, 1.05f, s.SkyBrightness));
            }
            // (l'exposition de l'étalonnage s'ajoute plus bas)
            // Étalonnage par heure : plus chaud et contrasté au soleil bas, doré au crépuscule, froid la nuit (Core/World/ColorGrade).
            var grade = ColorGrade.At(s);
            _white.temperature.value = grade.Temperature;
            _color.contrast.value = grade.Contrast;
            _color.saturation.value = grade.Saturation;
            _color.colorFilter.value = new Color(grade.Filter.R, grade.Filter.G, grade.Filter.B);
            _vignette.intensity.value = grade.Vignette;
            _color.postExposure.value = s.Exposure + grade.Exposure;
            _smh.shadows.value = new Vector4(grade.Shadows.R, grade.Shadows.G, grade.Shadows.B, 0f);
            _smh.highlights.value = new Vector4(grade.Highlights.R, grade.Highlights.G, grade.Highlights.B, 0f);
            ApplyPostMode();
            // Le ciel change avec l'heure : on rafraîchit les reflets de temps en temps (coût d'un petit cube de ciel).
            if (Time.unscaledTime >= _nextReflection)
            {
                _nextReflection = Time.unscaledTime + 6f;
                DynamicGI.UpdateEnvironment();
            }

            // Post-traitement selon la qualité : rien en Bas, sans halo en Moyen, complet en Haut.
            var quality = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "";
            if (quality == _qualityName) return;
            _qualityName = quality;
            var low = quality == "Bas";
            _volume.enabled = !low;
            Shader.SetGlobalFloat("_TaxiWind", low ? 0f : 1f); // vent des feuillages (shader TaxiKmer/Foliage)
            Shader.SetGlobalFloat("_TaxiLowFx", low ? 1f : 0f); // nuages allégés (et non coupés) au niveau Bas : un ciel vide faisait « trou »
            _bloom.active = !low && (PostFxSwitch.Mode == null || PostFxSwitch.Mode == "bloom"); // léger au niveau Moyen, un peu plus fort au niveau Haut
            _bloom.intensity.value = quality == "Haut" ? 0.55f : 0.4f;
            _bloom.threshold.value = quality == "Haut" ? 0.85f : 0.8f; // Moyen est en LDR : seuil sous 1 pour que ciel, tôle et carrosserie accrochent
            foreach (var cam in Camera.allCameras)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = !low;
            }
            _modeApplied = "?"; // le mode d'effets demandé est réappliqué après ce réglage de qualité
        }

        /// <summary>État des effets, pour les journaux de capture.</summary>
        public string DebugPost() => $"volume={_volume.enabled} poids={_volume.weight} tone={_tone.active} color={_color.active} exp={_color.postExposure.value:0.00} sat={_color.saturation.value:0} bloom={_bloom.active} vign={_vignette.active} mode={PostFxSwitch.Mode ?? "tout"} qualite={_qualityName} pp={(Camera.main != null ? Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing : false)}";

        private static Color ToColor(Rgb c) => new Color(c.R, c.G, c.B);
    }
}
