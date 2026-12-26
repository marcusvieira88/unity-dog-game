using System.Collections;
using System.Collections.Generic;
using PawfectPark.Art;
using PawfectPark.Audio;
using PawfectPark.Core;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Dogs
{
    /// <summary>Pure rules for ball play, kept apart for unit tests.</summary>
    public static class FetchRules
    {
        /// <summary>
        /// How keen a dog is to chase a ball landing <paramref name="distance"/> away: good fetchers and sprinters go
        /// first, but a dog right next to the ball has a head start.
        /// </summary>
        public static float Eagerness(BreedDefinition b, float distance) =>
            b.Stars(SkillId.Fetching) * 2f + b.Stars(SkillId.Sprinting) - distance * 0.35f;

        /// <summary>Run speed multiplier: one star of Sprinting adds 20%.</summary>
        public static float RunSpeed(BreedDefinition b) => 1.4f + 0.2f * b.Stars(SkillId.Sprinting);

        /// <summary>Dogs with 4+ stars in Catching snatch the ball out of the air if they get there in time.</summary>
        public static bool CanCatch(BreedDefinition b) => b.Stars(SkillId.Catching) >= 4;

        public static DogController PickFetcher(IReadOnlyList<DogController> dogs, Vector2 landing)
        {
            DogController best = null;
            float bestScore = float.MinValue;
            foreach (var d in dogs)
            {
                float score = Eagerness(d.Breed, Vector2.Distance(d.Position, landing));
                if (score > bestScore) { bestScore = score; best = d; }
            }
            return best;
        }
    }

    /// <summary>
    /// Tap the grass and a ball flies there. The keenest dog (Fetching, Sprinting, distance) races for it, catches it
    /// in mid-air if it is a great catcher, and brings it back for points.
    /// </summary>
    public sealed class BallPlay : MonoBehaviour
    {
        static readonly Vector2 ThrowFrom = new Vector2(0f, -4.4f);
        const float FlightSeconds = 0.85f;

        YardManager yard;
        Coroutine routine;
        Transform ball;
        DepthSort ballSort;
        DogController fetcher;

        public bool InPlay => routine != null;
        public DogController Fetcher => fetcher;

        public void Init(YardManager owner) => yard = owner;

        /// <summary>Throws the ball towards a world point (clamped into the park). False if no dog is free to fetch.</summary>
        public bool Throw(Vector2 target)
        {
            if (routine != null || yard == null) return false;
            var r = YardManager.Bounds;
            var landing = new Vector2(Mathf.Clamp(target.x, r.xMin + 0.4f, r.xMax - 0.4f), Mathf.Clamp(target.y, r.yMin, r.yMax));
            var free = new List<DogController>();
            foreach (var d in yard.Dogs) if (d != null && d.IsAvailableForSocial) free.Add(d);
            if (free.Count == 0) return false;
            fetcher = FetchRules.PickFetcher(free, landing);
            routine = StartCoroutine(Run(fetcher, landing, free));
            return true;
        }

        public void Abort()
        {
            if (routine == null) return;
            StopCoroutine(routine);
            End();
        }

        void OnInterrupted(DogController dog) => Abort();

        void End()
        {
            routine = null;
            if (fetcher != null) fetcher.SetScripted(false);
            fetcher = null;
            if (ball != null) Destroy(ball.gameObject);
            ball = null;
        }

        IEnumerator Run(DogController dog, Vector2 landing, List<DogController> watchers)
        {
            dog.SetScripted(true);
            dog.Interrupted += OnInterrupted;
            ball = Props.Ball(ThrowFrom);
            ballSort = ball.GetComponent<DepthSort>();
            ballSort.Bias = 60;
            Game.Audio?.Play(Sfx.Click, 0.8f);

            dog.Face(landing.x);
            dog.Say(DogSound.Yap);
            dog.MakeHappy(6f);
            float speed = FetchRules.RunSpeed(dog.Breed);
            dog.WalkTo(landing, speed);
            foreach (var w in watchers) if (w != dog) { w.Face(landing.x); w.MakeHappy(1.5f); }

            // the ball flies in an arc while the dog races for it
            bool caught = false;
            float t = 0f;
            while (t < FlightSeconds)
            {
                float k = t / FlightSeconds;
                float height = 2.6f * 4f * k * (1f - k);
                ball.position = Vector2.Lerp(ThrowFrom, landing, k) + Vector2.up * height;
                ball.Rotate(0, 0, -540f * Time.deltaTime);
                bool close = Vector2.Distance(dog.Position, landing) < 1.1f && k > 0.7f;
                if (close && FetchRules.CanCatch(dog.Breed))
                {
                    caught = true;
                    break;
                }
                t += Time.deltaTime;
                yield return null;
            }

            if (caught)
            {
                StartCoroutine(Follow(dog, 0.3f));
                yield return dog.Lunge(DogSound.Yap);
            }
            else
            {
                // two little bounces, then the dog picks it up
                yield return Bounce(landing, 0.5f, 0.32f);
                yield return Bounce(landing + new Vector2(0.25f, 0f), 0.2f, 0.22f);
                dog.WalkTo(ball.position, speed);
                float timeout = Time.time + 6f;
                while (!dog.Arrived && Time.time < timeout) yield return null;
            }

            // bring it back to the player at the front of the park
            var r = YardManager.Bounds;
            var drop = new Vector2(Mathf.Clamp(landing.x * 0.35f, r.xMin + 1f, r.xMax - 1f), r.yMin + 0.05f);
            dog.WalkTo(drop, speed * 0.85f);
            float back = Time.time + 8f;
            while (!dog.Arrived && Time.time < back)
            {
                ball.position = dog.MouthWorldPosition;
                yield return null;
            }
            dog.Stop();
            ball.position = dog.MouthWorldPosition;
            yield return null;
            ball.position = dog.MouthWorldPosition + Vector3.down * 0.15f;
            ballSort.Bias = 60;
            Game.Flow?.Fetched(dog, caught);
            yield return dog.SitPose(0.5f);
            dog.Say(DogSound.Pant, 0f, 0.4f);
            End();
        }

        IEnumerator Follow(DogController dog, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end && ball != null && dog != null)
            {
                ball.position = dog.MouthWorldPosition;
                yield return null;
            }
        }

        IEnumerator Bounce(Vector2 at, float height, float seconds)
        {
            Vector2 from = ball.position;
            float t = 0f;
            while (t < seconds)
            {
                float k = t / seconds;
                ball.position = Vector2.Lerp(from, at, k) + Vector2.up * (height * 4f * k * (1f - k));
                ball.Rotate(0, 0, -300f * Time.deltaTime);
                t += Time.deltaTime;
                yield return null;
            }
            ball.position = at;
        }

        void OnDestroy()
        {
            if (ball != null) Destroy(ball.gameObject);
        }
    }
}
