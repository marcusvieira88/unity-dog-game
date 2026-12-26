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
        public void HasFiftyBreedsInTierOrder()
        {
            Assert.AreEqual(50, BreedCatalog.Count);
            int[] perTier = new int[5];
            SizeTier last = SizeTier.Toy;
            foreach (var b in BreedCatalog.All)
            {
                Assert.GreaterOrEqual((int)b.Tier, (int)last, $"{b.Name} is out of tier order");
                last = b.Tier;
                perTier[(int)b.Tier]++;
            }
            CollectionAssert.AreEqual(new[] { 10, 12, 14, 10, 4 }, perTier);
        }

        [Test]
        public void ThresholdsStartAtZeroAndStrictlyIncrease()
        {
            Assert.AreEqual(0, BreedCatalog.Get(0).Threshold);
            for (int i = 1; i < BreedCatalog.Count; i++)
                Assert.Greater(BreedCatalog.Get(i).Threshold, BreedCatalog.Get(i - 1).Threshold, $"breed {i}");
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
            var unlocks = new UnlockService(save, BreedCatalog.All);
            var first = unlocks.CollectNewUnlocks(BreedCatalog.Get(3).Threshold);
            Assert.AreEqual(3, first.Count); // breeds 1, 2, 3 (0 is the starter)
            Assert.AreEqual(0, unlocks.CollectNewUnlocks(BreedCatalog.Get(3).Threshold).Count);
            Assert.AreEqual(BreedCatalog.Get(4), unlocks.NextLocked);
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
