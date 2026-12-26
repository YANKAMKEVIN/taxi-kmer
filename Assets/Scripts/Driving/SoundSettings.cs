using TaxiKmer.Core.Ux;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>Volumes par famille de sons (Resources/Data/sound.json), chargés une fois ; défauts de <see cref="SoundConfig"/> si absent.</summary>
    public static class SoundSettings
    {
        private static SoundConfig _config;

        public static SoundConfig Config
        {
            get
            {
                if (_config != null) return _config;
                var text = Resources.Load<TextAsset>("Data/sound");
                _config = text != null ? JsonUtility.FromJson<SoundConfig>(text.text) : new SoundConfig();
                return _config ?? new SoundConfig();
            }
        }

        public static float Volume(SoundFamily family) => Config.Volume(family);
    }
}
