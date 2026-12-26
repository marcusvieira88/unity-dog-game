using System.Collections.Generic;
using PawfectPark.Art;
using PawfectPark.Util;
using TMPro;
using UnityEngine;

namespace PawfectPark.Fx
{
    /// <summary>Pooled sprite particles, floating numbers and camera punch.</summary>
    public sealed class FxManager : MonoBehaviour
    {
        sealed class Particle
        {
            public SpriteRenderer Sr;
            public Vector3 Velocity;
            public float Life, MaxLife, Spin, Size, Gravity, Drag;
            public Color Color;
        }

        sealed class FloatText
        {
            public TextMeshPro Tmp;
            public float Life, MaxLife;
            public Vector3 Start;
            public float Size;
        }

        const int SortOrder = 30000;
        readonly List<Particle> active = new List<Particle>();
        readonly Stack<Particle> pool = new Stack<Particle>();
        readonly List<FloatText> texts = new List<FloatText>();
        readonly Stack<FloatText> textPool = new Stack<FloatText>();

        Camera cam;
        Vector3 camBase;
        float punch;

        static readonly Color[] ConfettiColors =
        {
            ColorUtil.Hex("#FF6F91"), ColorUtil.Hex("#FFC93C"), ColorUtil.Hex("#4BA3F5"),
            ColorUtil.Hex("#4CBF6B"), ColorUtil.Hex("#9B7BFF"), ColorUtil.Hex("#FF8A3D"),
        };

        public void Init(Camera camera)
        {
            cam = camera;
            camBase = cam.transform.position;
        }

        public void Hearts(Vector3 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Spawn(ProceduralShapes.Heart, ColorUtil.Hex(i % 3 == 0 ? "#FF8FAB" : "#FF5C8A"));
                p.Sr.transform.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0);
                p.Velocity = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.6f, 2.6f), 0);
                p.MaxLife = Random.Range(0.8f, 1.2f);
                p.Size = Random.Range(0.28f, 0.42f);
                p.Gravity = -0.6f;
                p.Drag = 1.2f;
                p.Spin = Random.Range(-40f, 40f);
            }
        }

        public void Sparkles(Vector3 pos, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Spawn(ProceduralShapes.Sparkle, Color.Lerp(color, Color.white, Random.value * 0.4f));
                p.Sr.transform.position = pos;
                float a = Random.Range(0f, Mathf.PI * 2f);
                float sp = Random.Range(2f, 4.5f);
                p.Velocity = new Vector3(Mathf.Cos(a) * sp, Mathf.Sin(a) * sp, 0);
                p.MaxLife = Random.Range(0.45f, 0.8f);
                p.Size = Random.Range(0.18f, 0.36f);
                p.Gravity = -2f;
                p.Drag = 3f;
                p.Spin = Random.Range(-200f, 200f);
            }
        }

        public void Confetti(int count)
        {
            if (cam == null) return;
            float h = cam.orthographicSize, w = h * cam.aspect;
            var c = cam.transform.position;
            for (int i = 0; i < count; i++)
            {
                var p = Spawn(ProceduralShapes.Box(2f, 0.3f), ConfettiColors[i % ConfettiColors.Length]);
                p.Sr.transform.position = new Vector3(c.x + Random.Range(-w, w), c.y + h + Random.Range(0.2f, 3f), 0);
                p.Velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-3f, -1f), 0);
                p.MaxLife = Random.Range(2.5f, 4f);
                p.Size = Random.Range(0.12f, 0.2f);
                p.Gravity = -1.5f;
                p.Drag = 0.6f;
                p.Spin = Random.Range(-360f, 360f);
            }
        }

        public void FloatingPoints(Vector3 pos, long amount, bool big)
        {
            FloatingText(pos, "+" + Fmt.Points(amount), big ? ColorUtil.Hex("#FFC93C") : ColorUtil.Hex("#FFFFFF"), big ? 1.35f : 0.9f);
        }

        public void FloatingText(Vector3 pos, string text, Color color, float size)
        {
            var ft = textPool.Count > 0 ? textPool.Pop() : CreateText();
            ft.Tmp.gameObject.SetActive(true);
            ft.Tmp.text = text;
            ft.Tmp.color = color;
            ft.Start = pos + new Vector3(Random.Range(-0.2f, 0.2f), 0, 0);
            ft.Life = 0f;
            ft.MaxLife = 1.1f;
            ft.Size = size;
            texts.Add(ft);
        }

        public void Punch(float amount) => punch = Mathf.Max(punch, amount);

        FloatText CreateText()
        {
            var go = new GameObject("FloatText");
            go.transform.SetParent(transform, false);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.fontSize = 6f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(70, 40, 30, 255);
            tmp.sortingOrder = SortOrder + 100;
            return new FloatText { Tmp = tmp };
        }

        Particle Spawn(Sprite sprite, Color color)
        {
            Particle p;
            if (pool.Count > 0) p = pool.Pop();
            else
            {
                var go = new GameObject("P");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SortOrder;
                p = new Particle { Sr = sr };
            }
            p.Sr.gameObject.SetActive(true);
            p.Sr.sprite = sprite;
            p.Color = color;
            p.Sr.color = color;
            p.Life = 0f;
            p.Sr.transform.rotation = Quaternion.identity;
            active.Add(p);
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var p = active[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife)
                {
                    p.Sr.gameObject.SetActive(false);
                    active.RemoveAt(i);
                    pool.Push(p);
                    continue;
                }
                float k = p.Life / p.MaxLife;
                p.Velocity += Vector3.up * (p.Gravity * dt);
                p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
                var t = p.Sr.transform;
                t.position += p.Velocity * dt;
                t.Rotate(0, 0, p.Spin * dt);
                float grow = k < 0.15f ? Ease.OutBack(k / 0.15f) : 1f;
                t.localScale = Vector3.one * (p.Size * grow);
                var c = p.Color;
                c.a *= k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f;
                p.Sr.color = c;
            }

            for (int i = texts.Count - 1; i >= 0; i--)
            {
                var ft = texts[i];
                ft.Life += dt;
                if (ft.Life >= ft.MaxLife)
                {
                    ft.Tmp.gameObject.SetActive(false);
                    texts.RemoveAt(i);
                    textPool.Push(ft);
                    continue;
                }
                float k = ft.Life / ft.MaxLife;
                ft.Tmp.transform.position = ft.Start + Vector3.up * (Ease.OutQuad(k) * 1.2f);
                float pop = k < 0.2f ? Ease.OutBack(k / 0.2f) : 1f;
                ft.Tmp.transform.localScale = Vector3.one * (ft.Size * pop);
                ft.Tmp.alpha = k > 0.65f ? 1f - (k - 0.65f) / 0.35f : 1f;
            }

            if (cam != null)
            {
                punch = Mathf.MoveTowards(punch, 0f, dt * 0.6f);
                var offset = punch > 0f ? (Vector3)(Random.insideUnitCircle * punch) : Vector3.zero;
                cam.transform.position = camBase + offset;
            }
        }
    }
}
