using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace PawfectPark.Util
{
    /// <summary>Easing curves used by the procedural animations (t is 0..1).</summary>
    public static class Ease
    {
        public static float Linear(float t) => t;
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
        public static float InQuad(float t) => t * t;
        public static float InOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float OutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = 2f * Mathf.PI / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        /// <summary>0 → 1 → 0 bump.</summary>
        public static float Bump(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
    }

    /// <summary>Tiny coroutine-based tween helper (no third-party dependency).</summary>
    public static class Tween
    {
        public static Coroutine Run(MonoBehaviour host, float duration, Action<float> step,
            Func<float, float> ease = null, Action done = null, bool unscaled = false)
        {
            if (host == null || !host.isActiveAndEnabled) { step?.Invoke(1f); done?.Invoke(); return null; }
            return host.StartCoroutine(Routine(duration, step, ease ?? Ease.Linear, done, unscaled));
        }

        public static IEnumerator Routine(float duration, Action<float> step, Func<float, float> ease = null,
            Action done = null, bool unscaled = false)
        {
            ease ??= Ease.Linear;
            float t = 0f;
            while (t < duration)
            {
                step(ease(t / duration));
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            step(ease(1f));
            done?.Invoke();
        }
    }

    public static class Fmt
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>1,234 · 45.6K · 1.23M</summary>
        public static string Points(long v)
        {
            if (v < 100_000) return v.ToString("N0", Inv);
            if (v < 1_000_000) return (v / 1000d).ToString("0.#", Inv) + "K";
            return (v / 1_000_000d).ToString("0.##", Inv) + "M";
        }

        public static string Seconds(float s)
        {
            int total = Mathf.CeilToInt(s);
            return $"{total / 60}:{total % 60:00}";
        }
    }

    public static class ColorUtil
    {
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        public static Color Shade(Color c, float amount)
        {
            var r = Color.Lerp(c, Color.black, amount);
            r.a = c.a;
            return r;
        }

        public static Color Tint(Color c, float amount)
        {
            var r = Color.Lerp(c, Color.white, amount);
            r.a = c.a;
            return r;
        }

        public static Color WithAlpha(this Color c, float a) { c.a = a; return c; }
    }
}
