using System;
using PawfectPark.Data;

namespace PawfectPark.Audio
{
    public enum DogSound
    {
        Bark,   // the main "woof"
        Yap,    // short, excited, higher
        Whine,  // gliding whimper
        Pant,   // happy breathy "hah-hah-hah"
        Sniff,  // quick nose sniffs
        Growl,  // playful rolling "rrrr"
    }

    /// <summary>
    /// Procedural dog voice. A glottal-like sawtooth (pitch from the dog's size) plus breath noise is
    /// passed through three moving formant filters, which is what makes it sound like "wuf" rather
    /// than a beep. Pure C# so it can be unit tested without the audio engine.
    /// </summary>
    public static class DogVoice
    {
        /// <summary>Fundamental frequency (Hz) per size tier: toy dogs yip, giants boom.</summary>
        public static readonly float[] TierPitch = { 640f, 520f, 400f, 290f, 210f };

        /// <summary>Formant scale per tier: smaller head and throat → higher resonances.</summary>
        public static readonly float[] TierFormant = { 1.55f, 1.3f, 1f, 0.85f, 0.72f };

        /// <summary>
        /// The pitch (Hz) a dog of this body size barks at. Inversely proportional to size, so a bigger dog always
        /// barks deeper, also inside one size tier (a Pug is lower than a Chihuahua, a Mastiff lower than a Dane).
        /// Matches <see cref="TierPitch"/> at each tier's typical size (toy 0.46 → 640 Hz, giant 1.4 → 210 Hz).
        /// </summary>
        public static float PitchForSize(float scale) => 295f / Math.Max(0.2f, scale);

        /// <summary>Playback rate for a breed: its size pitch relative to its tier's recorded clip.</summary>
        public static float VoicePitchFor(BreedDefinition breed) =>
            PitchForSize(breed.Visual.Scale) / TierPitch[(int)breed.Tier];

        /// <summary>Bark length per tier in seconds.</summary>
        static readonly float[] TierBarkLength = { 0.13f, 0.16f, 0.2f, 0.25f, 0.3f };

        public static float[] Render(DogSound sound, SizeTier tier, int rate, int seed = 1)
        {
            int ti = (int)tier;
            var rng = new Random(seed);
            switch (sound)
            {
                case DogSound.Bark: return Voiced(rate, rng, TierBarkLength[ti], TierPitch[ti], TierFormant[ti], BarkShape);
                case DogSound.Yap: return Voiced(rate, rng, TierBarkLength[ti] * 0.6f, TierPitch[ti] * 1.3f, TierFormant[ti] * 1.1f, BarkShape);
                case DogSound.Whine: return Voiced(rate, rng, 0.55f, TierPitch[ti] * 2.1f, TierFormant[ti] * 1.2f, WhineShape);
                case DogSound.Growl: return Voiced(rate, rng, 0.5f, TierPitch[ti] * 0.45f, TierFormant[ti] * 0.8f, GrowlShape);
                case DogSound.Pant: return Pant(rate, rng, TierFormant[ti], ti);
                default: return Sniff(rate, rng);
            }
        }

        // ------------------------------------------------------------------ shapes
        // A shape gives, for normalised time k (0..1): pitch multiplier, amplitude, noise mix and
        // the "openness" of the mouth (moves the first formant: w-UH-f).

        struct Frame { public float Pitch, Amp, Noise, Open; }

        static Frame BarkShape(float k)
        {
            float pitch = k < 0.18f ? Lerp(1.15f, 1.4f, k / 0.18f) : Lerp(1.4f, 0.8f, (k - 0.18f) / 0.82f);
            float amp = Attack(k, 0.03f) * (float)Math.Exp(-k * 2.6f);
            float open = k < 0.25f ? Lerp(0.3f, 1f, k / 0.25f) : Lerp(1f, 0.35f, (k - 0.25f) / 0.75f);
            float noise = k < 0.12f ? 0.75f : 0.3f; // breathy burst at the onset
            return new Frame { Pitch = pitch, Amp = amp, Noise = noise, Open = open };
        }

        static Frame WhineShape(float k)
        {
            float pitch = Lerp(1.15f, 0.7f, k * k) * (1f + 0.035f * (float)Math.Sin(k * 38f));
            float amp = Attack(k, 0.12f) * Release(k, 0.3f) * 0.75f;
            return new Frame { Pitch = pitch, Amp = amp, Noise = 0.12f, Open = 0.45f };
        }

        static Frame GrowlShape(float k)
        {
            float roll = 0.55f + 0.45f * (float)Math.Sin(k * 2f * Math.PI * 13f); // ~26 Hz flutter
            float amp = Attack(k, 0.1f) * Release(k, 0.25f) * roll * 0.9f;
            return new Frame { Pitch = 1f + 0.08f * (float)Math.Sin(k * 9f), Amp = amp, Noise = 0.45f, Open = 0.4f };
        }

