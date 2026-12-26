using System.Collections.Generic;
using UnityEngine;

namespace PawfectPark.Audio
{
    public enum Sfx { Pet, Trick, Reward, Unlock, LevelUp, Click }

    /// <summary>Tiny synthesiser: every sound effect is generated in code, no audio files.</summary>
    public sealed class AudioService : MonoBehaviour
    {
        const int Rate = 44100;
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource source;
        public bool Enabled { get; set; } = true;

        public void Init()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            clips[Sfx.Pet] = Make("pet", 0.12f, t => Sweep(t, 0.12f, 520f, 880f, Wave.Sine) * Env(t, 0.12f, 0.005f));
            clips[Sfx.Trick] = Make("trick", 0.28f, t => Sweep(t, 0.28f, 300f, 1100f, Wave.Triangle) * Env(t, 0.28f, 0.01f) * 0.6f);
            clips[Sfx.Reward] = Make("reward", 0.35f, t => Arp(t, new[] { 784f, 1046f }, 0.12f, Wave.Sine) * Env(t, 0.35f, 0.005f) * 0.7f);
            clips[Sfx.Unlock] = Make("unlock", 0.9f, t => Arp(t, new[] { 523f, 659f, 784f, 1046f }, 0.13f, Wave.Triangle) * Env(t, 0.9f, 0.01f) * 0.7f);
            clips[Sfx.LevelUp] = Make("levelup", 0.6f, t => Arp(t, new[] { 659f, 880f, 1318f }, 0.1f, Wave.Sine) * Env(t, 0.6f, 0.005f) * 0.7f);
            clips[Sfx.Click] = Make("click", 0.05f, t => Sweep(t, 0.05f, 900f, 600f, Wave.Sine) * Env(t, 0.05f, 0.002f) * 0.5f);
        }

        public void Play(Sfx sfx, float pitch = 1f)
        {
            if (!Enabled || source == null || !clips.TryGetValue(sfx, out var clip)) return;
            source.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            source.PlayOneShot(clip, 0.6f);
        }

        enum Wave { Sine, Triangle }

        static float Osc(float phase, Wave w)
        {
            if (w == Wave.Sine) return Mathf.Sin(phase * 2f * Mathf.PI);
            float f = phase - Mathf.Floor(phase);
            return 4f * Mathf.Abs(f - 0.5f) - 1f;
        }

        static float Sweep(float t, float dur, float from, float to, Wave w)
        {
            float k = t / dur;
            // integrate the frequency so the sweep is click-free
            float phase = from * t + (to - from) * 0.5f * k * t;
            return Osc(phase, w);
        }

        static float Arp(float t, float[] notes, float step, Wave w)
        {
            int i = Mathf.Min(notes.Length - 1, (int)(t / step));
            float local = t - i * step;
            float noteEnv = Mathf.Exp(-local * 9f);
            return Osc(notes[i] * t, w) * (0.4f + 0.6f * noteEnv);
        }

        static float Env(float t, float dur, float attack)
        {
            float a = Mathf.Clamp01(t / attack);
            float r = Mathf.Clamp01((dur - t) / (dur * 0.5f));
            return a * r * r;
        }

        static AudioClip Make(string name, float duration, System.Func<float, float> gen)
        {
            int n = Mathf.CeilToInt(duration * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen(i / (float)Rate), -1f, 1f) * 0.5f;
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
