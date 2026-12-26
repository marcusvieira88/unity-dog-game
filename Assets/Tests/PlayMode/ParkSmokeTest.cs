using System.Collections;
using System.IO;
using NUnit.Framework;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Integration;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PawfectPark.Tests
{
    public class ParkSmokeTest
    {
        string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "pawfect-playmode-" + System.Guid.NewGuid() + ".json");
            GameBootstrap.SavePathOverride = savePath;
        }

        [TearDown]
        public void TearDown()
        {
            GameBootstrap.SavePathOverride = null;
            if (File.Exists(savePath)) File.Delete(savePath);
        }

        [UnityTest]
        public IEnumerator BootPetTrickAndReward()
        {
            yield return SceneManager.LoadSceneAsync("Park", LoadSceneMode.Single);
            yield return null;

            Assert.IsNotNull(Game.Yard, "yard created");
            Assert.AreEqual(1, Game.Yard.Count, "starter dog in the park");
            var dog = Game.Yard.Selected;
            Assert.IsNotNull(dog);
            Assert.AreEqual("Chihuahua", dog.Breed.Name);
            Assert.IsTrue(GameIntegration.IsReady, "integration hooks registered");

            // petting gives points
            long before = Game.Score.Points;
            Game.Flow.Pet(dog);
            Assert.Greater(Game.Score.Points, before);

            // a trick awards points when it finishes
            long beforeTrick = Game.Score.Points;
            Assert.IsTrue(Game.Flow.TryTrick(dog, Tricks.Get(TrickId.Sit)));
            Assert.IsTrue(dog.IsBusy);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(dog.IsBusy);
            Assert.Greater(Game.Score.Points, beforeTrick);

            // reward grants are credited once per id
            long beforeReward = Game.Score.Points;
            Assert.IsTrue(GameIntegration.RewardSink.GrantReward("test-grant-1", GameRewardSink.Points, 100));
            Assert.IsFalse(GameIntegration.RewardSink.GrantReward("test-grant-1", GameRewardSink.Points, 100));
            Assert.AreEqual(beforeReward + 100, Game.Score.Points);

            // reaching a threshold unlocks and adds a new dog
            Game.Flow.GrantPoints(BreedCatalog.UnlockOrder[1].Threshold, "Test");
            Assert.IsTrue(Game.Unlocks.IsUnlocked(BreedCatalog.UnlockOrder[1].Index));
            Assert.Greater(Game.Yard.Count, 1, "new friends join the park");
            Assert.LessOrEqual(Game.Yard.Count, GameBalance.MaxYardDogs);

            // boost reward
            Assert.IsTrue(GameIntegration.RewardSink.GrantReward("test-grant-2", GameRewardSink.Boost2x, 30));
            Assert.AreEqual(2f, Game.Score.BoostMultiplier);
        }
    }
}
