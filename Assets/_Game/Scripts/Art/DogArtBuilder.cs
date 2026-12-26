using System.Collections.Generic;
using PawfectPark.Data;
using PawfectPark.Util;
using UnityEngine;

namespace PawfectPark.Art
{
    /// <summary>Transforms of a built dog that the animator drives.</summary>
    public sealed class DogRig
    {
        public Transform Root;        // ground point, never rotated by tricks
        public Transform Pose;        // rotated/offset by tricks
        public Transform Body, Head, Tail, NearEar, FarEar, Eye, Tongue, Shadow, SelectionRing;
        public Transform[] Legs;      // 0 near-front, 1 near-back, 2 far-front, 3 far-back
        public float BodyLength, BodyHeight, BodyCenterY, LegLength, HeadSize;
        public float TailBaseAngle, NearEarBaseAngle, FarEarBaseAngle;
        public Rect LocalBounds;      // in canonical units, relative to Root
    }

    /// <summary>
    /// Builds a cartoon dog (side view, facing right) out of procedural shapes.
    /// Each part is a joint transform holding an outline sprite and a fill sprite,
    /// so parts can be rotated around their joints by the animator.
    /// </summary>
    public static class DogArtBuilder
    {
        public const float OutlineWidth = 0.045f;
        static readonly Color OutlineInk = new Color(0.2f, 0.13f, 0.1f);

        // Sorting slots (outline = slot*2, fill = slot*2+1), all inside the dog's SortingGroup.
        const int SlotRing = 0, SlotShadow = 1, SlotTail = 2, SlotFarLeg = 3, SlotFarPaw = 4, SlotNeck = 4,
            SlotBelly = 4, SlotBody = 5, SlotPatch = 6, SlotChest = 7, SlotNearLeg = 8, SlotNearPaw = 9,
            SlotFarEar = 10, SlotFluff = 11, SlotHead = 12, SlotMask = 13, SlotTongue = 14, SlotSnout = 15,
            SlotBeard = 16, SlotNose = 17, SlotEye = 18, SlotEyeHi = 19, SlotBrow = 20, SlotNearEar = 21;

        public static Color OutlineOf(Color c)
        {
            var o = Color.Lerp(c, OutlineInk, 0.72f);
            o.a = c.a;
            return o;
        }

