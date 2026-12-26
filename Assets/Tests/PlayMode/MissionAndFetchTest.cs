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
    public class MissionAndFetchTest
    {
        string savePath;

        [SetUp]
        public void SetUp()
        {
            savePath = Path.Combine(Path.GetTempPath(), "pawfect-mission-" + System.Guid.NewGuid() + ".json");
            GameBootstrap.SavePathOverride = savePath;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            GameBootstrap.SavePathOverride = null;
            if (File.Exists(savePath)) File.Delete(savePath);
        }

        [UnityTest]
        public IEnumerator BallIsFetchedAndAMissionPlaysOutToTheEnd()
        {
            yield return SceneManager.LoadSceneAsync("Park", LoadSceneMode.Single);
            yield return null;
            Time.timeScale = 3f;

            // ---- ball play: the only dog fetches the ball and brings it back for points
            var dog = Game.Yard.Dogs[0];
            yield return WaitUntil(() => dog.IsAvailableForSocial, 20f);
            long before = Game.Score.Points;
            Assert.IsTrue(Game.Yard.Ball.Throw(new Vector2(4f, -2f)));
            Assert.IsTrue(Game.Yard.Ball.InPlay);
            Assert.IsFalse(Game.Yard.Ball.Throw(new Vector2(0f, -2f)), "one ball at a time");
            Assert.AreEqual(dog, Game.Yard.Ball.Fetcher);
            yield return WaitUntil(() => !Game.Yard.Ball.InPlay, 30f);
            Assert.Greater(Game.Score.Points, before, "fetching pays");
            Assert.IsFalse(dog.Scripted, "the dog is free again");

            // ---- open mission level 1 (finish dog level 1) and play the buried bone mission
            int lastOfLevel1 = 0;
            foreach (var b in BreedCatalog.UnlockOrder) if (b.Level == 1) lastOfLevel1 = b.UnlockOrder;
            Game.Flow.GrantPoints(BreedCatalog.UnlockOrder[lastOfLevel1].Threshold, "Test");
            Assert.IsTrue(Game.Missions.IsLevelOpen(1));

            var mission = Missions.Get(MissionId.BuriedBone);
            var team = Game.Missions.BestTeam(mission);
            Assert.IsNotNull(team, "a level 1 team exists");
            int yardDogs = Game.Yard.Count;
            long points = Game.Score.Points;
            long reward = -1;
            Assert.IsTrue(Game.Yard.Missions.Play(mission, team, r => reward = r));
            Assert.IsTrue(MissionRunner.IsRunning);
            Assert.IsFalse(Game.Yard.Missions.Play(mission, team), "one mission at a time");
            yield return null;
            foreach (var d in Game.Yard.Dogs) Assert.IsFalse(d.gameObject.activeSelf, "yard dogs step out during a mission");

            yield return WaitUntil(() => !MissionRunner.IsRunning, 90f);
            Assert.Greater(reward, 0);
            Assert.AreEqual(points + reward, Game.Score.Points);
            Assert.IsTrue(Game.Missions.IsDone(MissionId.BuriedBone));
            Assert.Contains("BuriedBone", Game.Save.missionsDone);
            Assert.AreEqual(yardDogs, Game.Yard.Count);
            foreach (var d in Game.Yard.Dogs) Assert.IsTrue(d.gameObject.activeSelf, "the yard dogs are back");
            Assert.AreEqual(0, Object.FindObjectsByType<DogController>(FindObjectsSortMode.None).Length - yardDogs, "the team went home");
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, end, "timed out");
                yield return null;
            }
        }
    }
}
