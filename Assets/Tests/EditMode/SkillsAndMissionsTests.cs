using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawfectPark.Audio;
using PawfectPark.Data;
using PawfectPark.Dogs;
using PawfectPark.Systems;

namespace PawfectPark.Tests
{
    public class SkillTests
    {
        static BreedDefinition Breed(string name) => BreedCatalog.All.First(b => b.Name == name);

        [Test]
        public void ThereAreThirtyNamedSkills()
        {
            Assert.AreEqual(30, Skills.Count);
            Assert.AreEqual(30, System.Enum.GetValues(typeof(SkillId)).Length);
            for (int i = 0; i < Skills.Count; i++)
            {
                Assert.AreEqual((SkillId)i, Skills.All[i].Id, "table is in enum order");
                Assert.IsNotEmpty(Skills.All[i].Name);
                Assert.IsNotEmpty(Skills.All[i].Description);
            }
            Assert.AreEqual(30, Skills.All.Select(s => s.Name).Distinct().Count());
        }

        [Test]
        public void EveryBreedHasStarsForEverySkillAndAFewSpecialities()
        {
            foreach (var b in BreedCatalog.All)
            {
                Assert.AreEqual(Skills.Count, b.Skills.Length, b.Name);
                foreach (int s in b.Skills) Assert.That(s, Is.InRange(1, Skills.MaxStars), b.Name);
                Assert.GreaterOrEqual(Skills.Top(b, Skills.Count).Count, 3, $"{b.Name} is good at something");
            }
        }

        [Test]
        public void EverySkillHasExperts()
        {
            for (int i = 0; i < Skills.Count; i++)
            {
                int fives = BreedCatalog.All.Count(b => b.Skills[i] == 5);
                int fours = BreedCatalog.All.Count(b => b.Skills[i] >= 4);
                Assert.IsTrue(fives >= 1 || fours >= 3, $"{(SkillId)i}: {fives} five-star and {fours} four-star dogs");
            }
        }

        [Test]
        public void SkillsFollowWhatTheDogIsLike()
        {
            float Avg(SizeTier t, SkillId s) => (float)BreedCatalog.All.Where(b => b.Tier == t).Average(b => b.Stars(s));
            Assert.Greater(Avg(SizeTier.Toy, SkillId.Tunneling), Avg(SizeTier.Giant, SkillId.Tunneling), "small dogs fit into holes");
            Assert.Greater(Avg(SizeTier.Giant, SkillId.Pulling), Avg(SizeTier.Toy, SkillId.Pulling), "big dogs pull");
            for (int t = 1; t < 5; t++)
                Assert.GreaterOrEqual(Avg((SizeTier)t, SkillId.DeepBark), Avg((SizeTier)(t - 1), SkillId.DeepBark), "deeper bark with size");

            float Smart(int smarts) => (float)BreedCatalog.All.Where(b => b.Smarts == smarts).Average(b => b.Stars(SkillId.PuzzleSolving));
            Assert.Greater(Smart(5), Smart(2), "clever dogs solve puzzles");

            Assert.GreaterOrEqual(Breed("Bloodhound").Stars(SkillId.Sniffing), 5);
            Assert.GreaterOrEqual(Breed("Border Collie").Stars(SkillId.Herding), 5);
            Assert.GreaterOrEqual(Breed("Greyhound").Stars(SkillId.Sprinting), 5);
            Assert.GreaterOrEqual(Breed("Saint Bernard").Stars(SkillId.SearchRescue), 4);
            Assert.GreaterOrEqual(Breed("Dachshund").Stars(SkillId.Tunneling), 4);
        }

        [Test]
        public void TopSkillsAreStrongestFirst()
        {
            var b = Breed("Labrador Retriever");
            var top = Skills.Top(b, 3);
            Assert.AreEqual(3, top.Count);
            for (int i = 1; i < top.Count; i++) Assert.GreaterOrEqual(b.Stars(top[i - 1]), b.Stars(top[i]));
            Assert.AreEqual("★★★☆☆", Skills.StarText(3));
        }

        [Test]
        public void BarkGetsDeeperWithEveryBitOfSize()
        {
            float last = float.MaxValue;
            for (float scale = 0.3f; scale <= 1.6f; scale += 0.05f)
            {
                float p = DogVoice.PitchForSize(scale);
                Assert.Less(p, last, $"scale {scale:0.00}");
                last = p;
            }
            // within a size group too: the biggest giant sounds deeper than the smallest
            var giants = BreedCatalog.All.Where(b => b.Tier == SizeTier.Giant).OrderBy(b => b.Visual.Scale).ToList();
            Assert.Less(DogVoice.VoicePitchFor(giants.Last()), DogVoice.VoicePitchFor(giants.First()));
        }
    }

    public class MissionTests
    {
        [Test]
        public void TwelveMissionsThreePerLevel()
        {
            Assert.AreEqual(12, Missions.All.Length);
            for (int i = 0; i < Missions.All.Length; i++) Assert.AreEqual((MissionId)i, Missions.All[i].Id);
            for (int level = 1; level <= Missions.LevelCount; level++)
                Assert.AreEqual(Missions.PerLevel, Missions.InLevel(level).Count(), $"level {level}");
            foreach (var m in Missions.All)
            {
                Assert.AreEqual(3, m.Roles.Length, m.Title);
                Assert.Greater(m.Reward, 0);
                foreach (var r in m.Roles) StringAssert.Contains("{dog}", r.Action);
            }
        }

        [Test]
        public void RewardsGrowWithTheLevel()
        {
            for (int level = 2; level <= Missions.LevelCount; level++)
                Assert.Greater(Missions.InLevel(level).Min(m => m.Reward), Missions.InLevel(level - 1).Max(m => m.Reward));
        }

