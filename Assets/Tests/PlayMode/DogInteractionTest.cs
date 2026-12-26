using System.Collections;
using System.IO;
using NUnit.Framework;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Dogs;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PawfectPark.Tests
{
    public class DogInteractionTest
    {
        string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "pawfect-social-" + System.Guid.NewGuid() + ".json");
            GameBootstrap.SavePathOverride = savePath;
        }

        [TearDown]
        public void TearDown()
        {
            GameBootstrap.SavePathOverride = null;
            if (File.Exists(savePath)) File.Delete(savePath);
        }

        [UnityTest]
        public IEnumerator DogsPlayTogetherAndThePlayerCanTakeOver()
        {
            yield return SceneManager.LoadSceneAsync("Park", LoadSceneMode.Single);
            yield return null;

            // unlock a second dog and wait for it to run into the park
            Game.Flow.GrantPoints(BreedCatalog.UnlockOrder[1].Threshold, "Test");
            Assert.AreEqual(2, Game.Yard.Count);
            var a = Game.Yard.Dogs[0];
            var b = Game.Yard.Dogs[1];
            var social = Game.Yard.Social;
            yield return WaitUntil(() => !social.IsPlaying && a.IsAvailableForSocial && b.IsAvailableForSocial, 20f);

            foreach (Interaction kind in System.Enum.GetValues(typeof(Interaction)))
            {
                yield return WaitUntil(() => !social.IsPlaying && a.IsAvailableForSocial && b.IsAvailableForSocial, 20f);
                long before = Game.Score.Points;
                Assert.IsTrue(social.Begin(a, b, kind), $"{kind} starts");
                Assert.IsTrue(a.Scripted && b.Scripted);
                yield return WaitUntil(() => !social.IsPlaying, 25f);
                Assert.IsFalse(a.Scripted || b.Scripted, $"{kind} released both dogs");
                Assert.Greater(Game.Score.Points, before, $"{kind} rewarded playtime");
                AssertInPark(a); AssertInPark(b);
            }

            // asking for a trick ends the interaction straight away
            yield return WaitUntil(() => !social.IsPlaying && a.IsAvailableForSocial && b.IsAvailableForSocial, 20f);
            Assert.IsTrue(social.Begin(a, b, Interaction.Chase));
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Game.Flow.TryTrick(a, Tricks.Get(TrickId.Sit)));
            Assert.IsFalse(social.IsPlaying, "interaction aborted");
            Assert.IsTrue(a.IsBusy, "trick runs");
            Assert.IsFalse(b.Scripted, "partner released");

            // removing a dog mid-interaction is safe
            yield return WaitUntil(() => !social.IsPlaying && a.IsAvailableForSocial && b.IsAvailableForSocial, 20f);
            Assert.IsTrue(social.Begin(a, b, Interaction.Cuddle));
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(Game.Yard.Remove(b.Breed.Index));
            Assert.IsFalse(social.IsPlaying);
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(a.Scripted);
        }

        static void AssertInPark(DogController d)
        {
            var r = YardManager.Bounds;
            Assert.That(d.Position.x, Is.InRange(r.xMin - 0.01f, r.xMax + 0.01f));
            Assert.That(d.Position.y, Is.InRange(r.yMin - 0.01f, r.yMax + 0.01f));
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            float end = Time.time + timeout;
            while (!condition())
            {
                Assert.Less(Time.time, end, "timed out");
                yield return null;
            }
        }
    }
}
