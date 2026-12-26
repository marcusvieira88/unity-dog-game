using System.IO;
using NUnit.Framework;
using PawfectPark.Data;
using PawfectPark.Systems;
using UnityEngine;

namespace PawfectPark.Tests
{
    public class BreedCatalogTests
    {
        [Test]
        public void HasHundredBreedsAcrossTheSizes()
        {
            Assert.AreEqual(100, BreedCatalog.Count);
            int[] perTier = new int[5];
            foreach (var b in BreedCatalog.All) perTier[(int)b.Tier]++;
            CollectionAssert.AreEqual(new[] { 20, 24, 28, 20, 8 }, perTier);

            // saves store list positions, so the first 50 never move and new breeds are appended after them;
            // each half is in size order
            for (int half = 0; half < 2; half++)
            {
                SizeTier last = SizeTier.Toy;
                for (int i = half * 50; i < half * 50 + 50; i++)
                {
                    var b = BreedCatalog.Get(i);
                    Assert.AreEqual(i, b.Index);
                    Assert.GreaterOrEqual((int)b.Tier, (int)last, $"{b.Name} is out of tier order");
                    last = b.Tier;
                }
            }
            Assert.AreEqual("Chihuahua", BreedCatalog.Get(0).Name, "the starter dog keeps index 0");
        }

        [Test]
        public void IncludesBorzoiAndSaintBernard()
        {
            bool borzoi = false, saint = false;
            foreach (var b in BreedCatalog.All)
            {
                if (b.Name == "Borzoi") { borzoi = true; Assert.AreEqual(BreedGroup.Sighthound, b.Group); Assert.AreEqual(SizeTier.Large, b.Tier); }
                if (b.Name == "Saint Bernard") { saint = true; Assert.AreEqual(SizeTier.Giant, b.Tier); Assert.IsTrue((b.Talents & Talent.Rescue) != 0); }
            }
            Assert.IsTrue(borzoi && saint);
        }

        [Test]
        public void ThresholdsStartAtZeroAndStrictlyIncreaseInUnlockOrder()
        {
            var order = BreedCatalog.UnlockOrder;
            Assert.AreEqual(BreedCatalog.Get(0), order[0], "the starter dog unlocks first");
            Assert.AreEqual(0, order[0].Threshold);
            for (int i = 1; i < order.Count; i++)
            {
                Assert.AreEqual(i, order[i].UnlockOrder);
                Assert.Greater(order[i].Threshold, order[i - 1].Threshold, $"unlock {i}");
            }
        }

        [Test]
        public void UnlockOrderCoversEveryBreedOnce()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (var b in BreedCatalog.UnlockOrder) Assert.IsTrue(seen.Add(b.Index), b.Name);
            Assert.AreEqual(BreedCatalog.Count, seen.Count);
        }

        [Test]
        public void LevelsAlternateSmallAndBigDogs()
        {
            // Toy, Large, Small, Medium, Medium: smallest, biggest, next smallest, next biggest, …
            CollectionAssert.AreEqual(
                new[] { SizeTier.Toy, SizeTier.Large, SizeTier.Small, SizeTier.Medium, SizeTier.Medium },
                GameBalance.LevelTiers(0));
            CollectionAssert.AreEqual(
                new[] { SizeTier.Toy, SizeTier.Giant, SizeTier.Small, SizeTier.Large, SizeTier.Medium },
                GameBalance.LevelTiers(2));

            // every level opens with its smallest dog, then its biggest
            for (int level = 1; level <= GameBalance.LevelCount; level++)
            {
                var tiers = new System.Collections.Generic.List<SizeTier>();
                foreach (var b in BreedCatalog.InLevel(level)) tiers.Add(b.Tier);
                var sorted = new System.Collections.Generic.List<SizeTier>(tiers);
                sorted.Sort();
                Assert.AreEqual(sorted[0], tiers[0], $"level {level} starts small");
                Assert.AreEqual(sorted[sorted.Count - 1], tiers[1], $"level {level} goes big second");
                Assert.AreEqual(sorted[1], tiers[2], $"level {level} goes small again third");
            }
        }

        [Test]
        public void EachLevelHasFiveDogsAndEverySizeUpToLarge()
        {
            for (int level = 1; level <= GameBalance.LevelCount; level++)
            {
                var tiers = new System.Collections.Generic.List<SizeTier>();
                foreach (var b in BreedCatalog.InLevel(level)) tiers.Add(b.Tier);
                Assert.AreEqual(GameBalance.BreedsPerLevel, tiers.Count, $"level {level}");
                foreach (var t in new[] { SizeTier.Toy, SizeTier.Small, SizeTier.Medium, SizeTier.Large })
                    CollectionAssert.Contains(tiers, t, $"level {level} has no {t} dog");
            }
            // a level only starts once the previous one is complete
            var order = BreedCatalog.UnlockOrder;
            for (int i = 1; i < order.Count; i++) Assert.GreaterOrEqual(order[i].Level, order[i - 1].Level);
        }