        public static DogRig Build(Transform parent, BreedVisual v, int seed)
        {
            var rng = new System.Random(seed * 7919 + 17);
            float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            var rig = new DogRig();
            var root = new GameObject("Rig").transform;
            root.SetParent(parent, false);
            rig.Root = root;

            float L = v.BodyLength, H = v.BodyHeight, leg = v.LegLength, D = v.HeadSize;
            float bodyY = leg + H * 0.38f;
            rig.BodyLength = L; rig.BodyHeight = H; rig.BodyCenterY = bodyY; rig.LegLength = leg; rig.HeadSize = D;

            Color prim = v.Primary, sec = v.SecondaryColor, pat = v.PatternColorOrDefault, earCol = v.EarColorOrDefault;
            Color farShade = ColorUtil.Shade(prim, 0.18f);
            bool tux = (v.Pattern & CoatPattern.Tuxedo) != 0;

            // ---- ground: selection ring + shadow (not part of the pose, stays on the floor)
            rig.SelectionRing = Part(root, "SelectionRing", ProceduralShapes.Ring(0.8f), new Vector2(L * 1.35f, 0.42f),
                new Vector2(0, 0.02f), Vector2.zero, new Color(1f, 1f, 1f, 0.85f), SlotRing, 0f);
            rig.SelectionRing.gameObject.SetActive(false);
            rig.Shadow = Part(root, "Shadow", ProceduralShapes.Circle, new Vector2(L * 1.15f, 0.24f),
                new Vector2(0, 0.02f), Vector2.zero, new Color(0f, 0f, 0f, 0.18f), SlotShadow, 0f);

            var pose = new GameObject("Pose").transform;
            pose.SetParent(root, false);
            rig.Pose = pose;

            // ---- tail
            var tailJoint = new Vector2(-L * 0.46f, bodyY + H * 0.22f);
            float tl = v.TailLength;
            switch (v.Tail)
            {
                case TailType.Whip:
                    rig.Tail = Part(pose, "Tail", ProceduralShapes.BoxFor(new Vector2(0.09f, tl), 1f), new Vector2(0.09f, tl), tailJoint, new Vector2(0, tl * 0.5f), prim, SlotTail, rot: 58f);
                    rig.TailBaseAngle = 58f;
                    break;
                case TailType.Fluffy:
                    rig.Tail = Part(pose, "Tail", ProceduralShapes.Circle, new Vector2(0.3f + v.Fluff * 0.12f, tl * 1.1f), tailJoint, new Vector2(0, tl * 0.48f), prim, SlotTail, rot: 34f);
                    rig.TailBaseAngle = 34f;
                    break;
                case TailType.Curly:
                    if (v.Fluff > 0.5f)
                        rig.Tail = Part(pose, "Tail", ProceduralShapes.Circle, new Vector2(0.42f, 0.42f), tailJoint, new Vector2(-0.04f, 0.22f), prim, SlotTail);
                    else
                        rig.Tail = Part(pose, "Tail", ProceduralShapes.Ring(0.45f), new Vector2(0.36f, 0.36f), tailJoint, new Vector2(-0.04f, 0.2f), prim, SlotTail);
                    rig.TailBaseAngle = 0f;
                    break;
                case TailType.Short:
                    rig.Tail = Part(pose, "Tail", ProceduralShapes.Circle, new Vector2(0.2f, 0.26f), tailJoint, new Vector2(0, 0.1f), prim, SlotTail, rot: 25f);
                    rig.TailBaseAngle = 25f;
                    break;
                default:
                    rig.Tail = Part(pose, "Tail", ProceduralShapes.BoxFor(new Vector2(0.14f, tl), 1f), new Vector2(0.14f, tl), tailJoint, new Vector2(0, tl * 0.5f), prim, SlotTail, rot: 38f);
                    rig.TailBaseAngle = 38f;
                    break;
            }

            // ---- legs
            float legW = 0.2f * v.LegThickness;
            float jointY = leg + H * 0.12f;
            float legH = jointY + legW * 0.2f;
            float fx = L * 0.32f, bx = -L * 0.3f;
            rig.Legs = new Transform[4];
            Color farPaw = tux ? ColorUtil.Shade(sec, 0.15f) : farShade;
            Color nearPaw = tux ? sec : prim;
            rig.Legs[2] = Leg(pose, "FarFront", new Vector2(fx + 0.1f, jointY), legW, legH, farShade, farPaw, SlotFarLeg, SlotFarPaw);
            rig.Legs[3] = Leg(pose, "FarBack", new Vector2(bx + 0.1f, jointY), legW, legH, farShade, farPaw, SlotFarLeg, SlotFarPaw);

            // ---- neck + belly fluff (behind the body)
            Part(pose, "Neck", ProceduralShapes.BoxFor(new Vector2(D * 0.5f, 0.6f), 1f), new Vector2(D * 0.5f, 0.6f),
                new Vector2(L * 0.36f, bodyY + H * 0.36f), Vector2.zero, prim, SlotNeck, rot: -22f);
            if (v.Fluff > 0.45f)
            {
                int n = 5;
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(-L * 0.36f, L * 0.3f, i / (n - 1f));
                    float r = 0.16f + v.Fluff * 0.08f;
                    Part(pose, "Belly", ProceduralShapes.Circle, new Vector2(r, r), new Vector2(x, bodyY - H * 0.42f), Vector2.zero, prim, SlotBelly);
                }
            }

