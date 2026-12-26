using PawfectPark.Data;
using PawfectPark.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawfectPark.Art
{
    /// <summary>
    /// Small things that appear in the park during ball play and missions (bones, balls, holes, bushes, ducks…).
    /// Like everything else they are built from procedural shapes; no art files.
    /// </summary>
    public static class Props
    {
        /// <summary>Flat things on the ground (holes, puddles, snow) draw under the dogs.</summary>
        public const int GroundOrder = -920;

        public static Transform Bone(Vector2 pos, float size = 0.5f)
        {
            var root = Root("Bone", pos);
            var c = ColorUtil.Hex("#FBF3E0");
            var line = ColorUtil.Hex("#6B4A2E");
            Part(root, ProceduralShapes.Box(3.2f, 0.9f), new Vector2(0, 0), new Vector2(size * 1.06f, size * 0.36f), line, 0);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector2((i < 2 ? -1 : 1) * size * 0.5f, (i % 2 == 0 ? 1 : -1) * size * 0.13f);
                Part(root, ProceduralShapes.Circle, p, Vector2.one * size * 0.34f, line, 1);
                Part(root, ProceduralShapes.Circle, p, Vector2.one * size * 0.25f, c, 3);
            }
            Part(root, ProceduralShapes.Box(3.6f, 0.9f), Vector2.zero, new Vector2(size * 0.96f, size * 0.24f), c, 2);
            return root;
        }

        public static Transform Ball(Vector2 pos, float size = 0.34f)
        {
            var root = Root("Ball", pos);
            Part(root, ProceduralShapes.Circle, Vector2.zero, Vector2.one * size * 1.12f, ColorUtil.Hex("#7A3A1E"), 0);
            Part(root, ProceduralShapes.Circle, Vector2.zero, Vector2.one * size, ColorUtil.Hex("#D9F24B"), 1);
            Part(root, ProceduralShapes.Ring(0.82f), new Vector2(size * 0.3f, 0), new Vector2(size * 0.7f, size * 0.9f), Color.white, 2);
            return root;
        }

        public static Transform Key(Vector2 pos, float size = 0.45f)
        {
            var root = Root("Key", pos);
            var gold = ColorUtil.Hex("#F2C14E");
            Part(root, ProceduralShapes.Ring(0.5f), new Vector2(-size * 0.35f, 0), Vector2.one * size * 0.5f, gold, 1);
            Part(root, ProceduralShapes.Box(4f, 0.5f), new Vector2(size * 0.15f, 0), new Vector2(size * 0.7f, size * 0.14f), gold, 1);
            Part(root, ProceduralShapes.Box(0.8f, 0.4f), new Vector2(size * 0.42f, -size * 0.1f), new Vector2(size * 0.1f, size * 0.18f), gold, 1);
            return root;
        }

        public static Transform Hole(Vector2 pos, float width = 1.1f)
        {
            var root = Root("Hole", pos, ground: true);
            Part(root, ProceduralShapes.Circle, new Vector2(0, -0.02f), new Vector2(width * 1.35f, width * 0.42f), ColorUtil.Hex("#9A6A3C"), 0);
            Part(root, ProceduralShapes.Circle, Vector2.zero, new Vector2(width, width * 0.3f), ColorUtil.Hex("#3A2416"), 1);
            root.localScale = Vector3.zero; // grows while the digger digs
            return root;
        }

        public static Transform Bush(Vector2 pos, float size = 1.3f)
        {
            var root = Root("Bush", pos);
            var dark = ColorUtil.Hex("#3E8E3A");
            var light = ColorUtil.Hex("#5DB247");
            Part(root, ProceduralShapes.Circle, new Vector2(-size * 0.32f, size * 0.28f), Vector2.one * size * 0.7f, dark, 0);
            Part(root, ProceduralShapes.Circle, new Vector2(size * 0.32f, size * 0.3f), Vector2.one * size * 0.68f, dark, 0);
            Part(root, ProceduralShapes.Circle, new Vector2(0, size * 0.48f), Vector2.one * size * 0.78f, light, 1);
            Part(root, ProceduralShapes.Circle, new Vector2(-size * 0.12f, size * 0.62f), Vector2.one * size * 0.22f, ColorUtil.Hex("#E8556D"), 2);
            Part(root, ProceduralShapes.Circle, new Vector2(size * 0.22f, size * 0.5f), Vector2.one * size * 0.18f, ColorUtil.Hex("#E8556D"), 2);
            return root;
        }

        public static Transform Squirrel(Vector2 pos)
        {
            var root = Root("Squirrel", pos);
            var fur = ColorUtil.Hex("#B8652E");
            Part(root, ProceduralShapes.Circle, new Vector2(-0.22f, 0.32f), new Vector2(0.32f, 0.52f), ColorUtil.Hex("#D98A4E"), 0); // tail
            Part(root, ProceduralShapes.Circle, new Vector2(0, 0.16f), new Vector2(0.3f, 0.32f), fur, 1);
            Part(root, ProceduralShapes.Circle, new Vector2(0.1f, 0.36f), new Vector2(0.2f, 0.2f), fur, 2);
            Part(root, ProceduralShapes.Circle, new Vector2(0.15f, 0.39f), Vector2.one * 0.045f, Color.black, 3);
            return root;
        }

        public static Transform Crow(Vector2 pos)
        {
            var root = Root("Crow", pos);
            var black = ColorUtil.Hex("#2A2730");
            Part(root, ProceduralShapes.Circle, new Vector2(0, 0.2f), new Vector2(0.42f, 0.3f), black, 0);
            Part(root, ProceduralShapes.Circle, new Vector2(0.2f, 0.34f), Vector2.one * 0.2f, black, 1);
            Part(root, ProceduralShapes.Triangle, new Vector2(0.33f, 0.33f), new Vector2(0.12f, 0.08f), ColorUtil.Hex("#F2A93B"), 2, -90f);
            Part(root, ProceduralShapes.Circle, new Vector2(0.23f, 0.37f), Vector2.one * 0.04f, Color.white, 2);
            return root;
        }

        public static Transform Duck(Vector2 pos, float size = 1f)
        {
            var root = Root("Duck", pos);
            var yellow = ColorUtil.Hex("#FFD84D");
            Part(root, ProceduralShapes.Circle, new Vector2(0, 0.13f) * size, new Vector2(0.36f, 0.26f) * size, yellow, 0);
            Part(root, ProceduralShapes.Circle, new Vector2(0.14f, 0.3f) * size, Vector2.one * 0.18f * size, yellow, 1);
            Part(root, ProceduralShapes.Triangle, new Vector2(0.25f, 0.29f) * size, new Vector2(0.09f, 0.07f) * size, ColorUtil.Hex("#F28C28"), 2, -90f);
            Part(root, ProceduralShapes.Circle, new Vector2(0.17f, 0.33f) * size, Vector2.one * 0.035f * size, Color.black, 2);
            return root;
        }

        public static Transform Basket(Vector2 pos)
        {
            var root = Root("Basket", pos);
            var wicker = ColorUtil.Hex("#C8904E");
            Part(root, ProceduralShapes.Ring(0.82f), new Vector2(0, 0.42f), new Vector2(0.5f, 0.42f), ColorUtil.Hex("#8A5A2E"), 0);
            Part(root, ProceduralShapes.Box(1.6f, 0.4f), new Vector2(0, 0.2f), new Vector2(0.7f, 0.4f), wicker, 1);
            Part(root, ProceduralShapes.Box(6f, 0.5f), new Vector2(0, 0.36f), new Vector2(0.76f, 0.1f), ColorUtil.Hex("#E8556D"), 2);
            return root;
        }

        public static Transform Kite(Vector2 pos)
        {
            var root = Root("Kite", pos);
            Part(root, ProceduralShapes.Box(1f, 0.15f), Vector2.zero, Vector2.one * 0.5f, ColorUtil.Hex("#FF6F91"), 1, 45f);
            Part(root, ProceduralShapes.Box(1f, 0.15f), Vector2.zero, Vector2.one * 0.28f, ColorUtil.Hex("#FFC93C"), 2, 45f);
            Part(root, ProceduralShapes.Box(0.08f, 0.5f), new Vector2(0, -0.55f), new Vector2(0.03f, 0.7f), ColorUtil.Hex("#6B4A2E"), 0);
            return root;
        }

        public static Transform Tree(Vector2 pos)
        {
            var root = Root("Oak", pos);
            Part(root, ProceduralShapes.Box(0.25f, 0.3f), new Vector2(0, 1.2f), new Vector2(0.55f, 2.4f), ColorUtil.Hex("#8A5A34"), 0);
            Part(root, ProceduralShapes.Circle, new Vector2(-0.7f, 2.9f), Vector2.one * 1.7f, ColorUtil.Hex("#3E8E3A"), 1);
            Part(root, ProceduralShapes.Circle, new Vector2(0.7f, 3.0f), Vector2.one * 1.6f, ColorUtil.Hex("#3E8E3A"), 1);
            Part(root, ProceduralShapes.Circle, new Vector2(0, 3.6f), Vector2.one * 1.9f, ColorUtil.Hex("#5DB247"), 2);
            return root;
        }

        public static Transform Cart(Vector2 pos)
        {
            var root = Root("Cart", pos);
            Part(root, ProceduralShapes.Box(1.5f, 0.25f), new Vector2(0, 0.62f), new Vector2(1.5f, 1f), ColorUtil.Hex("#F7F2E8"), 0);
            Part(root, ProceduralShapes.Box(6f, 0.4f), new Vector2(0, 1.02f), new Vector2(1.5f, 0.24f), ColorUtil.Hex("#FF8FAB"), 1);
            Part(root, ProceduralShapes.Box(6f, 0.4f), new Vector2(0, 0.62f), new Vector2(1.5f, 0.12f), ColorUtil.Hex("#7CC8F2"), 1);
            foreach (var x in new[] { -0.48f, 0.48f })
            {
                Part(root, ProceduralShapes.Circle, new Vector2(x, 0.14f), Vector2.one * 0.36f, ColorUtil.Hex("#4A3428"), 2);
                Part(root, ProceduralShapes.Circle, new Vector2(x, 0.14f), Vector2.one * 0.14f, ColorUtil.Hex("#C8C2B8"), 3);
            }
            return root;
        }

        public static Transform Crate(Vector2 pos, float size = 0.42f)
        {
            var root = Root("Crate", pos);
            Part(root, ProceduralShapes.Box(1f, 0.2f), new Vector2(0, size * 0.5f), Vector2.one * size, ColorUtil.Hex("#C8904E"), 0);
            Part(root, ProceduralShapes.Box(1f, 0.2f), new Vector2(0, size * 0.5f), Vector2.one * size * 0.7f, ColorUtil.Hex("#DDA868"), 1);
            return root;
        }

        public static Transform Grate(Vector2 pos)
        {
            var root = Root("DrainCover", pos, ground: true);
            Part(root, ProceduralShapes.Circle, Vector2.zero, new Vector2(0.9f, 0.32f), ColorUtil.Hex("#6E737A"), 0);
            for (int i = -1; i <= 1; i++)
                Part(root, ProceduralShapes.Box(6f, 0.5f), new Vector2(0, i * 0.07f), new Vector2(0.6f, 0.035f), ColorUtil.Hex("#3A3D42"), 1);
            return root;
        }

        public static Transform Map(Vector2 pos)
        {
            var root = Root("Map", pos, ground: true);
            Part(root, ProceduralShapes.Box(1.5f, 0.15f), Vector2.zero, new Vector2(0.9f, 0.6f), ColorUtil.Hex("#F2DEB0"), 0);
            Part(root, ProceduralShapes.Box(6f, 0.5f), new Vector2(-0.1f, 0.05f), new Vector2(0.5f, 0.04f), ColorUtil.Hex("#B8652E"), 1, 20f);
            Part(root, ProceduralShapes.Sparkle, new Vector2(0.22f, -0.05f), Vector2.one * 0.2f, ColorUtil.Hex("#E8556D"), 2);
            return root;
        }

        public static Transform Chest(Vector2 pos)
        {
            var root = Root("Treasure", pos);
            Part(root, ProceduralShapes.Box(1.4f, 0.2f), new Vector2(0, 0.25f), new Vector2(0.7f, 0.5f), ColorUtil.Hex("#8A5A2E"), 0);
            Part(root, ProceduralShapes.Box(1.4f, 0.6f), new Vector2(0, 0.55f), new Vector2(0.7f, 0.22f), ColorUtil.Hex("#A86E3C"), 1);
            Part(root, ProceduralShapes.Box(0.4f, 0.2f), new Vector2(0, 0.25f), new Vector2(0.12f, 0.5f), ColorUtil.Hex("#F2C14E"), 2);
            Part(root, ProceduralShapes.Box(6f, 0.3f), new Vector2(0, 0.4f), new Vector2(0.7f, 0.06f), ColorUtil.Hex("#F2C14E"), 2);
            return root;
        }

        public static Transform Cone(Vector2 pos)
        {
            var root = Root("Cone", pos);
            Part(root, ProceduralShapes.Triangle, new Vector2(0, 0.25f), new Vector2(0.32f, 0.5f), ColorUtil.Hex("#FF8A3D"), 0);
            Part(root, ProceduralShapes.Box(4f, 0.4f), new Vector2(0, 0.24f), new Vector2(0.2f, 0.06f), Color.white, 1);
            return root;
        }

        public static Transform Sled(Vector2 pos)
        {
            var root = Root("Sled", pos);
            Part(root, ProceduralShapes.Box(4f, 0.4f), new Vector2(0, 0.18f), new Vector2(1.1f, 0.24f), ColorUtil.Hex("#E8556D"), 0);
            Part(root, ProceduralShapes.Box(10f, 0.5f), new Vector2(0, 0.03f), new Vector2(1.2f, 0.06f), ColorUtil.Hex("#4A3428"), 1);
            return root;
        }

        public static Transform Snow(Vector2 pos, float width)
        {
            var root = Root("Snow", pos, ground: true);
            for (int i = 0; i < 5; i++)
                Part(root, ProceduralShapes.Circle, new Vector2((i - 2) * width * 0.2f, (i % 2) * 0.08f), new Vector2(width * 0.38f, 0.5f), new Color(0.97f, 0.98f, 1f), i);
            return root;
        }

        public static Transform Puddle(Vector2 pos, float width)
        {
            var root = Root("Pond", pos, ground: true);
            Part(root, ProceduralShapes.Circle, Vector2.zero, new Vector2(width * 1.08f, width * 0.36f), ColorUtil.Hex("#B8D98A"), 0);
            Part(root, ProceduralShapes.Circle, Vector2.zero, new Vector2(width, width * 0.3f), ColorUtil.Hex("#6FB9E8"), 1);
            Part(root, ProceduralShapes.Circle, new Vector2(-width * 0.18f, width * 0.04f), new Vector2(width * 0.3f, width * 0.05f), ColorUtil.Hex("#B8E2F8"), 2);
            return root;
        }

        /// <summary>A tiny puppy, drawn with the dog builder at a third of a toy dog's size.</summary>
        public static Transform Puppy(Vector2 pos, BreedDefinition breed)
        {
            var root = Root("Puppy", pos);
            var rig = DogArtBuilder.Build(root, breed.Visual, breed.Index + 500);
            rig.Tongue.gameObject.SetActive(true);
            root.localScale = Vector3.one * 0.45f;
            return root;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Root(string name, Vector2 pos, bool ground = false)
        {
            var go = new GameObject("Prop_" + name);
            go.transform.position = pos;
            var group = go.AddComponent<SortingGroup>();
            if (ground) group.sortingOrder = GroundOrder;
            else go.AddComponent<DepthSort>();
            return go.transform;
        }

        static SpriteRenderer Part(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color, int order, float angle = 0f)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 0, angle);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            var shape = ProceduralShapes.ShapeSize(sprite);
            go.transform.localScale = new Vector3(size.x / shape.x, size.y / shape.y, 1f);
            return sr;
        }
    }

    /// <summary>Keeps a prop sorted with the dogs: lower on screen draws in front.</summary>
    public sealed class DepthSort : MonoBehaviour
    {
        SortingGroup group;
        /// <summary>Extra order on top of the depth, e.g. so a carried ball stays in front of its dog.</summary>
        public int Bias;

        void Awake() => group = GetComponent<SortingGroup>();

        void LateUpdate()
        {
            if (group != null) group.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 1000 + Bias;
        }
    }
}