        [Test]
        public void NamesAreUnique()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (var b in BreedCatalog.All) Assert.IsTrue(names.Add(b.Name), b.Name);
        }
    }

    public class ScoreTests
    {
        [Test]
        public void PetPointsFollowFormula()
        {
            // base 1 × (1 + 0.15×1) × combo 1 × boost 1 = 1.15 → 1
            Assert.AreEqual(1, ScoreService.PetPoints(SizeTier.Toy, 1, 1f, 1f));
            // base 15 × (1 + 0.15×10) × 3 × 2 = 225
            Assert.AreEqual(225, ScoreService.PetPoints(SizeTier.Giant, 10, 3f, 2f));
        }

        [Test]
        public void TrickPointsUseTierAndTrickMultipliers()
        {
            var playDead = Tricks.Get(TrickId.PlayDead);
            // 8 × 2.35 × 6 × 3 × 1 = 338.4 → 338
            Assert.AreEqual(338, ScoreService.TrickPoints(SizeTier.Large, 9, playDead, 1f));
        }

        [Test]
        public void BoostExpires()
        {
            float now = 0f;
            var score = new ScoreService(new SaveData(), () => now);
            score.SetBoost(2f, 60f);
            Assert.AreEqual(2f, score.BoostMultiplier);
            now = 59f; score.Tick();
            Assert.AreEqual(2f, score.BoostMultiplier);
            now = 61f; score.Tick();
            Assert.AreEqual(1f, score.BoostMultiplier);
        }
    }

    public class ComboTests
    {
        [Test]
        public void BuildsUpAndDecays()
        {
            float now = 0f;
            var combo = new ComboTracker(() => now);
            Assert.AreEqual(1f, combo.Register(), 1e-4);
            now = 0.5f; Assert.AreEqual(1.1f, combo.Register(), 1e-4);
            now = 1.0f; Assert.AreEqual(1.2f, combo.Register(), 1e-4);
            now = 3.0f; Assert.AreEqual(1f, combo.Current, 1e-4);
            Assert.AreEqual(1f, combo.Register(), 1e-4);
        }

        [Test]
        public void IsCappedAtMax()
        {
            float now = 0f;
            var combo = new ComboTracker(() => now);
            for (int i = 0; i < 100; i++) { combo.Register(); now += 0.1f; }
            Assert.AreEqual(GameBalance.ComboMax, combo.Current, 1e-4);
        }
    }

    public class AffectionAndUnlockTests
    {
        [Test]
        public void AffectionLevelsUpAtThresholds()
        {
            var save = new SaveData();
            save.Normalize(BreedCatalog.Count);
            var aff = new AffectionService(save);
            Assert.AreEqual(1, aff.Level(0));
            Assert.AreEqual(0, aff.AddXp(0, 9));
            Assert.AreEqual(2, aff.AddXp(0, 1));
            aff.AddXp(0, 10_000);
            Assert.AreEqual(GameBalance.MaxAffectionLevel, aff.Level(0));
            Assert.AreEqual(1f, aff.Progress01(0));
        }

        [Test]
        public void UnlocksAreReportedOnce()
        {
            var save = new SaveData();
            save.Normalize(BreedCatalog.Count);
            var order = BreedCatalog.UnlockOrder;
            var unlocks = new UnlockService(save, order);
            var first = unlocks.CollectNewUnlocks(order[3].Threshold);
            Assert.AreEqual(3, first.Count); // unlocks 1, 2, 3 (0 is the starter)
            CollectionAssert.AreEqual(new[] { order[1], order[2], order[3] }, first);
            Assert.AreEqual(0, unlocks.CollectNewUnlocks(order[3].Threshold).Count);
            Assert.AreEqual(order[4], unlocks.NextLocked);
        }

        [Test]
        public void TricksRespectLevelAndCooldown()
        {
            float now = 0f;
            var tricks = new TrickService(() => now);
            var sit = Tricks.Get(TrickId.Sit);
            var jump = Tricks.Get(TrickId.Jump);
            Assert.IsFalse(tricks.TryStart(0, jump, 1), "jump is locked at level 1");
            Assert.IsTrue(tricks.TryStart(0, sit, 1));
            Assert.IsFalse(tricks.TryStart(0, sit, 1), "on cooldown");
            Assert.IsTrue(tricks.TryStart(1, sit, 1), "cooldowns are per breed");
            now = sit.CooldownSeconds + 0.01f;
            Assert.IsTrue(tricks.TryStart(0, sit, 1));
        }
    }

    public class SaveTests
    {
        [Test]
        public void RoundTripsAndNormalizes()
        {
            var path = Path.Combine(Path.GetTempPath(), "pawfect-test-" + System.Guid.NewGuid() + ".json");
            try
            {
                var svc = new SaveService(path);
                var data = svc.Load();
                Assert.AreEqual(BreedCatalog.Count, data.affectionXp.Count);
                CollectionAssert.Contains(data.unlocked, 0);
                CollectionAssert.AreEqual(new[] { 0 }, data.yard);

                data.points = 1234;
                data.unlocked.Add(5);
                data.yard.Add(5);
                data.affectionXp[5] = 42;
                data.grantedRewardIds.Add("grant-1");
                svc.Save(data);

                var loaded = new SaveService(path).Load();
                Assert.AreEqual(1234, loaded.points);
                CollectionAssert.Contains(loaded.yard, 5);
                Assert.AreEqual(42, loaded.affectionXp[5]);
                CollectionAssert.Contains(loaded.grantedRewardIds, "grant-1");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Test]
        public void CorruptFileStartsFresh()
        {
            var path = Path.Combine(Path.GetTempPath(), "pawfect-test-" + System.Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{ not json");
            try
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
                var data = new SaveService(path).Load();
                Assert.AreEqual(0, data.points);
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                File.Delete(path);
            }
        }
    }
}