        // ------------------------------------------------------------------ voices

        static float[] Voiced(int rate, Random rng, float duration, float f0, float formant, Func<float, Frame> shape)
        {
            int n = Math.Max(1, (int)(duration * rate));
            var outp = new float[n];
            var f1 = new Biquad(); var f2 = new Biquad(); var f3 = new Biquad();
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                var fr = shape(k);
                if ((i & 31) == 0)
                {
                    f1.BandPass(rate, formant * Lerp(380f, 760f, fr.Open), 4f);
                    f2.BandPass(rate, formant * Lerp(1000f, 1350f, fr.Open), 6f);
                    f3.BandPass(rate, formant * 2600f, 8f);
                }
                double dt = f0 * fr.Pitch / rate;
                phase += dt;
                if (phase >= 1) phase -= 1;
                float saw = (float)(2 * phase - 1) - PolyBlep(phase, dt);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                float src = saw * (1f - fr.Noise) + noise * fr.Noise;
                float y = f1.Process(src) * 1.0f + f2.Process(src) * 0.7f + f3.Process(src) * 0.3f;
                outp[i] = y * fr.Amp;
            }
            return Finish(outp);
        }

        static float[] Pant(int rate, Random rng, float formant, int tier)
        {
            float breath = 0.13f + tier * 0.02f;   // big dogs pant slower
            int puffs = 4;
            int n = (int)(breath * 2f * puffs * rate);
            var outp = new float[n];
            var f1 = new Biquad(); var f2 = new Biquad();
            f1.BandPass(rate, 900f * formant, 3f);
            f2.BandPass(rate, 1700f * formant, 4f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float local = (t % (breath * 2f)) / breath; // 0..2: out-breath then in-breath
                float amp = local < 1f ? (float)Math.Sin(local * Math.PI) : 0.45f * (float)Math.Sin((local - 1f) * Math.PI);
                float noise = (float)(rng.NextDouble() * 2 - 1);
                outp[i] = (f1.Process(noise) + f2.Process(noise) * 0.6f) * amp;
            }
            return Finish(outp);
        }

        static float[] Sniff(int rate, Random rng)
        {
            const float sniff = 0.07f, gap = 0.05f;
            int n = (int)((sniff + gap) * 3 * rate);
            var outp = new float[n];
            var bp = new Biquad();
            bp.BandPass(rate, 4200f, 1.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float local = t % (sniff + gap);
                float amp = local < sniff ? (float)Math.Sin(local / sniff * Math.PI) : 0f;
                outp[i] = bp.Process((float)(rng.NextDouble() * 2 - 1)) * amp;
            }
            return Finish(outp);
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Gentle saturation for a bit of grit, then normalise to a consistent loudness.</summary>
        static float[] Finish(float[] data)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = (float)Math.Tanh(data[i] * 2.2f);
                peak = Math.Max(peak, Math.Abs(data[i]));
            }
            if (peak > 1e-5f)
            {
                float g = 0.9f / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= g;
            }
            // 3 ms fade at both ends: no clicks
            int fade = Math.Min(data.Length / 2, 132);
            for (int i = 0; i < fade; i++)
            {
                float g = i / (float)fade;
                data[i] *= g;
                data[data.Length - 1 - i] *= g;
            }
            return data;
        }

        static float PolyBlep(double t, double dt)
        {
            if (t < dt) { t /= dt; return (float)(t + t - t * t - 1); }
            if (t > 1 - dt) { t = (t - 1) / dt; return (float)(t * t + t + t + 1); }
            return 0f;
        }

        static float Lerp(float a, float b, float k) => a + (b - a) * Math.Max(0f, Math.Min(1f, k));
        static float Attack(float k, float a) => Math.Min(1f, k / a);
        static float Release(float k, float r) => Math.Min(1f, (1f - k) / r);

        /// <summary>RBJ band-pass (0 dB peak gain).</summary>
        sealed class Biquad
        {
            float b0, b2, a1, a2, x1, x2, y1, y2;

            public void BandPass(int rate, float freq, float q)
            {
                freq = Math.Min(freq, rate * 0.45f);
                double w = 2 * Math.PI * freq / rate;
                double alpha = Math.Sin(w) / (2 * q);
                double a0 = 1 + alpha;
                b0 = (float)(alpha / a0);
                b2 = (float)(-alpha / a0);
                a1 = (float)(-2 * Math.Cos(w) / a0);
                a2 = (float)((1 - alpha) / a0);
            }

            public float Process(float x)
            {
                float y = b0 * x + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }
    }
}
