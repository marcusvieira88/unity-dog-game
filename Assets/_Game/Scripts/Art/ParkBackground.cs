using System.Collections.Generic;
using PawfectPark.Util;
using UnityEngine;

namespace PawfectPark.Art
{
    /// <summary>Builds the park scenery (sky, hills, trees, fence, grass) and animates clouds and grass.</summary>
    public sealed class ParkBackground : MonoBehaviour
    {
        sealed class Cloud { public Transform T; public float Speed; }
        sealed class Sway { public Transform T; public float Phase, Amp; }

        readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<Sway> sways = new List<Sway>();
        const float HalfWidth = 14f;

        public void Build()
        {
            var rng = new System.Random(42);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // sky
            var sky = Sprite("Sky", ProceduralShapes.Gradient("sky", ColorUtil.Hex("#62BDF6"), ColorUtil.Hex("#D9F3FF")), new Vector2(0, 2.4f), new Vector2(HalfWidth * 2.2f, 7.5f), Color.white, -1000);
            sky.drawMode = SpriteDrawMode.Simple;

            // sun with glow
            var sunPos = new Vector2(7.3f, 3.5f);
            Sprite("SunGlow2", ProceduralShapes.Circle, sunPos, Vector2.one * 4.2f, new Color(1f, 0.95f, 0.7f, 0.18f), -995);
            Sprite("SunGlow", ProceduralShapes.Circle, sunPos, Vector2.one * 2.6f, new Color(1f, 0.93f, 0.6f, 0.35f), -994);
            Sprite("Sun", ProceduralShapes.Circle, sunPos, Vector2.one * 1.5f, ColorUtil.Hex("#FFE07A"), -993);

            // clouds
            for (int i = 0; i < 6; i++)
            {
                float s = R(0.9f, 1.6f);
                var c = Sprite("Cloud", ProceduralShapes.Cloud, new Vector2(R(-HalfWidth, HalfWidth), R(1.8f, 4.6f)), new Vector2(2.2f, 1f) * s, new Color(1f, 1f, 1f, R(0.8f, 0.95f)), -990);
                clouds.Add(new Cloud { T = c.transform, Speed = R(0.12f, 0.35f) });
            }

            // far + mid hills
            Sprite("HillFar", ProceduralShapes.Hill(1), new Vector2(0, 0.35f), new Vector2(HalfWidth * 2.3f, 2.6f), ColorUtil.Hex("#B9E6A2"), -980);
            Sprite("HillMid", ProceduralShapes.Hill(2), new Vector2(1.5f, -0.25f), new Vector2(HalfWidth * 2.4f, 2.4f), ColorUtil.Hex("#98D383"), -970);

            // trees on the hills
            for (int i = 0; i < 9; i++)
            {
                float x = -HalfWidth + 1.5f + i * 3.2f + R(-0.8f, 0.8f);
                Tree(new Vector2(x, R(-0.1f, 0.5f)), R(0.7f, 1.1f), rng, -484 + i % 2); // slot → sorting order -968..-965
            }

            // ground
            Sprite("Ground", ProceduralShapes.Gradient("ground", ColorUtil.Hex("#8ED06C"), ColorUtil.Hex("#6DB654")), new Vector2(0, -3.3f), new Vector2(HalfWidth * 2.2f, 5.6f), Color.white, -950);
            // soft path
            Sprite("Path", ProceduralShapes.Circle, new Vector2(0, -2.3f), new Vector2(22f, 2.6f), new Color(1f, 0.95f, 0.75f, 0.18f), -948);

            // fence along the horizon
            var post = ColorUtil.Hex("#FFF1D6");
            for (float x = -HalfWidth; x <= HalfWidth; x += 1.35f)
                DogArtBuilder.Part(transform, "Post", ProceduralShapes.BoxFor(new Vector2(0.18f, 0.85f), 0.6f), new Vector2(0.18f, 0.85f), new Vector2(x, -0.42f), Vector2.zero, post, -470, 0.035f).gameObject.isStatic = true;
            DogArtBuilder.Part(transform, "Rail", ProceduralShapes.Box(8f, 0.6f), new Vector2(HalfWidth * 2.2f, 0.1f), new Vector2(0, -0.25f), Vector2.zero, post, -469, 0.03f);
            DogArtBuilder.Part(transform, "Rail", ProceduralShapes.Box(8f, 0.6f), new Vector2(HalfWidth * 2.2f, 0.1f), new Vector2(0, -0.55f), Vector2.zero, post, -469, 0.03f);

            // flowers and grass tufts
            var petals = new[] { ColorUtil.Hex("#FFFFFF"), ColorUtil.Hex("#FF9EC0"), ColorUtil.Hex("#FFD86B"), ColorUtil.Hex("#C9A7FF") };
            for (int i = 0; i < 34; i++)
            {
                var p = new Vector2(R(-HalfWidth, HalfWidth), R(-5.2f, -0.9f));
                Flower(p, petals[i % petals.Length], R(0.14f, 0.22f));
            }
            for (int i = 0; i < 60; i++)
            {
                var p = new Vector2(R(-HalfWidth, HalfWidth), R(-5.2f, -0.8f));
                float s = R(0.3f, 0.55f);
                var t = Sprite("Tuft", ProceduralShapes.GrassTuft, p, new Vector2(1.2f, 1f) * s, ColorUtil.Hex(i % 2 == 0 ? "#5FAE48" : "#69B852"), -930);
                var holder = new GameObject("TuftPivot").transform;
                holder.SetParent(transform, false);
                holder.localPosition = p - new Vector2(0, s * 0.5f);
                t.transform.SetParent(holder, true);
                sways.Add(new Sway { T = holder, Phase = R(0f, 6f), Amp = R(4f, 9f) });
            }
        }

