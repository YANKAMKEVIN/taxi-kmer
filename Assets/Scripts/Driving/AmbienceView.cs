using System.Collections.Generic;
using TaxiKmer.Core.Rides;
using TaxiKmer.Core.Traffic;
using TaxiKmer.Core.Ux;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Ambiance sonore de la rue (jalon 5) : rumeur de la ville et du marché en boucle, klaxons au loin, appel des clients
    /// quand le taxi passe devant eux. Toute la règle est dans <see cref="AmbienceMix"/> ; les sons sont provisoires
    /// (<see cref="SoundSynth"/>). Créé par <see cref="StreetView"/> si ambience.json a enabled = true. Non exécuté dans
    /// Unity (session cloud).
    /// </summary>
    public sealed class AmbienceView
    {
        public AmbienceMix Mix { get; }

        private readonly AudioSource _murmur;
        private readonly AudioSource _market;
        private readonly AudioSource _effects;
        private readonly AudioSource _clangs;
        private readonly AudioSource _rain;
        private readonly AudioClip[] _horns;
        private readonly AudioClip _thunder;
        private readonly System.Random _rng;
        private float _nextThunder = 30f;
        private float _rainLevel;
        /// <summary>Niveau de pluie (0..1) et nombre de coups de tonnerre joués : lus par les tests.</summary>
        public float RainLevel => _rainLevel;
        public int Thunders { get; private set; }
        /// <summary>Déclenche le prochain tonnerre dans <paramref name="seconds"/> s (tests).</summary>
        public void ThunderSoon(float seconds) => _nextThunder = seconds;
        private readonly AudioClip _call;
        private readonly List<KeyValuePair<string, float>> _waiting = new List<KeyValuePair<string, float>>();

        public AmbienceView(GameObject taxi, AmbienceConfig config, float[] marketAlongs, int seed)
        {
            Mix = new AmbienceMix(config, marketAlongs, new System.Random(seed));
            _murmur = Loop(taxi, "Rumeur de la ville provisoire", SoundSynth.StreetMurmur());
            _market = Loop(taxi, "Rumeur du marché provisoire", SoundSynth.MarketChatter());
            _effects = taxi.AddComponent<AudioSource>();
            _effects.playOnAwake = false;
            _effects.spatialBlend = 0f;
            _clangs = Loop(taxi, "Marteaux du marché", RoadSounds.MarketClangs());
            _rain = Loop(taxi, "Pluie sur la tôle", RoadSounds.Rain());
            _thunder = Clip("Tonnerre", RoadSounds.Thunder());
            _rng = new System.Random(seed + 5);
            _horns = new[]
            {
                Clip("Klaxon lointain", SoundSynth.DistantHorn()), Clip("Klaxon de moto", RoadSounds.MotoBeep()),
                Clip("Klaxon de camion", RoadSounds.TruckHorn()), Clip("Klaxon de minibus", RoadSounds.MinibusHorn()),
            };
            _call = Clip("Appel de client provisoire", SoundSynth.ClientCall());
        }

        /// <param name="audible">Faux pendant la pause, le menu ou le bilan : tout se tait.</param>
        public void Update(float dt, Street street, float along, Vector3 taxiPosition, IReadOnlyList<TrafficVehicle> vehicles,
            bool marketDay, bool talking, bool audible, bool raining = false)
        {
            Mix.CountNear(vehicles, taxiPosition.x, taxiPosition.z, out var moving, out var jammed);
            _waiting.Clear();
            foreach (var c in street.Waiting)
                if (c.Calling) _waiting.Add(new KeyValuePair<string, float>(c.Client.Id, c.Along));
            var events = Mix.Update(dt, along, moving, jammed, _waiting, marketDay, talking, audible && !street.DayFinished);
            var ambience = SoundSettings.Volume(SoundFamily.Ambience);
            _murmur.volume = Mix.MurmurVolume * ambience;
            _market.volume = Mix.MarketVolume * ambience;
            _clangs.volume = Mix.MarketVolume * 0.6f * ambience;
            UpdateRain(dt, raining && audible && !street.DayFinished);
            if (events.Horn)
            {
                _effects.pitch = Random.Range(0.85f, 1.15f); // pas toujours la même voiture
                // Variété : surtout des voitures, parfois une moto, un camion ou un minibus.
                var roll = _rng.Next(100);
                var kind = roll < 55 ? 0 : roll < 75 ? 1 : roll < 88 ? 2 : 3;
                _effects.PlayOneShot(_horns[kind], Random.Range(0.4f, 0.8f) * SoundSettings.Volume(SoundFamily.Horn));
            }
            foreach (var _ in events.Calls)
            {
                _effects.pitch = Random.Range(0.9f, 1.2f);
                _effects.PlayOneShot(_call, 0.7f * SoundSettings.Volume(SoundFamily.Voices));
            }
        }

        /// <summary>La pluie monte et descend en fondu (2 s) ; un coup de tonnerre de loin en loin tant qu'il pleut.</summary>
        private void UpdateRain(float dt, bool raining)
        {
            _rainLevel = Mathf.MoveTowards(_rainLevel, raining ? 1f : 0f, dt / 2f);
            _rain.volume = _rainLevel * 0.6f * SoundSettings.Volume(SoundFamily.Rain);
            if (!raining) { _nextThunder = Mathf.Max(_nextThunder, 20f); return; }
            _nextThunder -= dt;
            if (_nextThunder > 0f) return;
            _nextThunder = 25f + (float)_rng.NextDouble() * 50f;
            _effects.pitch = Random.Range(0.85f, 1.1f);
            _effects.PlayOneShot(_thunder, 0.8f * SoundSettings.Volume(SoundFamily.Rain));
            Thunders++;
        }

        private static AudioSource Loop(GameObject host, string name, float[] data)
        {
            var source = host.AddComponent<AudioSource>();
            source.clip = Clip(name, data);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
            return source;
        }

        private static AudioClip Clip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SoundSynth.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