            // ---- body + markings
            rig.Body = Part(pose, "Body", ProceduralShapes.BoxFor(new Vector2(L, H), 0.95f), new Vector2(L, H), new Vector2(0, bodyY), Vector2.zero, prim, SlotBody);
            var body = rig.Body;
            if ((v.Pattern & CoatPattern.Saddle) != 0)
                Fill(body, "Saddle", ProceduralShapes.Circle, new Vector2(L * 0.62f, H * 0.5f), new Vector2(-L * 0.06f, H * 0.2f), pat, SlotPatch);
            if ((v.Pattern & CoatPattern.Patches) != 0)
            {
                Fill(body, "Patch", ProceduralShapes.Circle, new Vector2(L * 0.38f, H * 0.6f), new Vector2(-L * 0.24f, H * 0.08f), pat, SlotPatch);
                Fill(body, "Patch", ProceduralShapes.Circle, new Vector2(L * 0.2f, H * 0.34f), new Vector2(L * 0.12f, H * 0.18f), pat, SlotPatch);
            }
            if ((v.Pattern & CoatPattern.Spots) != 0)
            {
                for (int i = 0; i < 9; i++)
                {
                    float r = Rand(0.07f, 0.12f);
                    Fill(body, "Spot", ProceduralShapes.Circle, new Vector2(r, r * Rand(0.85f, 1.1f)),
                        new Vector2(Rand(-L * 0.4f, L * 0.36f), Rand(-H * 0.28f, H * 0.32f)), pat, SlotPatch);
                }
            }
            if ((v.Pattern & CoatPattern.Merle) != 0)
            {
                for (int i = 0; i < 7; i++)
                {
                    var c = pat; c.a = Rand(0.65f, 0.95f);
                    Fill(body, "Merle", ProceduralShapes.Circle, new Vector2(Rand(0.14f, 0.26f), Rand(0.1f, 0.2f)),
                        new Vector2(Rand(-L * 0.38f, L * 0.3f), Rand(-H * 0.2f, H * 0.3f)), c, SlotPatch, Rand(-30f, 30f));
                }
            }
            if ((v.Pattern & CoatPattern.Brindle) != 0)
            {
                var c = pat; c.a = 0.5f;
                for (int i = 0; i < 7; i++)
                    Fill(body, "Stripe", ProceduralShapes.BoxFor(new Vector2(0.05f, H * 0.55f), 1f), new Vector2(0.05f, H * 0.55f),
                        new Vector2(Mathf.Lerp(-L * 0.36f, L * 0.24f, i / 6f), H * 0.05f), c, SlotPatch, 14f);
            }
            if ((v.Pattern & (CoatPattern.Chest | CoatPattern.Tuxedo)) != 0)
                Fill(body, "Chest", ProceduralShapes.Circle, new Vector2(L * 0.3f, H * 0.7f), new Vector2(L * 0.32f, -H * 0.06f), sec, SlotChest);

            if (v.Fluff > 0.35f)
            {
                Color chestFur = (v.Pattern & (CoatPattern.Chest | CoatPattern.Tuxedo)) != 0 ? sec : prim;
                for (int i = 0; i < 3; i++)
                {
                    float r = 0.2f + v.Fluff * 0.1f;
                    Part(pose, "ChestFluff", ProceduralShapes.Circle, new Vector2(r, r),
                        new Vector2(L * 0.44f + i * 0.02f, bodyY + H * 0.28f - i * H * 0.28f), Vector2.zero, chestFur, SlotChest);
                }
            }

            rig.Legs[0] = Leg(pose, "NearFront", new Vector2(fx, jointY), legW, legH, prim, nearPaw, SlotNearLeg, SlotNearPaw);
            rig.Legs[1] = Leg(pose, "NearBack", new Vector2(bx, jointY), legW, legH, prim, nearPaw, SlotNearLeg, SlotNearPaw);

            // ---- head
            var headPos = new Vector2(L * 0.44f, bodyY + H * 0.42f + D * 0.28f);
            var head = new GameObject("Head").transform;
            head.SetParent(pose, false);
            head.localPosition = headPos;
            rig.Head = head;

            rig.FarEar = Ear(head, v, D, ColorUtil.Shade(earCol, 0.2f), true, out rig.FarEarBaseAngle);

            if (v.Fluff > 0.3f)
            {
                int n = 10;
                float r = D * (0.22f + v.Fluff * 0.12f);
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(40f, 330f, i / (n - 1f)) * Mathf.Deg2Rad;
                    Part(head, "Fluff", ProceduralShapes.Circle, new Vector2(r, r),
                        new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * D * 0.44f, Vector2.zero, prim, SlotFluff);
                }
            }

            Part(head, "Skull", ProceduralShapes.Circle, new Vector2(D, D * 0.94f), Vector2.zero, Vector2.zero, prim, SlotHead);