        void Tree(Vector2 basePos, float s, System.Random rng, int order)
        {
            var trunk = ColorUtil.Hex("#9B6A43");
            var leaves = new[] { ColorUtil.Hex("#5DAF4E"), ColorUtil.Hex("#6BBE59"), ColorUtil.Hex("#4E9E44") };
            DogArtBuilder.Part(transform, "Trunk", ProceduralShapes.BoxFor(new Vector2(0.25f * s, 1.1f * s), 0.5f), new Vector2(0.25f * s, 1.1f * s), basePos + new Vector2(0, 0.55f * s), Vector2.zero, trunk, order, 0.04f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.6f;
                var off = new Vector2(Mathf.Cos(a) * 0.38f, Mathf.Sin(a) * 0.22f + 1.3f) * s;
                float r = (0.75f + 0.12f * (i % 2)) * s;
                DogArtBuilder.Part(transform, "Leaves", ProceduralShapes.Circle, new Vector2(r, r), basePos + off, Vector2.zero, leaves[i % 3], order, 0.04f);
            }
        }

        void Flower(Vector2 p, Color petal, float s)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Sprite("Petal", ProceduralShapes.Circle, p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * 0.45f, Vector2.one * s * 0.6f, petal, -935);
            }
            Sprite("FlowerCenter", ProceduralShapes.Circle, p, Vector2.one * s * 0.45f, ColorUtil.Hex("#FFB020"), -934);
        }

        SpriteRenderer Sprite(string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            var shape = sprite.texture.width == 2 // gradients have no padding
                ? (Vector2)sprite.bounds.size
                : ProceduralShapes.ShapeSize(sprite);
            go.transform.localScale = new Vector3(size.x / shape.x, size.y / shape.y, 1f);
            return sr;
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            foreach (var c in clouds)
            {
                var p = c.T.localPosition;
                p.x += c.Speed * dt;
                if (p.x > HalfWidth + 2f) p.x = -HalfWidth - 2f;
                c.T.localPosition = p;
            }
            foreach (var s in sways)
                s.T.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f + s.Phase) * s.Amp);
        }
    }
}
