using System;

namespace TaxiKmer.Core.Ux
{
    /// <summary>
    /// Sons de la route synthétisés par script (lot « visible 8 »), sans fichier ni téléchargement : moteur, klaxons de
    /// taxi, de moto, de camion et de minibus, marteaux du marché, pluie sur la tôle, tonnerre. Production propre du
    /// projet : aucune licence tierce. Bruit à graine fixe (identique d'une partie à l'autre), boucles sans clic.
    /// </summary>
    public static class RoadSounds
    {
        private const int Rate = SoundSynth.Rate;

        /// <summary>
        /// Moteur de petite cylindrée, bouclable d'une seconde : harmoniques de 40 Hz (la combustion), instabilité lente à
        /// 3 Hz, et un souffle d'admission fait de sinusoïdes à fréquences entières (la boucle se raccorde sans clic).
        /// </summary>
        public static float[] Engine()
        {
            var data = new float[Rate];
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (double)Rate;
                double s = 0;
                for (var k = 1; k <= 10; k++) s += Math.Sin(2 * Math.PI * 40 * k * t + k * 0.7) / Math.Pow(k, 0.9);
                var pulse = 0.55 + 0.45 * Math.Max(0, Math.Sin(2 * Math.PI * 40 * t));
                var wobble = 1 + 0.12 * Math.Sin(2 * Math.PI * 3 * t);
                double intake = 0;
                for (var f = 0; f < 36; f++) intake += Math.Sin(2 * Math.PI * (300 + f * 23) * t + f * f * 0.37);
                data[i] = (float)(0.3 * Math.Tanh(1.5 * s * pulse * wobble) + 0.012 * intake);
            }
            return data;
        }