            if ((v.Pattern & CoatPattern.Mask) != 0)
                Fill(head, "Mask", ProceduralShapes.Circle, new Vector2(D * 0.56f, D * 0.5f), new Vector2(D * 0.12f, D * 0.03f), pat, SlotMask);
            if (v.Wrinkles)
            {
                var wc = ColorUtil.Shade(prim, 0.28f);
                for (int i = 0; i < 2; i++)
                    Fill(head, "Wrinkle", ProceduralShapes.BoxFor(new Vector2(D * 0.24f, 0.035f), 1f), new Vector2(D * 0.24f, 0.035f),
                        new Vector2(D * 0.02f, D * (0.3f - i * 0.08f)), wc, SlotMask, -8f);
            }
            // cheek blush
            Fill(head, "Blush", ProceduralShapes.Circle, new Vector2(D * 0.18f, D * 0.11f), new Vector2(D * 0.12f, -D * 0.14f),
                new Color(1f, 0.45f, 0.5f, 0.28f), SlotMask);

            float sl = v.SnoutLength + D * 0.32f;
            float sh = v.SnoutHeight * (D / 0.85f);
            var snoutCenter = new Vector2(D * 0.1f + sl * 0.5f, -D * 0.14f);
            Color snoutCol = v.MuzzleLight ? sec : ((v.Pattern & CoatPattern.Mask) != 0 ? Color.Lerp(pat, prim, 0.3f) : prim);

            rig.Tongue = Part(head, "Tongue", ProceduralShapes.BoxFor(new Vector2(0.11f, 0.2f), 1f), new Vector2(0.11f * D / 0.85f, 0.2f * D / 0.85f),
                new Vector2(snoutCenter.x + sl * 0.12f, snoutCenter.y - sh * 0.45f), new Vector2(0, -0.06f), v.Tongue, SlotTongue);
            rig.Tongue.gameObject.SetActive(false);

            Part(head, "Snout", ProceduralShapes.BoxFor(new Vector2(sl, sh), 1f), new Vector2(sl, sh), snoutCenter, Vector2.zero, snoutCol, SlotSnout);
            if (v.Beard)
                Part(head, "Beard", ProceduralShapes.Circle, new Vector2(sl * 0.8f, sh * 0.9f),
                    new Vector2(snoutCenter.x + sl * 0.08f, snoutCenter.y - sh * 0.42f), Vector2.zero, sec, SlotBeard);

            float k = D / 0.85f;
            Fill(head, "Nose", ProceduralShapes.Circle, new Vector2(0.16f * k, 0.12f * k),
                new Vector2(D * 0.1f + sl - 0.05f * k, snoutCenter.y + sh * 0.28f), v.Nose, SlotNose);

            var eyePos = new Vector2(D * 0.2f, D * 0.1f);
            rig.Eye = new GameObject("Eye").transform;
            rig.Eye.SetParent(head, false);
            rig.Eye.localPosition = eyePos;
            Fill(rig.Eye, "Iris", ProceduralShapes.Circle, new Vector2(0.13f * k, 0.15f * k), Vector2.zero, v.Eye, SlotEye);
            if (v.Eye.grayscale > 0.25f)
                Fill(rig.Eye, "Pupil", ProceduralShapes.Circle, new Vector2(0.07f * k, 0.08f * k), new Vector2(0.01f, 0f), new Color(0.1f, 0.08f, 0.08f), SlotEye);
            Fill(rig.Eye, "Shine", ProceduralShapes.Circle, new Vector2(0.05f * k, 0.05f * k), new Vector2(0.025f * k, 0.035f * k), Color.white, SlotEyeHi);

            if (v.Brows)
                Fill(head, "Brow", ProceduralShapes.BoxFor(new Vector2(0.22f * k, 0.07f * k), 1f), new Vector2(0.22f * k, 0.07f * k),
                    eyePos + new Vector2(0.02f, 0.13f * k), ColorUtil.Tint(sec, 0.2f), SlotBrow, -12f);

            rig.NearEar = Ear(head, v, D, earCol, false, out rig.NearEarBaseAngle);

