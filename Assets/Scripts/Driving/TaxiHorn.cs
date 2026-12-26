using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Klaxon du taxi. Son provisoire synthétisé (deux tons, comme un avertisseur de voiture) en attendant un vrai
    /// enregistrement. Sonne tant que le bouton est maintenu, au moins <see cref="minDuration"/>.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class TaxiHorn : MonoBehaviour
    {
        public float minDuration = 0.25f;
        public float volume = 0.8f;

        private AudioSource _source;
        private float _until;

        /// <summary>Nombre de coups de klaxon depuis le lancement (servira à accepter les clients, tâche 1.5).</summary>
        public int Honks { get; private set; }

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.clip = MakeClip();
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = volume * SoundSettings.Volume(Core.Ux.SoundFamily.Horn);
        }

        public void SetPressed(bool pressed)
        {
            if (pressed)
            {
                if (!_source.isPlaying)
                {
                    Honks++;
                    _source.Play();
                }
                _until = Mathf.Max(_until, Time.time + minDuration);
            }
            else if (_source.isPlaying && Time.time >= _until)
            {
                _source.Stop();
            }
        }

        /// <summary>Une seconde bouclable (RoadSounds.TaxiHorn) : 400 et 500 Hz rugueux, synthétisés par script.</summary>
        private static AudioClip MakeClip()
        {
            var data = Core.Ux.RoadSounds.TaxiHorn();
            var clip = AudioClip.Create("Klaxon du taxi", data.Length, 1, Core.Ux.SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