        /// <summary>Klaxon du taxi, bouclable (1 s) : deux tons à la tierce (400 et 500 Hz), rugueux (vibration à 100 Hz).</summary>
        public static float[] TaxiHorn()
        {
            var data = new float[Rate];
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (double)Rate;
                var s = Math.Sin(2 * Math.PI * 400 * t) + 0.8 * Math.Sin(2 * Math.PI * 500 * t)
                    + 0.3 * Math.Sin(2 * Math.PI * 1200 * t) + 0.2 * Math.Sin(2 * Math.PI * 1500 * t);
                s *= 1 + 0.25 * Math.Sin(2 * Math.PI * 100 * t);
                data[i] = (float)(0.45 * Math.Tanh(1.8 * s));
            }
            return data;
        }

        /// <summary>Klaxon de moto : deux petits « pip » aigus (0,4 s).</summary>
        public static float[] MotoBeep()
        {
            var n = (int)(Rate * 0.4f);
            var data = new float[n];
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                var u = t < 0.2 ? t : t - 0.2;
                var env = Math.Min(1.0, u / 0.01) * Math.Min(1.0, (0.13 - u) / 0.02);
                if (env <= 0) continue;
                var s = Math.Sin(2 * Math.PI * 960 * t) + 0.5 * Math.Sin(2 * Math.PI * 1440 * t);
                data[i] = (float)(0.35 * env * Math.Tanh(2 * s));
            }
            return data;
        }

        /// <summary>Klaxon de camion : long mugissement grave (0,9 s), deux tons à 190 et 240 Hz.</summary>
        public static float[] TruckHorn()
        {
            var n = (int)(Rate * 0.9f);
            var data = new float[n];
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                var env = Math.Min(1.0, t / 0.05) * Math.Min(1.0, (0.9 - t) / 0.25);
                var s = Math.Sin(2 * Math.PI * 190 * t) + 0.9 * Math.Sin(2 * Math.PI * 240 * t) + 0.4 * Math.Sin(2 * Math.PI * 380 * t);
                data[i] = (float)(0.42 * env * Math.Tanh(1.6 * s));
            }
            return data;
        }

        /// <summary>Klaxon de minibus : « ta-taaa » (0,6 s), un coup bref puis un coup long, tons à 330 et 415 Hz.</summary>
        public static float[] MinibusHorn()
        {
            var n = (int)(Rate * 0.6f);
            var data = new float[n];
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                double env;
                if (t < 0.12) env = Math.Min(1.0, t / 0.01) * Math.Min(1.0, (0.12 - t) / 0.02);
                else if (t < 0.18) env = 0;
                else env = Math.Min(1.0, (t - 0.18) / 0.01) * Math.Min(1.0, (0.6 - t) / 0.12);
                var s = Math.Sin(2 * Math.PI * 330 * t) + 0.85 * Math.Sin(2 * Math.PI * 415 * t) + 0.25 * Math.Sin(2 * Math.PI * 990 * t);
                data[i] = (float)(0.4 * env * Math.Tanh(2 * s));
            }
            return data;
        }

        /// <summary>
        /// Coups de marteau sur du métal, au loin, dans le marché (boucle de 4 s) : six frappes à des instants fixes, chacune
        /// un tintement de trois partiels qui s'éteint avant la frappe suivante et avant la fin de la boucle.
        /// </summary>
        public static float[] MarketClangs()
        {
            var n = Rate * 4;
            var data = new float[n];
            var hits = new[] { (0.35, 1.0), (0.75, 0.6), (1.6, 0.9), (2.05, 0.5), (2.9, 1.0), (3.2, 0.55) };
            var partials = new[] { (1380.0, 1.0), (2290.0, 0.55), (3170.0, 0.3) };
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                double s = 0;
                foreach (var (at, gain) in hits)
                {
                    if (t < at) continue;
                    var u = t - at;
                    var env = Math.Exp(-22 * u) * gain;
                    if (env < 1e-4) continue;
                    foreach (var (f, a) in partials) s += a * env * Math.Sin(2 * Math.PI * f * u);
                }
                data[i] = (float)(0.22 * s);
            }
            return data;
        }

        /// <summary>
        /// Pluie sur les toits de tôle, bouclable (4 s) : chuintement aigu continu, crépitement de grosses gouttes qui
        /// claquent, grondement sourd de l'eau qui ruisselle.
        /// </summary>
        public static float[] Rain() => SoundSynth.LoopOf(4f, 53, (t, noise, state) =>
        {
            state[0] += 0.55 * (noise - state[0]);
            var hiss = noise - state[0];                         // passe-haut : le chuintement
            state[2] += 0.012 * (noise - state[2]);              // passe-bas : le ruissellement
            state[1] *= 0.992;                                   // une goutte qui claque s'éteint vite
            if (noise > 0.982) state[1] = 0.9;
            var drop = state[1] * Math.Sin(2 * Math.PI * (1700 + 600 * noise) * t);
            return 0.32 * hiss + 0.3 * drop + 2.2 * state[2];
        });

        /// <summary>Coup de tonnerre (3,5 s) : craquement bref, puis grondement grave qui roule et s'éteint.</summary>
        public static float[] Thunder()
        {
            var n = (int)(Rate * 3.5f);
            var data = new float[n];
            var rng = new SoundSynth.Noise(77);
            double lp = 0, lp2 = 0, hpPrev = 0, hpLp = 0;
            for (var i = 0; i < n; i++)
            {
                var t = i / (double)Rate;
                var noise = rng.Next();
                lp += 0.03 * (noise - lp);
                lp2 += 0.1 * (lp - lp2);
                hpLp += 0.4 * (noise - hpLp);
                var crack = (noise - hpLp) * Math.Exp(-35 * t);
                var roll = 0.75 + 0.25 * Math.Sin(2 * Math.PI * 3.2 * t);
                var rumble = lp2 * 7 * Math.Min(1.0, t / 0.08) * Math.Exp(-1.25 * t) * roll;
                hpPrev = crack;
                data[i] = (float)Math.Tanh(0.6 * hpPrev + 1.5 * rumble);
            }
            return data;
        }
    }
}