            // ---- bounds (canonical units, used for colliders and portraits)
            float left = -L * 0.5f - (v.Tail == TailType.Whip || v.Tail == TailType.Straight ? tl * 0.6f : 0.25f);
            float right = headPos.x + D * 0.1f + sl + 0.05f;
            float earTop = v.Ear == EarType.Pointy || v.Ear == EarType.Bat ? v.EarSize * 0.7f : 0.1f;
            float top = headPos.y + D * 0.47f + earTop;
            rig.LocalBounds = Rect.MinMaxRect(left, 0f, right, top);
            return rig;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Leg(Transform parent, string name, Vector2 joint, float w, float h, Color col, Color pawCol, int slotLeg, int slotPaw)
        {
            var t = Part(parent, name, ProceduralShapes.BoxFor(new Vector2(w, h), 1f), new Vector2(w, h), joint, new Vector2(0, -h * 0.5f), col, slotLeg);
            Part(t, "Paw", ProceduralShapes.Circle, new Vector2(w * 1.4f, w * 0.78f), new Vector2(0.03f, -h + w * 0.32f), Vector2.zero, pawCol, slotPaw);
            return t;
        }

        static Transform Ear(Transform head, BreedVisual v, float D, Color col, bool far, out float baseAngle)
        {
            float es = v.EarSize;
            float back = far ? -0.2f : 0f;
            string name = far ? "FarEar" : "NearEar";
            int slot = far ? SlotFarEar : SlotNearEar;
            switch (v.Ear)
            {
                case EarType.Pointy:
                    baseAngle = far ? 6f : 18f;
                    return Part(head, name, ProceduralShapes.Triangle, new Vector2(es * 0.6f, es * 0.8f), new Vector2(-D * 0.1f + back, D * 0.32f), new Vector2(0, es * 0.32f), col, slot, rot: baseAngle);
                case EarType.Bat:
                    baseAngle = far ? 8f : 26f;
                    return Part(head, name, ProceduralShapes.Triangle, new Vector2(es * 0.72f, es * 0.75f), new Vector2(-D * 0.1f + back, D * 0.3f), new Vector2(0, es * 0.3f), col, slot, rot: baseAngle);
                case EarType.Rounded:
                    baseAngle = 0f;
                    return Part(head, name, ProceduralShapes.Circle, new Vector2(es * 0.6f, es * 0.55f), new Vector2(-D * 0.1f + back, D * 0.36f), new Vector2(0, es * 0.1f), col, slot);
                case EarType.Folded:
                    baseAngle = far ? -40f : -58f;
                    return Part(head, name, ProceduralShapes.Triangle, new Vector2(es * 0.62f, es * 0.72f), new Vector2(-D * 0.02f + back, D * 0.36f), new Vector2(0, es * 0.26f), col, slot, rot: baseAngle);
                default: // Floppy
                    baseAngle = far ? -4f : -12f;
                    return Part(head, name, ProceduralShapes.Circle, new Vector2(es * 0.42f, es), new Vector2(-D * 0.14f + back * 0.6f, D * 0.3f), new Vector2(0, -es * 0.4f), col, slot, rot: baseAngle);
            }
        }

        /// <summary>A part with outline + fill under a joint transform.</summary>
        public static Transform Part(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 jointPos,
            Vector2 visualOffset, Color fill, int slot, float outline = OutlineWidth, float rot = 0f)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = jointPos;
            joint.localRotation = Quaternion.Euler(0, 0, rot);
            var shape = ProceduralShapes.ShapeSize(sprite);

            if (outline > 0f)
            {
                var o = Renderer(joint, "o", sprite, OutlineOf(fill), slot * 2);
                o.transform.localPosition = visualOffset;
                o.transform.localScale = new Vector3((size.x + 2f * outline) / shape.x, (size.y + 2f * outline) / shape.y, 1f);
            }
            var f = Renderer(joint, "f", sprite, fill, slot * 2 + 1);
            f.transform.localPosition = visualOffset;
            f.transform.localScale = new Vector3(size.x / shape.x, size.y / shape.y, 1f);
            return joint;
        }

        /// <summary>A fill-only decoration (markings, eyes, nose).</summary>
        static Transform Fill(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 pos, Color color, int slot, float rot = 0f)
        {
            var shape = ProceduralShapes.ShapeSize(sprite);
            var r = Renderer(parent, name, sprite, color, slot * 2 + 1);
            r.transform.localPosition = pos;
            r.transform.localRotation = Quaternion.Euler(0, 0, rot);
            r.transform.localScale = new Vector3(size.x / shape.x, size.y / shape.y, 1f);
            return r.transform;
        }

        static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static void SetAllRenderers(Transform root, List<SpriteRenderer> into)
        {
            into.Clear();
            root.GetComponentsInChildren(true, into);
        }
    }
}
