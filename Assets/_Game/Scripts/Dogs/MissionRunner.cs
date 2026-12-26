using System;
using System.Collections;
using System.Collections.Generic;
using PawfectPark.Art;
using PawfectPark.Audio;
using PawfectPark.Core;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Dogs
{
    /// <summary>
    /// Plays a mission out in the park. The yard dogs step out of the way, the chosen team runs in and each dog does
    /// its job with props and poses (sniffing, digging, crawling into a hole, barking a squirrel away…), with a caption
    /// that says what is happening. At the end the reward is paid and the yard comes back.
    /// </summary>
    public sealed class MissionRunner : MonoBehaviour
    {
        /// <summary>True while a mission is playing: tapping the park, ball play and dog interactions all wait.</summary>
        public static bool IsRunning { get; private set; }

        YardManager yard;
        Coroutine routine;
        readonly List<DogController> actors = new List<DogController>();
        readonly List<Transform> props = new List<Transform>();
        readonly Dictionary<Transform, DogController> carried = new Dictionary<Transform, DogController>();
        MissionDefinition mission;
        IReadOnlyList<BreedDefinition> team;
        Action<long> onDone;

        static readonly Color Dirt = new Color(0.55f, 0.38f, 0.22f);
        static readonly Color Water = new Color(0.55f, 0.8f, 1f);

        public void Init(YardManager owner) => yard = owner;

        /// <summary>Starts a mission with one dog per role (same order as <see cref="MissionDefinition.Roles"/>).</summary>
        public bool Play(MissionDefinition m, IReadOnlyList<BreedDefinition> dogs, Action<long> done = null)
        {
            if (IsRunning || m == null || dogs == null || dogs.Count != m.Roles.Length) return false;
            mission = m;
            team = dogs;
            onDone = done;
            IsRunning = true;
            routine = StartCoroutine(Run());
            return true;
        }

        IEnumerator Run()
        {
            // the yard dogs make room
            yard.Social.Abort();
            yard.Ball.Abort();
            foreach (var d in yard.Dogs) if (d != null) d.gameObject.SetActive(false);
            Game.Ui?.ShowMissionCaption(mission.Title, "Here comes the team!");

            // the team runs in from the left and lines up
            for (int i = 0; i < team.Count; i++)
            {
                var go = new GameObject();
                go.transform.SetParent(transform, false);
                var dog = go.AddComponent<DogController>();
                dog.Init(team[i], new Vector2(-6.6f + i * 1.7f, -2.2f - i * 0.25f), true);
                dog.SetScripted(true);
                dog.WalkTo(new Vector2(-6.6f + i * 1.7f, -2.2f - i * 0.25f), 1.6f);
                actors.Add(dog);
            }
            yield return WaitAll(5f);
            foreach (var a in actors) a.Face(0f);
            yield return Wait(0.4f);

            switch (mission.Id)
            {
                case MissionId.BuriedBone: yield return BuriedBone(); break;
                case MissionId.BallInTheBushes: yield return BallInTheBushes(); break;
                case MissionId.SquirrelPatrol: yield return SquirrelPatrol(); break;
                case MissionId.LostKeys: yield return LostKeys(); break;
                case MissionId.PicnicGuard: yield return PicnicGuard(); break;
                case MissionId.DuckParade: yield return DuckParade(); break;
                case MissionId.KiteInTheTree: yield return KiteInTheTree(); break;
                case MissionId.StuckCart: yield return StuckCart(); break;
                case MissionId.LostPuppy: yield return LostPuppy(); break;
                case MissionId.SnowyRescue: yield return SnowyRescue(); break;
                case MissionId.TreasureMap: yield return TreasureMap(); break;
                default: yield return GrandShow(); break;
            }

            // celebrate together
            Game.Ui?.ShowMissionCaption(mission.Title, "Mission complete!");
            for (int i = 0; i < actors.Count; i++)
            {
                actors[i].MakeHappy(3f);
                actors[i].Say(DogSound.Bark, i * 0.15f);
            }
            long reward = Game.Flow != null ? Game.Flow.CompleteMission(mission, team) : 0;
            yield return Wait(2.2f);
            Finish();
            onDone?.Invoke(reward);
        }

        /// <summary>Stops a mission early (no reward) and brings the yard back.</summary>
        public void Abort()
        {
            if (!IsRunning) return;
            if (routine != null) StopCoroutine(routine);
            Finish();
        }

        void Finish()
        {
            routine = null;
            foreach (var a in actors) if (a != null) Destroy(a.gameObject);
            actors.Clear();
            foreach (var p in props) if (p != null) Destroy(p.gameObject);
            props.Clear();
            carried.Clear();
            if (yard != null) foreach (var d in yard.Dogs) if (d != null) d.gameObject.SetActive(true);
            Game.Ui?.HideMissionCaption();
            IsRunning = false;
        }

        void OnDestroy()
        {
            if (IsRunning) IsRunning = false;
        }

        void LateUpdate()
        {
            foreach (var kv in carried)
                if (kv.Key != null && kv.Value != null) kv.Key.position = kv.Value.MouthWorldPosition;
        }

        // ------------------------------------------------------------------ helpers

        DogController A => actors[0];
        DogController B => actors[1];
        DogController C => actors[2];

        /// <summary>Shows what role <paramref name="i"/> is doing, e.g. "Labrador sniffs around the park…".</summary>
        void Caption(int i) =>
            Game.Ui?.ShowMissionCaption(mission.Title, mission.Roles[i].Action.Replace("{dog}", team[i].Name));

        Transform Prop(Transform t) { props.Add(t); return t; }

        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);

        IEnumerator WaitAll(float timeout)
        {
            float end = Time.time + timeout;
            while (Time.time < end && actors.Exists(a => !a.Arrived)) yield return null;
            foreach (var a in actors) a.Stop();
        }

        static IEnumerator Go(DogController dog, Vector2 to, float speed = 1.2f, float timeout = 7f)
        {
            dog.WalkTo(to, speed);
            float end = Time.time + timeout;
            while (!dog.Arrived && Time.time < end) yield return null;
            dog.Stop();
        }

        static IEnumerator Trick(DogController dog, TrickId id)
        {
            dog.PerformTrick(id, null, byPlayer: false);
            while (dog.IsBusy) yield return null;
        }

        void Carry(Transform item, DogController dog)
        {
            if (item.TryGetComponent<DepthSort>(out var sort)) sort.Bias = 60;
            carried[item] = dog;
        }

        void Drop(Transform item, Vector2 at)
        {
            carried.Remove(item);
            item.position = at;
            if (item.TryGetComponent<DepthSort>(out var sort)) sort.Bias = 0;
        }

        static IEnumerator Move(Transform t, Vector2 to, float seconds, float arc = 0f)
        {
            Vector2 from = t.position;
            float e = 0f;
            while (e < seconds && t != null)
            {
                float k = e / seconds;
                t.position = Vector2.Lerp(from, to, k) + Vector2.up * (arc * 4f * k * (1f - k));
                e += Time.deltaTime;
                yield return null;
            }
            if (t != null) t.position = to;
        }

        static IEnumerator Grow(Transform t, float to, float seconds)
        {
            float from = t.localScale.x, e = 0f;
            while (e < seconds)
            {
                t.localScale = Vector3.one * Mathf.Lerp(from, to, e / seconds);
                e += Time.deltaTime;
                yield return null;
            }
            t.localScale = Vector3.one * to;
        }

        /// <summary>Sniffs along a zig-zag path, head down at every stop.</summary>
        IEnumerator SniffTrail(DogController dog, params Vector2[] path)
        {
            foreach (var p in path)
            {
                yield return Go(dog, p, 1.1f);
                yield return dog.SniffPose(0.7f);
            }
        }

        /// <summary>Digs until the hole is fully open, throwing dirt behind.</summary>
        IEnumerator DigHole(DogController dog, Transform hole, float seconds)
        {
            dog.Face(hole.position.x);
            StartCoroutine(Grow(hole, 1f, seconds));
            yield return dog.DigPose(seconds, () =>
                Game.Fx?.Sparkles(hole.position + new Vector3(-dog.Facing * 0.4f, 0.15f, 0f), 2, Dirt));
        }

        /// <summary>Shrinks into a hole/bush (the dog crawls in), waits, and comes back out.</summary>
        IEnumerator CrawlIn(DogController dog, Vector2 entrance, float inside)
        {
            yield return Go(dog, entrance, 1f);
            float e = 0f;
            while (e < 0.5f) { dog.SetSizeFactor(1f - e / 0.5f); e += Time.deltaTime; yield return null; }
            dog.SetSizeFactor(0f);
            yield return Wait(inside);
            e = 0f;
            while (e < 0.5f) { dog.SetSizeFactor(e / 0.5f); e += Time.deltaTime; yield return null; }
            dog.SetSizeFactor(1f);
        }

        void Cheer(DogController dog, string text = null)
        {
            dog.MakeHappy(2f);
            Game.Fx?.Sparkles(dog.HeadWorldPosition, 8, new Color(1f, 0.9f, 0.4f));
            if (text != null) Game.Fx?.FloatingText(dog.HeadWorldPosition + Vector3.up * 0.4f, text, Color.white, 1f);
        }

        // ------------------------------------------------------------------ level 1

        IEnumerator BuriedBone()
        {
            var spot = new Vector2(3.2f, -2.4f);
            Caption(0);
            yield return SniffTrail(A, new Vector2(-2f, -1.8f), new Vector2(0.5f, -2.9f), new Vector2(2.3f, -2.4f));
            yield return A.PointPose(0.6f);
            Cheer(A, "Here!");
            yield return Go(A, new Vector2(1.2f, -1.6f));

            Caption(1);
            var hole = Prop(Props.Hole(spot));
            yield return Go(B, spot + new Vector2(-0.9f, 0.1f), 1.3f);
            yield return DigHole(B, hole, 2.4f);
            yield return Go(B, spot + new Vector2(-2.4f, 0.7f));   // step back so everyone can see the hole
            B.Face(spot.x);

            Caption(2);
            yield return Go(C, spot + new Vector2(1.3f, -0.2f), 1.3f);
            yield return CrawlIn(C, spot, 1.1f);
            var bone = Prop(Props.Bone(spot));
            Carry(bone, C);
            Cheer(C, "Got it!");
            yield return Go(C, new Vector2(0.4f, -3f), 1.1f);
            yield return C.SitPose(0.6f);
            Drop(bone, new Vector2(0.4f, -3.1f));
        }

        IEnumerator BallInTheBushes()
        {
            var bushAt = new Vector2(4.2f, -1.6f);
            var bush = Prop(Props.Bush(bushAt));
            Caption(0);
            yield return SniffTrail(A, new Vector2(-1.5f, -2.8f), new Vector2(1f, -2.2f), new Vector2(3f, -2f));
            yield return A.BarkPose(DogSound.Yap);
            Cheer(A, "In there!");
            yield return Go(A, new Vector2(1.5f, -2.9f));

            Caption(1);
            yield return CrawlIn(B, bushAt + new Vector2(0f, -0.1f), 0.6f);
            StartCoroutine(Shake(bush, 0.9f));
            var ball = Prop(Props.Ball(bushAt + new Vector2(-0.3f, -0.4f)));
            yield return Move(ball, new Vector2(2.4f, -2.6f), 0.6f, 0.8f);
            yield return Go(B, bushAt + new Vector2(0.9f, -0.6f));

            Caption(2);
            yield return Go(C, new Vector2(2.4f, -2.6f), 1.6f);
            Carry(ball, C);
            Cheer(C);
            yield return Go(C, new Vector2(-0.5f, -3.1f), 1.4f);
            yield return Trick(C, TrickId.Sit);
        }

        IEnumerator SquirrelPatrol()
        {
            var basket = Prop(Props.Basket(new Vector2(1f, -2.5f)));
            var tree = Prop(Props.Tree(new Vector2(6.6f, -1.1f)));
            Caption(0);
            yield return Go(A, new Vector2(-1f, -2.3f));
            A.Face(5f);
            yield return A.PointPose(0.8f);
            var squirrel = Prop(Props.Squirrel(new Vector2(4.8f, -1.9f)));
            squirrel.localScale = Vector3.one * 1.6f;
            yield return Move(squirrel, new Vector2(2f, -2.3f), 1f, 0.3f);

            Caption(1);
            B.Face(squirrel.position.x);
            for (int i = 0; i < 3; i++) yield return B.BarkPose(DogSound.Bark);

            Caption(2);
            StartCoroutine(Move(squirrel, new Vector2(6.2f, -1.4f), 1.1f, 0.4f));
            yield return Go(C, new Vector2(5.4f, -1.7f), 2.4f);
            yield return Move(squirrel, new Vector2(6.6f, 0.4f), 0.5f);   // up the tree it goes
            yield return C.BarkPose(DogSound.Yap);
            Cheer(C, "Shoo!");
            _ = basket; _ = tree;
        }

        // ------------------------------------------------------------------ level 2

        IEnumerator LostKeys()
        {
            var grate = Prop(Props.Grate(new Vector2(3.4f, -2.7f)));
            Caption(0);
            yield return SniffTrail(A, new Vector2(-2.5f, -1.6f), new Vector2(-0.5f, -3f), new Vector2(1.6f, -1.9f), new Vector2(2.6f, -2.6f));
            yield return A.BarkPose(DogSound.Bark);

            Caption(1);
            yield return Go(B, new Vector2(2.4f, -2.6f));
            B.Face(3.4f);
            yield return B.SniffPose(0.8f);
            yield return Wait(0.3f);
            Game.Fx?.FloatingText(B.HeadWorldPosition + Vector3.up * 0.4f, "?", Color.white, 1.1f);
            yield return Wait(0.5f);
            Game.Fx?.FloatingText(B.HeadWorldPosition + Vector3.up * 0.4f, "!", Color.white, 1.2f);
            yield return B.DigPose(0.6f);
            yield return Move(grate, new Vector2(4.4f, -2.75f), 0.5f);   // nudged the cover aside
            Game.Audio?.Play(Sfx.Click, 0.6f);

            Caption(2);
            yield return Go(C, new Vector2(2.6f, -2.75f));
            C.Face(3.4f);
            yield return C.SniffPose(0.5f);
            var keys = Prop(Props.Key(new Vector2(3.4f, -2.7f)));
            Carry(keys, C);
            yield return Go(C, new Vector2(-1f, -3.1f), 0.9f);   // slowly: careful with the keys
            Drop(keys, new Vector2(-1f, -3.2f));
            Cheer(C, "Keys!");
        }

        IEnumerator PicnicGuard()
        {
            var basket = Prop(Props.Basket(new Vector2(0.5f, -2.5f)));
            Caption(0);
            yield return Go(A, new Vector2(1.6f, -2.45f));
            A.Face(6f);
            StartCoroutine(A.SitPose(4.8f));
            Caption(2);
            yield return Go(C, new Vector2(-0.7f, -2.6f));
            C.Face(0.5f);
            StartCoroutine(C.SitPose(4.4f));
            yield return Wait(1f);

            var crow = Prop(Props.Crow(new Vector2(7f, -0.4f)));
            crow.localScale = Vector3.one * 1.5f;
            yield return Move(crow, new Vector2(3f, -1.9f), 1.2f, -0.4f);

            Caption(1);
            yield return Go(B, new Vector2(2.4f, -2.9f), 1.4f);
            B.Face(3f);
            yield return B.BarkPose(DogSound.Bark);
            Game.Fx?.FloatingText(B.HeadWorldPosition + Vector3.up * 0.45f, "WOOF!", Color.white, 1.3f);
            Game.Fx?.Punch(0.3f);
            yield return Move(crow, new Vector2(8f, 0.8f), 0.8f, 0.6f);
            yield return Wait(0.6f);
            Cheer(A); Cheer(C, "Safe!");
            _ = basket;
        }

        IEnumerator DuckParade()
        {
            var pond = Prop(Props.Puddle(new Vector2(5f, -2.1f), 2.8f));
            var ducks = new List<Transform>();
            Vector2[] scattered = { new Vector2(-1.5f, -1.6f), new Vector2(1.2f, -3.0f), new Vector2(-3.6f, -2.8f), new Vector2(5.3f, -2.15f) };
            foreach (var p in scattered) ducks.Add(Prop(Props.Duck(p, 1.5f)));

            Caption(0);
            // the herder circles round behind the ducklings and walks them to the pond
            yield return Go(A, new Vector2(-4.6f, -1.6f), 1.6f);
            for (int i = 0; i < 3; i++) StartCoroutine(Move(ducks[i], new Vector2(3.6f - i * 0.5f, -2.2f - i * 0.25f), 2.6f));
            yield return Go(A, new Vector2(1.6f, -2.3f), 0.9f);
            yield return A.PlayBow(0.4f);

            Caption(1);
            for (int i = 0; i < 2; i++)
            {
                yield return Go(B, new Vector2(2.6f, -3.1f), 1.8f);
                yield return Go(B, new Vector2(3.4f, -1.5f), 1.8f);
            }
            yield return Trick(B, TrickId.Spin);

            Caption(2);
            yield return Go(C, new Vector2(4.2f, -2.15f), 1.3f);
            for (int i = 0; i < 4; i++) Game.Fx?.Sparkles(C.Position + new Vector2(0f, 0.1f), 3, Water);
            yield return Go(C, new Vector2(5.0f, -2.15f), 0.6f);
            Game.Fx?.Sparkles(C.Position, 8, Water);
            yield return Go(C, new Vector2(3.9f, -2.5f), 0.7f);
            yield return Move(ducks[3], new Vector2(3.2f, -2.6f), 0.8f);
            Cheer(C, "All in a row!");
            _ = pond;
        }

        // ------------------------------------------------------------------ level 3

        IEnumerator KiteInTheTree()
        {
            var tree = Prop(Props.Tree(new Vector2(3.5f, -1.15f)));
            var kite = Prop(Props.Kite(new Vector2(3.9f, 0.9f)));
            Caption(0);
            yield return Go(A, new Vector2(3f, -1.3f), 1.4f);
            A.Face(3.5f);
            yield return Trick(A, TrickId.Jump);
            StartCoroutine(Shake(tree, 0.8f));
            yield return Move(kite, new Vector2(4.2f, 0.2f), 0.6f);

            Caption(1);
            yield return Go(B, new Vector2(4.4f, -1.6f), 1.4f);
            B.Face(4.2f);
            StartCoroutine(Trick(B, TrickId.Jump));
            yield return Wait(0.3f);
            yield return Move(kite, new Vector2(2.2f, -0.6f), 0.7f, 0.6f);

            Caption(2);
            yield return Go(C, new Vector2(1.9f, -1.7f), 2f);
            StartCoroutine(Move(kite, C.MouthWorldPosition, 0.25f));
            yield return C.Lunge(DogSound.Yap);
            Carry(kite, C);
            Cheer(C, "Caught!");
            yield return Go(C, new Vector2(-1f, -2.8f), 1.2f);
        }

        IEnumerator StuckCart()
        {
            var mud = Prop(Props.Puddle(new Vector2(2.6f, -2.5f), 2.2f));
            var cart = Prop(Props.Cart(new Vector2(2.6f, -2.3f)));
            var crates = new List<Transform>();
            for (int i = 0; i < 3; i++) crates.Add(Prop(Props.Crate(new Vector2(2.3f + i * 0.35f, -1.85f + (i == 1 ? 0.3f : 0f)))));

            Caption(1);
            for (int i = 0; i < crates.Count; i++)
            {
                yield return Go(B, new Vector2(1.6f, -2.0f), 1.5f);
                Carry(crates[i], B);
                yield return Go(B, new Vector2(-2.5f + i * 0.6f, -1.6f), 1.5f);
                Drop(crates[i], new Vector2(-2.5f + i * 0.6f, -1.55f));
            }

            Caption(0);
            yield return Go(A, new Vector2(4.2f, -2.3f), 1.3f);
            A.Face(8f);
            for (int i = 0; i < 3; i++)
            {
                yield return A.DigPose(0.4f, () => Game.Fx?.Sparkles(new Vector3(2.6f, -2.5f, 0f), 2, Dirt));
                StartCoroutine(Move(cart, (Vector2)cart.position + new Vector2(0.5f, 0f), 0.35f));
                yield return Go(A, A.Position + new Vector2(0.5f, 0f), 0.8f);
            }
            Cheer(A, "Free!");

            Caption(2);
            yield return Go(C, new Vector2(-7.5f, -2.9f), 2f);
            yield return Go(C, new Vector2(-1f, -3f), 2f);
            yield return C.BarkPose(DogSound.Yap);
            _ = mud;
        }

        IEnumerator LostPuppy()
        {
            var bush = Prop(Props.Bush(new Vector2(5.6f, -1.6f)));
            var puppyBreed = team[2];
            Caption(0);
            yield return SniffTrail(A, new Vector2(-2f, -2.9f), new Vector2(0.4f, -1.7f), new Vector2(2.4f, -2.6f), new Vector2(4.2f, -1.9f));
            yield return A.PointPose(0.5f);

            Caption(1);
            yield return Go(B, new Vector2(4.6f, -1.8f), 1.5f);
            StartCoroutine(Shake(bush, 0.6f));
            yield return B.SniffPose(0.8f);
            var puppy = Prop(Props.Puppy(new Vector2(5f, -2f), puppyBreed));
            yield return Move(puppy, new Vector2(3.6f, -2.5f), 0.9f, 0.3f);
            yield return B.BarkPose(DogSound.Yap);

            Caption(2);
            yield return Go(C, new Vector2(2.7f, -2.5f), 1.2f);
            C.Face(3.6f);
            var sit = C.SitPose(2f);
            float hearts = 0f;
            while (sit.MoveNext())
            {
                if (Time.time >= hearts) { Game.Fx?.Hearts(puppy.position + Vector3.up * 0.4f, 1); hearts = Time.time + 0.5f; }
                yield return sit.Current;
            }
            // home together
            StartCoroutine(Move(puppy, new Vector2(-0.6f, -3f), 2.2f));
            yield return Go(C, new Vector2(-1.6f, -3f), 1f);
            Cheer(C, "Safe and sound!");
        }

        // ------------------------------------------------------------------ level 4

        IEnumerator SnowyRescue()
        {
            Prop(Props.Snow(new Vector2(0f, -2.25f), 17f));
            var sled = Prop(Props.Sled(new Vector2(5.6f, -1.6f)));
            var sledder = Prop(Props.Puppy(new Vector2(5.7f, -1.4f), BreedCatalog.All[0]));
            sledder.gameObject.SetActive(false);

            Caption(0);
            for (int i = 0; i < 4; i++)
            {
                yield return Go(A, new Vector2(-3f + i * 2f, i % 2 == 0 ? -1.6f : -2.8f), 1.6f);
                Game.Fx?.Sparkles(A.Position, 6, Color.white);
            }

            Caption(1);
            yield return SniffTrail(B, new Vector2(2.6f, -2.4f), new Vector2(4.4f, -1.9f));
            yield return B.DigPose(1.2f, () => Game.Fx?.Sparkles(new Vector3(5.2f, -1.7f, 0f), 2, Color.white));
            sledder.gameObject.SetActive(true);
            yield return B.BarkPose(DogSound.Bark);
            Cheer(B, "Found!");

            Caption(2);
            yield return Go(C, new Vector2(6.5f, -1.65f), 1.6f);
            C.Face(-8f);
            yield return Wait(0.3f);
            StartCoroutine(Move(sled, new Vector2(-0.4f, -2.4f), 3.2f));
            StartCoroutine(Move(sledder, new Vector2(-0.3f, -2.2f), 3.2f));
            yield return Go(C, new Vector2(0.6f, -2.45f), 0.9f, 5f);
            Cheer(C, "Home!");
        }

        IEnumerator TreasureMap()
        {
            var map = Prop(Props.Map(new Vector2(-2.6f, -2.8f)));
            var spot = new Vector2(4.4f, -2.2f);
            Caption(0);
            yield return Go(A, new Vector2(-3.4f, -2.75f));
            A.Face(-2.6f);
            yield return A.SniffPose(1f);
            Game.Fx?.FloatingText(A.HeadWorldPosition + Vector3.up * 0.4f, "X marks the spot!", Color.white, 0.9f);
            yield return Wait(0.6f);
            Prop(Props.Cone(spot + new Vector2(-1.5f, 0.6f)));

            Caption(1);
            yield return Go(B, spot + new Vector2(-1.2f, 0f), 1.4f);
            B.Face(spot.x);
            yield return B.PointPose(1f);

            Caption(2);
            var hole = Prop(Props.Hole(spot, 1.3f));
            yield return Go(C, spot + new Vector2(-0.9f, 0.1f), 1.4f);
            yield return DigHole(C, hole, 3f);
            var chest = Prop(Props.Chest(spot + new Vector2(0f, 0.05f)));
            chest.localScale = Vector3.one * 0.1f;
            yield return Grow(chest, 1f, 0.5f);
            Game.Fx?.Sparkles(chest.position + Vector3.up * 0.4f, 16, new Color(1f, 0.85f, 0.3f));
            Cheer(C, "Treasure!");
            _ = map;
        }

        IEnumerator GrandShow()
        {
            for (int i = 0; i < 5; i++) Prop(Props.Cone(new Vector2(-2f + i * 1.4f, -2.3f + (i % 2 == 0 ? 0.25f : -0.25f))));

            Caption(0);
            yield return Go(A, new Vector2(-1f, -2.9f), 1.3f);
            A.Face(-6f);
            foreach (var t in new[] { TrickId.Sit, TrickId.Paw, TrickId.Spin, TrickId.RollOver, TrickId.Jump })
                yield return Trick(A, t);
            Cheer(A, "Bravo!");

            Caption(1);
            yield return Go(B, new Vector2(-2.8f, -2.3f), 1.6f);
            for (int i = 0; i < 5; i++)
                yield return Go(B, new Vector2(-1.3f + i * 1.4f, i % 2 == 0 ? -1.75f : -2.85f), 2.2f);
            yield return Trick(B, TrickId.Jump);

            Caption(2);
            yield return Go(C, new Vector2(0.6f, -3f), 1f);
            C.Face(-6f);
            yield return Trick(C, TrickId.Paw);
            yield return C.PlayBow(0.6f);
            Game.Fx?.Hearts(C.HeadWorldPosition, 6);
            Game.Fx?.Confetti(30);
            Cheer(C, "Best in show!");
        }

        static IEnumerator Shake(Transform t, float seconds)
        {
            Vector3 home = t.position;
            float e = 0f;
            while (e < seconds && t != null)
            {
                t.position = home + new Vector3(Mathf.Sin(e * 50f) * 0.05f, 0f, 0f);
                e += Time.deltaTime;
                yield return null;
            }
            if (t != null) t.position = home;
        }
    }
}
