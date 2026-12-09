using System;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Son coupé quand Unity est lancé avec « -muet » (tests automatiques sur le Mac de Kevin : le bruit du jeu le gênait,
    /// 09/12). Le volume des réglages passe par <see cref="Apply"/>.
    /// </summary>
    public static class SoundMute
    {
        public static readonly bool CommandLine = Array.IndexOf(Environment.GetCommandLineArgs(), "-muet") >= 0;

        public static void Apply(float volume) => AudioListener.volume = CommandLine ? 0f : volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AtStart()
        {
            if (CommandLine) AudioListener.volume = 0f;
        }
    }
}
