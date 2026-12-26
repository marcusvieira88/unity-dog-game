using System.Collections;
using System.Collections.Generic;
using PawfectPark.Audio;
using PawfectPark.Core;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Dogs
{
    public enum Interaction { SniffHello, BarkChat, Chase, Cuddle, ButtSniff, Squabble }

    /// <summary>Pure rules behind dog interactions, kept apart so they can be unit tested.</summary>
    public static class SocialRules
    {
        static readonly (Interaction kind, float weight)[] Weights =
        {
            (Interaction.SniffHello, 0.22f), (Interaction.BarkChat, 0.18f), (Interaction.Chase, 0.2f),
            (Interaction.Cuddle, 0.15f), (Interaction.ButtSniff, 0.15f), (Interaction.Squabble, 0.1f),
        };

        /// <summary>Picks an interaction from a roll in [0, 1).</summary>
        public static Interaction Pick(float roll)
        {
            float acc = 0f;
            foreach (var (kind, w) in Weights)
            {
                acc += w;
                if (roll < acc) return kind;
            }
            return Weights[Weights.Length - 1].kind;
        }

        public static string Label(Interaction kind)
        {
            switch (kind)
            {
                case Interaction.SniffHello: return "Hello, friend!";
                case Interaction.BarkChat: return "Chatty pals!";
                case Interaction.Chase: return "Zoomies!";
                case Interaction.ButtSniff: return "Sniff sniff!";
                case Interaction.Squabble: return "Friends again!";
                default: return "Best buds!";
            }
        }

        /// <summary>What a bark looks like in the speech bubble: toy dogs yip, giants WOOF.</summary>
        public static string BarkWord(SizeTier tier)
        {
            switch (tier)
            {
                case SizeTier.Toy: return "Yip!";
                case SizeTier.Small: return "Yap!";
                case SizeTier.Medium: return "Arf!";
                case SizeTier.Large: return "Woof!";
                default: return "WOOF!";
            }
        }

        /// <summary>
        /// Where a dog being chased runs to: <paramref name="distance"/> away from the chaser's side,
        /// or back past the chaser when it is cornered against the fence.
        /// </summary>
        public static Vector2 FleeSpot(Vector2 runner, Vector2 chaser, float distance, float y, Rect bounds)
        {
            float dir = runner.x >= chaser.x ? 1f : -1f;
            float minX = bounds.xMin + 0.5f, maxX = bounds.xMax - 0.5f;
            float x = runner.x + dir * distance;
            if (x < minX || x > maxX)
            {
                x = Mathf.Clamp(x, minX, maxX);
                if (Mathf.Abs(x - runner.x) < 2.5f) x = Mathf.Clamp(runner.x - dir * distance, minX, maxX); // cornered: dodge back
            }
            return new Vector2(x, Mathf.Clamp(y, bounds.yMin, bounds.yMax));
        }

        /// <summary>
        /// Where a dog stands to sniff another dog's bottom: just behind it (the side opposite to
        /// <paramref name="targetFacing"/>, +1 = looking right), close enough for a nose to reach.
        /// <paramref name="fits"/> is false when the fence is in the way, and the spot is then clamped inside the park.
        /// </summary>
        public static Vector2 BehindSpot(Vector2 target, float targetFacing, float halfTarget, float halfSniffer, Rect bounds, out bool fits)
        {
            float dir = targetFacing >= 0f ? 1f : -1f;
            float x = target.x - dir * (halfTarget + halfSniffer) * 0.8f;
            fits = x >= bounds.xMin + 0.2f && x <= bounds.xMax - 0.2f;
            return new Vector2(Mathf.Clamp(x, bounds.xMin + 0.2f, bounds.xMax - 0.2f), Mathf.Clamp(target.y - 0.05f, bounds.yMin, bounds.yMax));
        }

        /// <summary>
        /// Where two dogs should stand to meet: face to face around their midpoint, with
        /// <paramref name="closeness"/> × their half widths between them, kept inside the park.
        /// Returns (left spot, right spot).
        /// </summary>
        public static (Vector2 left, Vector2 right) MeetSpots(Vector2 a, Vector2 b, float halfA, float halfB, float closeness, Rect bounds)
        {
            bool aLeft = a.x <= b.x;
            float halfLeft = aLeft ? halfA : halfB, halfRight = aLeft ? halfB : halfA;
            float gap = (halfLeft + halfRight) * closeness;
            var mid = (a + b) * 0.5f;
            mid.x = Mathf.Clamp(mid.x, bounds.xMin + gap * 0.5f, bounds.xMax - gap * 0.5f);
            mid.y = Mathf.Clamp(mid.y, bounds.yMin, bounds.yMax);
            // the smaller dog stands a little in front (lower on screen) so the big one never hides it
            float frontShift = halfLeft <= halfRight ? -0.1f : 0.1f;
            var left = new Vector2(mid.x - gap * 0.5f, Mathf.Clamp(mid.y + frontShift, bounds.yMin, bounds.yMax));
            var right = new Vector2(mid.x + gap * 0.5f, Mathf.Clamp(mid.y - frontShift, bounds.yMin, bounds.yMax));
            return (left, right);
        }
    }

    /// <summary>
    /// Makes idle dogs in the park play together every few seconds (sniff hello, bark back and
    /// forth, chase each other, cuddle up) and lets a nearby dog copy a trick it just saw.
    /// The player always wins: petting is fine, but asking for a trick ends the interaction.
    /// </summary>
    public sealed class DogSocial : MonoBehaviour
    {
        YardManager yard;
        Coroutine current;
        DogController dogA, dogB;
        float nextAt;
        Rect? zone;           // where the two dogs are playing; other dogs keep out of it
        float nextClear;

        public bool IsPlaying => current != null;
        public Interaction? CurrentKind { get; private set; }

        public void Init(YardManager owner)
        {
            yard = owner;
            nextAt = Time.time + Random.Range(4f, 7f);
        }

        void OnEnable() => GameEvents.TrickPerformed += OnTrickPerformed;
        void OnDisable() => GameEvents.TrickPerformed -= OnTrickPerformed;

        void Update()
        {
            if (yard == null) return;
            if (current != null)
            {
                if (zone.HasValue && Time.time >= nextClear) { ClearZone(); nextClear = Time.time + 0.3f; }
                return;
            }
            if (Time.time < nextAt) return;
            nextAt = Time.time + Random.Range(GameBalance.SocialMinGapSeconds, GameBalance.SocialMaxGapSeconds);
            if (Game.Ui != null && Game.Ui.IsModalOpen) return;
            if (MissionRunner.IsRunning) return;

            var free = Available();
            if (free.Count < 2) return;
            var a = free[Random.Range(0, free.Count)];
            free.Remove(a);
            var b = free[Random.Range(0, free.Count)];
            Begin(a, b, SocialRules.Pick(Random.value));
        }

        /// <summary>Starts an interaction right away (also used by tests).</summary>
        public bool Begin(DogController a, DogController b, Interaction kind)
        {
            if (current != null || a == null || b == null || a == b) return false;
            if (!a.IsAvailableForSocial || !b.IsAvailableForSocial) return false;
            dogA = a; dogB = b;
            CurrentKind = kind;
            foreach (var d in new[] { a, b })
            {
                d.SetScripted(true);
                d.Interrupted += OnInterrupted;
            }
            current = StartCoroutine(Run(a, b, kind));
            return true;
        }

        /// <summary>Stops the interaction if <paramref name="dog"/> is part of it (or always, if null).</summary>
        public void Abort(DogController dog = null)
        {
            if (current == null) return;
            if (dog != null && dog != dogA && dog != dogB) return;
            StopCoroutine(current);
            End();
        }

        void OnInterrupted(DogController dog) => Abort(dog);

        void End()
        {
            current = null;
            CurrentKind = null;
            zone = null;
            if (dogA != null) dogA.SetScripted(false);
            if (dogB != null) dogB.SetScripted(false);
            dogA = dogB = null;
        }

        List<DogController> Available()
        {
            var list = new List<DogController>();
            foreach (var d in yard.Dogs) if (d != null && d.IsAvailableForSocial) list.Add(d);
            return list;
        }

        // ------------------------------------------------------------------ interactions

        IEnumerator Run(DogController a, DogController b, Interaction kind)
        {
            switch (kind)
            {
                case Interaction.SniffHello: yield return SniffHello(a, b); break;
                case Interaction.BarkChat: yield return BarkChat(a, b); break;
                case Interaction.Chase: yield return Chase(a, b); break;
                case Interaction.ButtSniff: yield return ButtSniff(a, b); break;
                case Interaction.Squabble: yield return Squabble(a, b); break;
                default: yield return Cuddle(a, b); break;
            }
            Game.Flow?.Playtime(a, b, SocialRules.Label(kind));
            End();
        }

        IEnumerator Meet(DogController a, DogController b, float closeness, float speed = 1f)
        {
            var (left, right) = SocialRules.MeetSpots(a.Position, b.Position, a.HalfWidth, b.HalfWidth, closeness, YardManager.Bounds);
            bool aLeft = a.Position.x <= b.Position.x;
            a.WalkTo(aLeft ? left : right, speed);
            b.WalkTo(aLeft ? right : left, speed);
            float halfLeft = aLeft ? a.HalfWidth : b.HalfWidth, halfRight = aLeft ? b.HalfWidth : a.HalfWidth;
            zone = Rect.MinMaxRect(left.x - halfLeft - 0.2f, (left.y + right.y) * 0.5f - 1.2f, right.x + halfRight + 0.2f, (left.y + right.y) * 0.5f + 1.2f);
            ClearZone();
            float timeout = Time.time + 7f;
            while ((!a.Arrived || !b.Arrived) && Time.time < timeout) yield return null;
            a.Stop(); b.Stop();
            FaceEachOther(a, b);
            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>Other dogs standing in (or wandering into) the play area walk out of the way.</summary>
        void ClearZone()
        {
            if (!zone.HasValue) return;
            var z = zone.Value;
            var park = YardManager.Bounds;
            foreach (var d in yard.Dogs)
            {
                if (d == null || d == dogA || d == dogB) continue;
                float half = d.HalfWidth;
                bool inside = d.Position.x + half > z.xMin && d.Position.x - half < z.xMax && d.Position.y > z.yMin && d.Position.y < z.yMax;
                bool headingIn = d.IsWalking && d.Target.x + half > z.xMin && d.Target.x - half < z.xMax && d.Target.y > z.yMin && d.Target.y < z.yMax;
                if (!inside && !headingIn) continue;
                if (d.IsWalking && !headingIn) continue; // already on its way out
                float spread = Random.Range(0.3f, 1.3f); // so two bystanders don't end up on the same spot
                float leftX = z.xMin - half - spread, rightX = z.xMax + half + spread;
                bool leftOk = leftX >= park.xMin, rightOk = rightX <= park.xMax;
                bool goLeft = leftOk && (!rightOk || d.Position.x - leftX < rightX - d.Position.x);
                d.StepAside(goLeft ? leftX : rightX);
            }
        }

        static void FaceEachOther(DogController a, DogController b)
        {
            a.Face(b.Position.x);
            b.Face(a.Position.x);
        }

        void Speech(DogController dog)
        {
            Game.Fx?.FloatingText(dog.HeadWorldPosition + Vector3.up * 0.35f, SocialRules.BarkWord(dog.Breed.Tier), Color.white, 1f);
        }

        IEnumerator SniffHello(DogController a, DogController b)
        {
            a.Face(b.Position.x);
            yield return Meet(a, b, 0.8f);
            StartCoroutine(Guard(b.SniffPose(1.3f)));
            yield return a.SniffPose(1.4f);
            a.MakeHappy(2f); b.MakeHappy(2f);
            Game.Fx?.Hearts((a.HeadWorldPosition + b.HeadWorldPosition) * 0.5f, 2);
            yield return a.BarkPose(DogSound.Yap);
            Speech(a);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator BarkChat(DogController a, DogController b)
        {
            // they line up at a "conversation" distance, a little apart
            yield return Meet(a, b, 2.4f);
            int rounds = Random.Range(3, 5);
            for (int i = 0; i < rounds; i++)
            {
                var speaker = i % 2 == 0 ? a : b;
                Speech(speaker);
                yield return speaker.BarkPose(DogSound.Bark);
                yield return new WaitForSeconds(Random.Range(0.15f, 0.35f));
            }
            // agree on it together
            a.Say(DogSound.Yap); b.Say(DogSound.Yap, 0.08f);
            a.MakeHappy(1.5f); b.MakeHappy(1.5f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator Chase(DogController a, DogController b)
        {
            yield return Meet(a, b, 1.25f);
            yield return a.PlayBow(0.6f);
            yield return b.PlayBow(0.4f);

            var r = YardManager.Bounds;
            zone = null; // they use the whole park while running
            for (int leg = 0; leg < 3; leg++)
            {
                // b runs away from a, a chases close behind
                Vector2 dest = SocialRules.FleeSpot(b.Position, a.Position, Random.Range(4f, 7f), Random.Range(r.yMin, r.yMax), r);
                b.WalkTo(dest, 2.1f);
                b.MakeHappy(3f); a.MakeHappy(3f);
                if (leg == 0) b.Say(DogSound.Yap);
                float timeout = Time.time + 5f;
                float nextYap = Time.time + Random.Range(0.6f, 1.2f);
                yield return new WaitForSeconds(0.2f);
                while (!b.Arrived && Time.time < timeout)
                {
                    Vector2 toRunner = b.Position - a.Position;
                    Vector2 behind = b.Position - (toRunner.sqrMagnitude > 1e-4f ? toRunner.normalized : Vector2.right) * (a.HalfWidth + b.HalfWidth) * 1.1f;
                    a.WalkTo(behind, 2.25f);
                    if (Time.time >= nextYap)
                    {
                        a.Say(DogSound.Yap, 0f, 0.4f);
                        nextYap = Time.time + Random.Range(0.8f, 1.4f);
                    }
                    yield return null;
                }
                b.Stop();
                // b turns around and the roles swap
                (a, b) = (b, a);
                yield return new WaitForSeconds(0.15f);
            }
            a.Stop(); b.Stop();
            yield return Meet(a, b, 1.3f);   // catch their breath side by side, not on top of each other
            a.Say(DogSound.Pant, 0f, 0.4f);
            b.Say(DogSound.Pant, 0.2f, 0.4f);
            yield return new WaitForSeconds(0.9f);
        }

        IEnumerator Cuddle(DogController a, DogController b)
        {
            yield return Meet(a, b, 0.7f);
            a.Say(DogSound.Whine, 0f, 0.3f);
            StartCoroutine(Guard(b.SitPose(2.2f)));
            var sit = a.SitPose(2.3f);
            float heartsAt = Time.time + 0.4f;
            while (sit.MoveNext())
            {
                if (Time.time >= heartsAt)
                {
                    Game.Fx?.Hearts((a.HeadWorldPosition + b.HeadWorldPosition) * 0.5f, 1);
                    heartsAt = Time.time + 0.6f;
                }
                a.MakeHappy(1f); b.MakeHappy(1f);
                yield return sit.Current;
            }
            b.Say(DogSound.Pant, 0f, 0.35f);
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>The doggy handshake: each one has a good sniff of the other's bottom, then they wag it off.</summary>
        IEnumerator ButtSniff(DogController a, DogController b)
        {
            yield return Meet(a, b, 1.6f);
            yield return SniffBehind(a, b);
            yield return new WaitForSeconds(0.2f);
            yield return SniffBehind(b, a);   // fair is fair: now the other way round
            a.MakeHappy(2f); b.MakeHappy(2f);
            a.Say(DogSound.Yap); b.Say(DogSound.Pant, 0.15f, 0.4f);
            Game.Fx?.Hearts((a.HeadWorldPosition + b.HeadWorldPosition) * 0.5f, 1);
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary><paramref name="sniffer"/> walks round behind <paramref name="target"/>, which stands still, and sniffs.</summary>
        IEnumerator SniffBehind(DogController sniffer, DogController target)
        {
            var r = YardManager.Bounds;
            float facing = target.Facing;
            var spot = SocialRules.BehindSpot(target.Position, facing, target.HalfWidth, sniffer.HalfWidth, r, out bool fits);
            if (!fits)
            {
                // the fence is right behind it: the target turns round first
                facing = -facing;
                target.Face(target.Position.x + facing);
                spot = SocialRules.BehindSpot(target.Position, facing, target.HalfWidth, sniffer.HalfWidth, r, out _);
            }
            target.Stop();
            sniffer.WalkTo(spot, 1.1f);
            float timeout = Time.time + 6f;
            while (!sniffer.Arrived && Time.time < timeout) yield return null;
            sniffer.Stop();
            sniffer.Face(target.Position.x);
            target.Face(target.Position.x + facing);   // keeps looking ahead, tail to the sniffer
            target.MakeHappy(2f);                       // tail goes like crazy
            yield return sniffer.SniffPose(1.5f);
            Game.Fx?.FloatingText(sniffer.HeadWorldPosition + Vector3.up * 0.35f, "Sniff!", Color.white, 0.9f);
            target.Face(sniffer.Position.x);
        }

        /// <summary>A small scuffle over nothing: growl, tussle in a dust cloud, sulk apart, then make up with a play bow.</summary>
        IEnumerator Squabble(DogController a, DogController b)
        {
            yield return Meet(a, b, 1.15f);
            StartCoroutine(Guard(b.GrowlPose(1.1f)));
            yield return a.GrowlPose(1.2f);
            Game.Fx?.FloatingText(a.HeadWorldPosition + Vector3.up * 0.4f, "Grrr!", new Color(1f, 0.85f, 0.7f), 1f);

            // the tussle: alternating lunges in a puff of dust
            var dust = new Color(0.72f, 0.62f, 0.48f);
            for (int i = 0; i < 4; i++)
            {
                var attacker = i % 2 == 0 ? a : b;
                var mid = (a.Position + b.Position) * 0.5f;
                Game.Fx?.Sparkles(new Vector3(mid.x, mid.y + 0.25f, 0f), 7, dust);
                Game.Fx?.Punch(0.15f);
                yield return attacker.Lunge(i == 3 ? DogSound.Growl : DogSound.Bark);
                yield return new WaitForSeconds(0.05f);
            }

            // back off and sulk, facing away
            var r = YardManager.Bounds;
            float dir = a.Position.x <= b.Position.x ? -1f : 1f;
            zone = null;
            a.WalkTo(new Vector2(Mathf.Clamp(a.Position.x + dir * 1.3f, r.xMin, r.xMax), a.Position.y), 0.9f);
            b.WalkTo(new Vector2(Mathf.Clamp(b.Position.x - dir * 1.3f, r.xMin, r.xMax), b.Position.y), 0.9f);
            float timeout = Time.time + 3f;
            while ((!a.Arrived || !b.Arrived) && Time.time < timeout) yield return null;
            a.Stop(); b.Stop();
            a.Face(a.Position.x + dir); b.Face(b.Position.x - dir);
            a.Say(DogSound.Whine, 0.2f, 0.35f);
            yield return new WaitForSeconds(1.3f);

            // a peek back, a play bow and all is forgiven
            FaceEachOther(a, b);
            yield return new WaitForSeconds(0.3f);
            yield return b.PlayBow(0.4f);
            yield return a.PlayBow(0.3f);
            yield return Meet(a, b, 0.75f);
            a.MakeHappy(2.5f); b.MakeHappy(2.5f);
            Game.Fx?.Hearts((a.HeadWorldPosition + b.HeadWorldPosition) * 0.5f, 3);
            b.Say(DogSound.Pant, 0f, 0.4f);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>Runs a pose for the second dog, but only while this interaction is still going.</summary>
        IEnumerator Guard(IEnumerator pose)
        {
            var owner = current;
            // check before every step: the interaction may have been aborted (and a dog removed) meanwhile
            while (current != null && current == owner && pose.MoveNext())
                yield return pose.Current;
        }

        // ------------------------------------------------------------------ copycat

        void OnTrickPerformed(DogController performer, TrickId trick)
        {
            if (yard == null || performer == null || MissionRunner.IsRunning || Random.value >= GameBalance.CopycatChance) return;
            DogController best = null;
            float bestDist = float.MaxValue;
            foreach (var d in Available())
            {
                if (d == performer) continue;
                float dist = Vector2.Distance(d.Position, performer.Position);
                if (dist < bestDist) { best = d; bestDist = dist; }
            }
            if (best != null) StartCoroutine(Copy(best, performer, trick));
        }

        IEnumerator Copy(DogController copier, DogController performer, TrickId trick)
        {
            yield return new WaitForSeconds(0.5f);
            if (copier == null || !copier.IsAvailableForSocial) yield break;
            if (performer != null) copier.Face(performer.Position.x);
            copier.PerformTrick(trick, () => Game.Flow?.Copycat(copier, trick), byPlayer: false);
        }
    }
}
