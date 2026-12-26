using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.Ux
{
    /// <summary>Famille de sons : un réglage de volume par famille (Data/sound.json).</summary>
    public enum SoundFamily { Engine, Horn, Ambience, Rain, Effects, Voices }

    /// <summary>Volumes par famille de sons, de 0 à 2 (1 = niveau d'origine). Données : Resources/Data/sound.json.</summary>
    [Serializable]
    public sealed class SoundConfig
    {
        public float engine = 0.5f;
        public float horn = 0.8f;
        public float ambience = 1f;
        public float rain = 0.7f;
        public float effects = 0.9f;
        public float voices = 1f;

        public const float MaxVolume = 2f;

        public float Volume(SoundFamily family)
        {
            float v;
            switch (family)
            {
                case SoundFamily.Engine: v = engine; break;
                case SoundFamily.Horn: v = horn; break;
                case SoundFamily.Ambience: v = ambience; break;
                case SoundFamily.Rain: v = rain; break;
                case SoundFamily.Effects: v = effects; break;
                default: v = voices; break;
            }
            return Math.Max(0f, Math.Min(MaxVolume, v));
        }
    }

    /// <summary>Un son du jeu : son nom, sa famille, s'il boucle, la durée attendue et son niveau moyen (RMS) attendu.</summary>
    public sealed class SoundSpec
    {
        public string Name;
        public SoundFamily Family;
        public bool Loop;
        public float MinSeconds, MaxSeconds;
        public Func<float[]> Make;
    }

    /// <summary>Liste de tous les sons synthétisés, pour les tester d'un seul passage (existence, durée, niveau, saturation).</summary>
    public static class SoundCatalog
    {
        private static SoundSpec S(string name, SoundFamily family, bool loop, float min, float max, Func<float[]> make) =>
            new SoundSpec { Name = name, Family = family, Loop = loop, MinSeconds = min, MaxSeconds = max, Make = make };

        public static IReadOnlyList<SoundSpec> All { get; } = new List<SoundSpec>
        {
            S("moteur", SoundFamily.Engine, true, 1f, 1f, SoundSynth.EngineLoop),
            S("klaxon-taxi", SoundFamily.Horn, true, 1f, 1f, RoadSounds.TaxiHorn),
            S("klaxon-moto", SoundFamily.Horn, false, 0.3f, 0.6f, RoadSounds.MotoBeep),
            S("klaxon-camion", SoundFamily.Horn, false, 0.6f, 1.2f, RoadSounds.TruckHorn),
            S("klaxon-minibus", SoundFamily.Horn, false, 0.4f, 0.9f, RoadSounds.MinibusHorn),
            S("klaxon-lointain", SoundFamily.Horn, false, 0.3f, 0.7f, SoundSynth.DistantHorn),
            S("rumeur-ville", SoundFamily.Ambience, true, 3f, 3f, SoundSynth.StreetMurmur),
            S("rumeur-marche", SoundFamily.Ambience, true, 4f, 4f, SoundSynth.MarketChatter),
            S("marteaux-marche", SoundFamily.Ambience, true, 4f, 4f, RoadSounds.MarketClangs),
            S("pluie", SoundFamily.Rain, true, 4f, 4f, RoadSounds.Rain),
            S("tonnerre", SoundFamily.Rain, false, 2f, 5f, RoadSounds.Thunder),
            S("crissement", SoundFamily.Effects, false, 0.3f, 1f, SoundSynth.BrakeSqueal),
            S("portiere", SoundFamily.Effects, false, 0.15f, 0.6f, SoundSynth.DoorSlam),
            S("pieces", SoundFamily.Effects, false, 0.3f, 1f, SoundSynth.Coins),
            S("appel-client", SoundFamily.Voices, false, 0.3f, 1f, SoundSynth.ClientCall),
            S("voix-hmm", SoundFamily.Voices, false, 0.2f, 1f, () => SoundSynth.Voice("hmm")),
            S("voix-eh", SoundFamily.Voices, false, 0.15f, 1f, () => SoundSynth.Voice("eh")),
            S("voix-aie", SoundFamily.Voices, false, 0.2f, 1f, () => SoundSynth.Voice("aie")),
            S("voix-rire", SoundFamily.Voices, false, 0.3f, 1f, () => SoundSynth.Voice("rire")),
            S("voix-tchip", SoundFamily.Voices, false, 0.15f, 1f, () => SoundSynth.Voice("tchip")),
        };
    }
}