        [Test]
        public void EveryMissionCanBeDoneWithTheDogsFoundWhenItOpens()
        {
            foreach (var m in Missions.All)
            {
                int gate = Missions.LevelGate[m.Level - 1];
                var dogs = BreedCatalog.All.Where(b => b.Level < gate).ToList();
                var team = Missions.BestTeam(m, dogs);
                Assert.IsNotNull(team, $"{m.Title} has no team by dog level {gate}");
                Assert.IsTrue(Missions.TeamReady(m, team), m.Title);
            }
        }

        [Test]
        public void TeamsNeedTheRightSkillsAndDifferentDogs()
        {
            var m = Missions.Get(MissionId.BuriedBone);
            var team = Missions.BestTeam(m, BreedCatalog.All);
            Assert.IsTrue(Missions.TeamReady(m, team));
            Assert.IsFalse(Missions.TeamReady(m, new[] { team[0], team[0], team[2] }), "one dog can't do two jobs");
            Assert.IsFalse(Missions.TeamReady(m, new[] { team[0], team[1], null }), "every job needs a dog");
            Assert.IsFalse(Missions.TeamReady(m, new[] { team[0], team[1] }));

            var weak = BreedCatalog.All.First(b => b.Stars(SkillId.Tunneling) < 3 && b != team[0] && b != team[1]);
            Assert.IsFalse(Missions.TeamReady(m, new[] { team[0], team[1], weak }), $"{weak.Name} can't tunnel");
        }

        [Test]
        public void BestTeamPicksTheMostStars()
        {
            var m = Missions.Get(MissionId.BuriedBone);
            var team = Missions.BestTeam(m, BreedCatalog.All);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(5, team[i].Stars(m.Roles[i].Skill), $"{m.Roles[i].Name}: {team[i].Name}");
        }

        [Test]
        public void RewardHasBonusForExtraStarsAndIsSmallerOnReplays()
        {
            var m = Missions.Get(MissionId.BuriedBone);  // needs 3/3/3
            // the first dogs in the catalog that can do each job
            var team = new List<BreedDefinition>();
            foreach (var role in m.Roles)
                team.Add(BreedCatalog.All.First(d => Missions.Fits(d, role) && !team.Contains(d)));
            int extra = 0;
            for (int i = 0; i < 3; i++) extra += team[i].Stars(m.Roles[i].Skill) - m.Roles[i].MinStars;
            Assert.AreEqual((long)System.Math.Round(m.Reward * (1 + 0.1 * extra)), Missions.RewardFor(m, team, false));

            var best = Missions.BestTeam(m, BreedCatalog.All);   // 5/5/5: 6 extra stars → +60%
            Assert.AreEqual((long)System.Math.Round(m.Reward * 1.6), Missions.RewardFor(m, best, false));
            Assert.AreEqual((long)System.Math.Round(m.Reward * 0.25 * 1.6), Missions.RewardFor(m, best, true));
        }

        [Test]
        public void LevelsOpenInOrderAndAfterTheDogGate()
        {
            var save = new SaveData();
            save.Normalize(BreedCatalog.Count);
            var order = BreedCatalog.UnlockOrder;
            var unlocks = new UnlockService(save, order);
            var service = new MissionService(save, unlocks, BreedCatalog.All);

            Assert.AreEqual(1, service.DogLevel);
            Assert.IsFalse(service.IsLevelOpen(1), "needs dog level 2");
            StringAssert.Contains("dog level 2", service.LockReason(1));
            Assert.AreEqual(0, service.NewCount);

            // finish dog levels 1-3
            int lastOfLevel3 = order.Last(b => b.Level == 3).UnlockOrder;
            unlocks.CollectNewUnlocks(order[lastOfLevel3].Threshold);
            Assert.AreEqual(4, service.DogLevel);
            Assert.IsTrue(service.IsLevelOpen(1));
            Assert.IsFalse(service.IsLevelOpen(2), "level 1 missions come first");
            StringAssert.Contains("level 1 missions", service.LockReason(2));
            Assert.AreEqual(3, service.NewCount);

            var m = Missions.Get(MissionId.BuriedBone);
            var team = service.BestTeam(m);
            Assert.IsNotNull(team);
            long reward = service.Complete(m, team);
            Assert.Greater(reward, 0);
            Assert.IsTrue(service.IsDone(m.Id));
            Assert.Less(service.Complete(m, team), reward, "replays pay less");
            Assert.AreEqual(1, service.DoneCount);

            foreach (var other in Missions.InLevel(1)) service.Complete(other, service.BestTeam(other));
            Assert.IsTrue(service.IsLevelOpen(2));
            Assert.AreEqual(3, service.NewCount);
        }
    }

    public class FetchTests
    {
        [Test]
        public void FasterDogsRunFasterAndGoodFetchersGoFirst()
        {
            var greyhound = BreedCatalog.All.First(b => b.Name == "Greyhound");
            var bulldog = BreedCatalog.All.First(b => b.Name == "Bulldog");
            Assert.Greater(FetchRules.RunSpeed(greyhound), FetchRules.RunSpeed(bulldog));

            var lab = BreedCatalog.All.First(b => b.Name == "Labrador Retriever");
            Assert.Greater(FetchRules.Eagerness(lab, 3f), FetchRules.Eagerness(bulldog, 3f));
            Assert.Greater(FetchRules.Eagerness(lab, 1f), FetchRules.Eagerness(lab, 6f), "closer is keener");
            Assert.AreEqual(lab.Stars(SkillId.Catching) >= 4, FetchRules.CanCatch(lab));
        }
    }
}
