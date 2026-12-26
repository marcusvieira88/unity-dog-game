using System;
using System.Collections;
using PawfectPark.Art;
using PawfectPark.Data;
using PawfectPark.Util;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawfectPark.Dogs
{
    /// <summary>
    /// One dog in the park: wanders around, reacts to petting and performs tricks.
    /// All motion is procedural (rotations/offsets of the rig's joints).
    /// </summary>
    public sealed class DogController : MonoBehaviour
    {
        /// <summary>
        /// On-screen size for a breed. The range is compressed (toy ≈ 0.95, giant ≈ 1.64) so tiny dogs stay
        /// tappable and giants still fit in the park; the breeds' own proportions add the rest of the difference.
        /// </summary>
        public static float DisplayScale(BreedVisual v) => 0.62f + 0.72f * v.Scale;

        public BreedDefinition Breed { get; private set; }
        public DogRig Rig { get; private set; }
        public bool IsBusy => trickRoutine != null;
        public bool IsSelected { get; private set; }

        public Vector3 HeadWorldPosition => Rig.Head.position + Vector3.up * (Rig.HeadSize * 0.3f * DisplayScale(Breed.Visual));

        SortingGroup sortingGroup;
        Vector2 target;
        float idleTimer;
        bool walking;
        float facing = 1f;
        float turnAmount = 1f;          // animated -1..1 for smooth turning
        float walkPhase;
        float happyUntil;
        float nextBlink;
        float squashTime = -10f;
        Coroutine trickRoutine;
        Vector3 legBaseScale = Vector3.one;
        Vector3 headBasePos;
        float poseDepthScale = 1f;

        public void Init(BreedDefinition breed, Vector2 position, bool runIn)
        {
            Breed = breed;
            name = $"Dog_{breed.Name}";
            sortingGroup = gameObject.AddComponent<SortingGroup>();
            Rig = DogArtBuilder.Build(transform, breed.Visual, breed.Index);
            headBasePos = Rig.Head.localPosition;

            var col = gameObject.AddComponent<BoxCollider2D>();
            var b = Rig.LocalBounds;
            col.offset = b.center;
            col.size = b.size;

            nextBlink = Time.time + UnityEngine.Random.Range(1f, 4f);
            if (runIn)
            {
                transform.position = new Vector3(position.x < 0 ? -13f : 13f, position.y, 0f);
                facing = position.x < 0 ? 1f : -1f;
                turnAmount = facing;
                target = position;
                walking = true;
            }
            else
            {
                transform.position = position;
                facing = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                turnAmount = facing;
                PickIdle();
            }
            ApplyScale();
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            Rig.SelectionRing.gameObject.SetActive(selected);
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;
            bool happy = t < happyUntil;

            if (!IsBusy) UpdateWander(dt);

            // turning: squash scale.x through zero for a cheap "turn around"
            turnAmount = Mathf.MoveTowards(turnAmount, facing, dt * 7f);
            ApplyScale();

            // tail wag
            float wagSpeed = happy ? 20f : (walking ? 12f : 7f);
            float wagAmp = happy ? 32f : 16f;
            Rig.Tail.localRotation = Quaternion.Euler(0, 0, Rig.TailBaseAngle + Mathf.Sin(t * wagSpeed) * wagAmp);

            // breathing + squash after a pet
            float breathe = 1f + Mathf.Sin(t * 2.6f + Breed.Index) * 0.02f;
            float sq = t - squashTime;
            float squash = sq < 0.5f ? (1f - Ease.OutElastic(sq / 0.5f)) * 0.14f : 0f;
            Rig.Body.localScale = new Vector3(1f + squash, breathe - squash, 1f);
            if (!IsBusy)
                Rig.Pose.localScale = new Vector3(1f + squash * 0.6f, 1f - squash * 0.6f, 1f);

            // legs while walking
            if (!IsBusy)
            {
                float swing = walking ? Mathf.Sin(walkPhase) * 28f : 0f;
                SetLeg(0, swing); SetLeg(3, swing);
                SetLeg(1, -swing); SetLeg(2, -swing);
                float bob = walking ? Mathf.Abs(Mathf.Sin(walkPhase)) * 0.05f : 0f;
                Rig.Pose.localPosition = new Vector3(0, bob, 0);
                Rig.Head.localRotation = Quaternion.Euler(0, 0, walking ? Mathf.Sin(walkPhase * 0.5f) * 4f : Mathf.Sin(t * 1.3f + Breed.Index) * 3f);
            }

            // ears follow the head a bit
            float earWobble = Mathf.Sin(t * 9f) * (happy ? 8f : 0f) + (walking ? Mathf.Sin(walkPhase) * 5f : 0f);
            Rig.NearEar.localRotation = Quaternion.Euler(0, 0, Rig.NearEarBaseAngle + earWobble);
            Rig.FarEar.localRotation = Quaternion.Euler(0, 0, Rig.FarEarBaseAngle + earWobble * 0.7f);

            // blinking and happy face
            Rig.Tongue.gameObject.SetActive(happy || IsBusy);
            float eyeY = happy ? 0.45f : 1f;
            if (t > nextBlink)
            {
                eyeY = 0.1f;
                if (t > nextBlink + 0.12f) nextBlink = t + UnityEngine.Random.Range(2f, 5f);
            }
            if (!IsBusy || eyeY < 1f) Rig.Eye.localScale = new Vector3(1f, eyeY, 1f);

            sortingGroup.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 1000;
        }

        void UpdateWander(float dt)
        {
            if (walking)
            {
                Vector2 pos = transform.position;
                Vector2 delta = target - pos;
                float speed = (0.9f + DisplayScale(Breed.Visual) * 0.5f) * (Time.time < happyUntil ? 1.3f : 1f);
                if (delta.magnitude < 0.05f)
                {
                    PickIdle();
                    return;
                }
                facing = delta.x >= 0f ? 1f : -1f;
                Vector2 step = Vector2.ClampMagnitude(delta.normalized * speed * dt, delta.magnitude);
                transform.position = pos + step;
                walkPhase += dt * speed * 9f / Mathf.Max(0.5f, Breed.Visual.Scale);
            }
            else
            {
                idleTimer -= dt;
                if (idleTimer <= 0f) PickTarget();
            }
        }

        void PickIdle()
        {
            walking = false;
            idleTimer = UnityEngine.Random.Range(1.5f, 4.5f);
        }

        void PickTarget()
        {
            var r = YardManager.Bounds;
            Vector2 pos = transform.position;
            var dest = new Vector2(
                Mathf.Clamp(pos.x + UnityEngine.Random.Range(-5f, 5f), r.xMin, r.xMax),
                UnityEngine.Random.Range(r.yMin, r.yMax));
            target = dest;
            walking = true;
        }

        void ApplyScale()
        {
            // things lower on screen are closer to the camera → slightly bigger
            float depth = 1f + (-transform.position.y - 2f) * 0.07f;
            float s = DisplayScale(Breed.Visual) * depth * poseDepthScale;
            float turn = Mathf.Abs(turnAmount) < 0.15f ? 0.15f * Mathf.Sign(turnAmount == 0 ? 1 : turnAmount) : turnAmount;
            transform.localScale = new Vector3(s * turn, s, 1f);
        }

        void SetLeg(int i, float angle)
        {
            Rig.Legs[i].localRotation = Quaternion.Euler(0, 0, angle);
            Rig.Legs[i].localScale = legBaseScale;
        }

        // ------------------------------------------------------------------ interactions

        public void ReactToPet()
        {
            happyUntil = Time.time + 1.4f;
            if (!IsBusy) squashTime = Time.time;
            if (walking && UnityEngine.Random.value < 0.6f) PickIdle();
        }

        public void PerformTrick(TrickId id, Action onComplete)
        {
            if (IsBusy) return;
            walking = false;
            trickRoutine = StartCoroutine(TrickRoutine(id, onComplete));
        }

        IEnumerator TrickRoutine(TrickId id, Action onComplete)
        {
            happyUntil = Time.time + 0.5f;
            switch (id)
            {
                case TrickId.Sit: yield return Sit(1.1f, false); break;
                case TrickId.Paw: yield return Sit(1.5f, true); break;
                case TrickId.RollOver: yield return Roll(); break;
                case TrickId.Jump: yield return Jump(); break;
                case TrickId.Spin: yield return Spin(); break;
                case TrickId.PlayDead: yield return PlayDead(); break;
            }
            ResetPose();
            happyUntil = Time.time + 1.2f;
            trickRoutine = null;
            idleTimer = 1.5f;
            onComplete?.Invoke();
        }

        void ResetPose()
        {
            Rig.Pose.localPosition = Vector3.zero;
            Rig.Pose.localRotation = Quaternion.identity;
            Rig.Pose.localScale = Vector3.one;
            for (int i = 0; i < 4; i++) SetLeg(i, 0f);
            Rig.Shadow.localScale = Vector3.one;
            Rig.Eye.localScale = Vector3.one;
            Rig.Head.localPosition = headBasePos;
            Rig.Head.localScale = Vector3.one;
            Rig.Head.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// Moves the head so that, once the pose is flipped 180°, it rests on the ground beside the
        /// body facing away from it (k = 0 normal, 1 fully "lying on the back").
        /// </summary>
        void PlayDeadHead(float k)
        {
            float L = Rig.BodyLength, H = Rig.BodyHeight, D = Rig.HeadSize, y = Rig.BodyCenterY;
            var lying = new Vector3(L * 0.5f + D * 0.22f, y + H * 0.5f + 0.05f - D * 0.48f, 0f);
            Rig.Head.localPosition = Vector3.Lerp(headBasePos, lying, k);
            bool flipped = k > 0.5f;
            Rig.Head.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);
            Rig.Head.localRotation = Quaternion.Euler(0, 0, flipped ? 180f : 0f);
        }

        /// <summary>Rotates the pose around a pivot (canonical units) and adds an offset.</summary>
        void SetPose(float angle, Vector2 pivot, Vector2 offset, Vector2 scale)
        {
            var rot = Quaternion.Euler(0, 0, angle);
            Vector2 rp = rot * pivot;
            Rig.Pose.localRotation = rot;
            Rig.Pose.localPosition = (Vector3)(pivot - rp + offset);
            Rig.Pose.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        void SitAmount(float k)
        {
            float angle = 24f * k;
            var pivot = new Vector2(-Rig.BodyLength * 0.32f, 0.05f);
            SetPose(angle, pivot, Vector2.zero, Vector2.one);
            // back legs fold forward, front legs stay vertical and stretch to reach the ground
            Rig.Legs[1].localRotation = Quaternion.Euler(0, 0, -angle - 70f * k);
            Rig.Legs[3].localRotation = Quaternion.Euler(0, 0, -angle - 70f * k);
            Rig.Legs[1].localScale = Rig.Legs[3].localScale = new Vector3(1f, 1f - 0.35f * k, 1f);
            float lift = Rig.BodyLength * 0.62f * Mathf.Sin(angle * Mathf.Deg2Rad);
            float stretch = 1f + lift / Mathf.Max(0.2f, Rig.LegLength + Rig.BodyHeight * 0.12f);
            Rig.Legs[0].localRotation = Quaternion.Euler(0, 0, -angle);
            Rig.Legs[2].localRotation = Quaternion.Euler(0, 0, -angle);
            Rig.Legs[0].localScale = Rig.Legs[2].localScale = new Vector3(1f, stretch, 1f);
        }

        IEnumerator Sit(float hold, bool paw)
        {
            yield return Tween.Routine(0.25f, SitAmount, Ease.OutBack);
            if (paw)
            {
                float t = 0f;
                while (t < hold)
                {
                    float raise = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((hold - t) / 0.2f);
                    float wave = Mathf.Sin(t * 14f) * 12f * raise;
                    Rig.Legs[0].localRotation = Quaternion.Euler(0, 0, -24f + raise * 110f + wave);
                    Rig.Legs[0].localScale = Vector3.one;
                    t += Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(hold);
            }
            yield return Tween.Routine(0.2f, k => SitAmount(1f - k), Ease.InOutQuad);
        }

        IEnumerator Roll()
        {
            var pivot = new Vector2(0, Rig.BodyCenterY);
            float lift = Mathf.Max(0f, Rig.BodyLength * 0.55f - Rig.BodyCenterY + 0.15f);
            yield return Tween.Routine(0.9f, k =>
            {
                SetPose(-360f * k, pivot, new Vector2(0.25f * Ease.Bump(k), lift * Ease.Bump(k)), Vector2.one);
                for (int i = 0; i < 4; i++) SetLeg(i, Mathf.Sin(k * Mathf.PI) * (i < 2 ? 40f : -40f));
            }, Ease.InOutQuad);
        }

        IEnumerator Jump()
        {
            yield return Tween.Routine(0.15f, k => SetPose(0, Vector2.zero, Vector2.zero, new Vector2(1f + 0.1f * k, 1f - 0.15f * k)), Ease.OutQuad);
            float height = 1.4f;
            yield return Tween.Routine(0.6f, k =>
            {
                float y = 4f * height * k * (1f - k);
                float stretch = Ease.Bump(k) * 0.12f;
                SetPose(10f * Mathf.Cos(k * Mathf.PI), new Vector2(0, Rig.BodyCenterY), new Vector2(0, y), new Vector2(1f - stretch * 0.5f, 1f + stretch));
                for (int i = 0; i < 4; i++) SetLeg(i, (i % 2 == 0 ? 30f : -30f) * Ease.Bump(k));
                float s = 1f - Mathf.Clamp01(y / height) * 0.5f;
                Rig.Shadow.localScale = new Vector3(s, s, 1f);
            });
            yield return Tween.Routine(0.2f, k => SetPose(0, Vector2.zero, Vector2.zero,
                new Vector2(1f + 0.15f * (1f - k), 1f - 0.18f * (1f - k))), Ease.OutQuad);
        }

        IEnumerator Spin()
        {
            float startFacing = facing;
            yield return Tween.Routine(1.0f, k =>
            {
                float c = Mathf.Cos(k * Mathf.PI * 4f);
                turnAmount = startFacing * (Mathf.Abs(c) < 0.15f ? 0.15f * Mathf.Sign(c == 0 ? 1 : c) : c);
                facing = turnAmount;
                SetPose(0, Vector2.zero, new Vector2(0, Ease.Bump(k) * 0.35f), Vector2.one);
            }, Ease.InOutQuad);
            facing = startFacing;
            turnAmount = startFacing;
        }

        IEnumerator PlayDead()
        {
            var pivot = new Vector2(0, Rig.BodyCenterY);
            float down = -(Rig.BodyCenterY - Rig.BodyHeight * 0.5f) + 0.05f;
            // flop over
            yield return Tween.Routine(0.45f, k =>
            {
                SetPose(-180f * k, pivot, new Vector2(0, down * k + Ease.Bump(k) * 0.3f), Vector2.one);
                PlayDeadHead(k);
            }, Ease.OutQuad);
            // lie still with legs up and twitching
            float t = 0f;
            while (t < 1.6f)
            {
                for (int i = 0; i < 4; i++) SetLeg(i, Mathf.Sin(t * 22f + i * 1.7f) * (t > 0.9f ? 10f : 2f));
                Rig.Eye.localScale = new Vector3(1f, 0.1f, 1f);
                t += Time.deltaTime;
                yield return null;
            }
            // pop back up
            yield return Tween.Routine(0.4f, k =>
            {
                SetPose(-180f * (1f - k), pivot, new Vector2(0, down * (1f - k) + Ease.Bump(k) * 0.6f), Vector2.one);
                PlayDeadHead(1f - k);
            }, Ease.InOutQuad);
        }
    }
}
