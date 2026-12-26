using System;
using PawfectPark.Core;
using PawfectPark.Util;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PawfectPark.UI
{
    /// <summary>Helpers that build uGUI elements in code with the game's look.</summary>
    public static class UiKit
    {
        public static readonly Color Cream = ColorUtil.Hex("#FFF8EC");
        public static readonly Color CreamDark = ColorUtil.Hex("#F3E6D0");
        public static readonly Color Ink = ColorUtil.Hex("#4A3428");
        public static readonly Color InkSoft = ColorUtil.Hex("#8A7262");
        public static readonly Color Orange = ColorUtil.Hex("#FF8A3D");
        public static readonly Color Green = ColorUtil.Hex("#4CBF6B");
        public static readonly Color Blue = ColorUtil.Hex("#4BA3F5");
        public static readonly Color Pink = ColorUtil.Hex("#FF6F91");
        public static readonly Color Purple = ColorUtil.Hex("#9B7BFF");
        public static readonly Color Gold = ColorUtil.Hex("#FFC93C");
        public static readonly Color Red = ColorUtil.Hex("#F25C54");
        public static readonly Color Disabled = ColorUtil.Hex("#D9CFC3");

        static Sprite rounded;

        /// <summary>9-sliced rounded rectangle.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 96, radius = 40;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ui_rounded" };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
                return rounded;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static Image Image(Transform parent, string name, Color color, Sprite sprite = null, bool sliced = false, float cornerScale = 1f)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = cornerScale;
            }
            else if (sprite != null)
            {
                img.preserveAspect = true;
            }
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Rounded panel with a soft drop shadow.</summary>
        public static Image Panel(Transform parent, string name, Color color, float cornerScale = 1f, bool shadow = true)
        {
            var img = Image(parent, name, color, Rounded, true, cornerScale);
            img.raycastTarget = true;
            if (shadow)
            {
                var s = img.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.25f, 0.15f, 0.1f, 0.22f);
                s.effectDistance = new Vector2(0, -6);
            }
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Bold)
        {
            var rt = Rect(parent, name);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button Button(Transform parent, string name, string label, Color color, Action onClick,
            out TextMeshProUGUI text, float fontSize = 34f, float cornerScale = 1.4f)
        {
            var img = Panel(parent, name, color, cornerScale);
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.9f);
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                Game.Audio?.Play(Audio.Sfx.Click);
                onClick?.Invoke();
            });
            img.gameObject.AddComponent<PressScale>();
            text = Text(img.transform, "Label", label, fontSize, Color.white);
            text.rectTransform.Stretch(8, 8, 4, 4);
            return btn;
        }

        public static Button Button(Transform parent, string name, string label, Color color, Action onClick, float fontSize = 34f)
            => Button(parent, name, label, color, onClick, out _, fontSize);

        /// <summary>Horizontal progress bar; returns the fill image (fillAmount 0..1).</summary>
        public static Image Bar(Transform parent, string name, Color back, Color fill)
        {
            var bg = Image(parent, name, back, Rounded, true, 3f);
            var f = Image(bg.transform, "Fill", fill, Rounded, true, 3f);
            f.type = UnityEngine.UI.Image.Type.Filled;
            f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            f.rectTransform.Stretch(4, 4, 4, 4);
            return f;
        }

        /// <summary>Full-screen dimmer that blocks clicks to the game behind it.</summary>
        public static Image Dimmer(Transform parent, string name)
        {
            var img = Image(parent, name, new Color(0.12f, 0.08f, 0.06f, 0.55f));
            img.raycastTarget = true;
            img.rectTransform.Stretch();
            return img;
        }
    }

    /// <summary>Small squash when a button is pressed.</summary>
    public sealed class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 target = Vector3.one;

        public void OnPointerDown(PointerEventData e) => target = Vector3.one * 0.94f;
        public void OnPointerUp(PointerEventData e) => target = Vector3.one;
        public void OnPointerExit(PointerEventData e) => target = Vector3.one;

        void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * 18f);
        }
    }

    /// <summary>Plays a pop-in animation whenever the object is enabled.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        float t;

        void OnEnable()
        {
            t = 0f;
            transform.localScale = Vector3.one * 0.6f;
        }

        void Update()
        {
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.3f);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, Ease.OutBack(t));
        }
    }
}
