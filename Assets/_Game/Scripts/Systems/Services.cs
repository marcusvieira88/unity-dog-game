using System;
using System.Collections.Generic;
using PawfectPark.Data;
using UnityEngine;

namespace PawfectPark.Systems
{
    /// <summary>Owns the points total and the global boost multiplier.</summary>
    public sealed class ScoreService
    {
        readonly SaveData save;
        readonly Func<float> now;

        public event Action<long> PointsChanged;
        public event Action BoostChanged;

        public ScoreService(SaveData save, Func<float> now)
        {
            this.save = save;
            this.now = now;
        }

        public long Points => save.points;
        public float BoostMultiplier { get; private set; } = 1f;
        public float BoostEndsAt { get; private set; }
        public float BoostRemaining => BoostMultiplier > 1f ? Mathf.Max(0f, BoostEndsAt - now()) : 0f;

        public long Add(long amount)
        {
            if (amount <= 0) return 0;
            save.points += amount;
            PointsChanged?.Invoke(save.points);
            return amount;
        }

        /// <summary>Starts (or extends) a points boost, e.g. 2x for 60 seconds.</summary>
        public void SetBoost(float multiplier, float seconds)
        {
            float start = BoostMultiplier > 1f ? Mathf.Max(BoostEndsAt, now()) : now();
            BoostMultiplier = Mathf.Max(BoostMultiplier, multiplier);
            BoostEndsAt = start + seconds;
            BoostChanged?.Invoke();
        }

        public void Tick()
        {
            if (BoostMultiplier > 1f && now() >= BoostEndsAt)
            {
                BoostMultiplier = 1f;
                BoostChanged?.Invoke();
            }
        }

        public static long PetPoints(SizeTier tier, int affectionLevel, float combo, float boost)
        {
            double v = GameBalance.TierBasePoints[(int)tier]
                       * (1.0 + GameBalance.AffectionBonusPerLevel * affectionLevel)
                       * combo * boost;
            return Math.Max(1L, (long)Math.Round(v));
        }

        public static long TrickPoints(SizeTier tier, int affectionLevel, TrickDefinition trick, float boost)
        {
            double v = GameBalance.TierBasePoints[(int)tier]
                       * (1.0 + GameBalance.AffectionBonusPerLevel * affectionLevel)
                       * GameBalance.TierTrickMultiplier[(int)tier]
                       * trick.PointMultiplier * boost;
            return Math.Max(1L, (long)Math.Round(v));
        }
    }

    /// <summary>Quick successive pets build a combo multiplier that decays when idle.</summary>
    public sealed class ComboTracker
    {
        readonly Func<float> now;
        float lastTime = -999f;
        float combo = 1f;

        public ComboTracker(Func<float> now) { this.now = now; }

        public float Current => now() - lastTime > GameBalance.ComboWindowSeconds ? 1f : combo;

        public float Register()
        {
            float t = now();
            combo = t - lastTime <= GameBalance.ComboWindowSeconds
                ? Mathf.Min(GameBalance.ComboMax, combo + GameBalance.ComboStep)
                : 1f;
            lastTime = t;
            return combo;
        }
    }

    /// <summary>Per-breed affection xp → level (1..10).</summary>
    public sealed class AffectionService
    {
        readonly SaveData save;

        public AffectionService(SaveData save) { this.save = save; }

        public int Xp(int breed) => save.affectionXp[breed];

        public int Level(int breed) => LevelForXp(save.affectionXp[breed]);

        public static int LevelForXp(int xp)
        {
            var t = GameBalance.AffectionXpThresholds;
            int level = 1;
            for (int i = 1; i < t.Length; i++)
                if (xp >= t[i]) level = i + 1;
            return Mathf.Min(level, GameBalance.MaxAffectionLevel);
        }

        public float Progress01(int breed)
        {
            int xp = save.affectionXp[breed];
            int level = LevelForXp(xp);
            var t = GameBalance.AffectionXpThresholds;
            if (level >= GameBalance.MaxAffectionLevel) return 1f;
            return Mathf.InverseLerp(t[level - 1], t[level], xp);
        }

        /// <summary>Adds xp; returns the new level if it went up, otherwise 0.</summary>
        public int AddXp(int breed, int xp)
        {
            int before = Level(breed);
            save.affectionXp[breed] += xp;
            int after = Level(breed);
            return after > before ? after : 0;
        }
    }

    /// <summary>Tracks which breeds are unlocked and finds newly reached thresholds.</summary>
    public sealed class UnlockService
    {
        readonly SaveData save;
        readonly IReadOnlyList<BreedDefinition> catalog;

        /// <param name="unlockOrder">Breeds in unlock order, normally <see cref="BreedCatalog.UnlockOrder"/>.</param>
        public UnlockService(SaveData save, IReadOnlyList<BreedDefinition> unlockOrder)
        {
            this.save = save;
            catalog = unlockOrder;
        }

        public int UnlockedCount => save.unlocked.Count;
        public bool IsUnlocked(int index) => save.unlocked.Contains(index);

        public BreedDefinition NextLocked
        {
            get
            {
                foreach (var b in catalog)
                    if (!save.unlocked.Contains(b.Index)) return b;
                return null;
            }
        }

        public List<BreedDefinition> CollectNewUnlocks(long points)
        {
            var result = new List<BreedDefinition>();
            foreach (var b in catalog)
            {
                if (points < b.Threshold) break; // unlock order is sorted by threshold
                if (save.unlocked.Contains(b.Index)) continue;
                save.unlocked.Add(b.Index);
                result.Add(b);
            }
            return result;
        }
    }

    /// <summary>Trick cooldowns, tracked per breed.</summary>
    public sealed class TrickService
    {
        readonly Func<float> now;
        readonly Dictionary<(int, TrickId), float> readyAt = new Dictionary<(int, TrickId), float>();

        public TrickService(Func<float> now) { this.now = now; }

        public static bool IsUnlocked(TrickDefinition trick, int affectionLevel) => affectionLevel >= trick.UnlockLevel;

        public float Remaining(int breed, TrickId id) =>
            readyAt.TryGetValue((breed, id), out var t) ? Mathf.Max(0f, t - now()) : 0f;

        public float Cooldown01(int breed, TrickDefinition trick) =>
            Mathf.Clamp01(Remaining(breed, trick.Id) / trick.CooldownSeconds);

        public bool TryStart(int breed, TrickDefinition trick, int affectionLevel)
        {
            if (!IsUnlocked(trick, affectionLevel) || Remaining(breed, trick.Id) > 0f) return false;
            readyAt[(breed, trick.Id)] = now() + trick.CooldownSeconds;
            return true;
        }
    }

    /// <summary>Which missions are open, which are done, and what finishing one pays.</summary>
    public sealed class MissionService
    {
        readonly SaveData save;
        readonly UnlockService unlocks;
        readonly IReadOnlyList<BreedDefinition> catalog;

        public MissionService(SaveData save, UnlockService unlocks, IReadOnlyList<BreedDefinition> catalog)
        {
            this.save = save;
            this.unlocks = unlocks;
            this.catalog = catalog;
        }

        public bool IsDone(MissionId id) => save.missionsDone.Contains(id.ToString());
        public int DoneCount => save.missionsDone.Count;

        /// <summary>The dog unlock level the park is on (every earlier level is complete). 21 once all dogs are found.</summary>
        public int DogLevel => unlocks.NextLocked?.Level ?? GameBalance.LevelCount + 1;

        public bool IsLevelOpen(int level) => LockReason(level) == null;

        /// <summary>Why a mission level is still closed, or null when it is open.</summary>
        public string LockReason(int level)
        {
            if (level > 1)
                foreach (var m in Missions.InLevel(level - 1))
                    if (!IsDone(m.Id)) return $"Finish the level {level - 1} missions first";
            int gate = Missions.LevelGate[level - 1];
            if (DogLevel < gate) return $"Reach dog level {gate} in the park";
            return null;
        }

        public bool IsOpen(MissionId id) => IsLevelOpen(Missions.Get(id).Level);

        /// <summary>Open missions that have never been finished.</summary>
        public int NewCount
        {
            get
            {
                int n = 0;
                foreach (var m in Missions.All) if (!IsDone(m.Id) && IsOpen(m.Id)) n++;
                return n;
            }
        }

        public List<BreedDefinition> UnlockedDogs()
        {
            var list = new List<BreedDefinition>();
            foreach (var b in catalog) if (unlocks.IsUnlocked(b.Index)) list.Add(b);
            return list;
        }

        public List<BreedDefinition> BestTeam(MissionDefinition m) => Missions.BestTeam(m, UnlockedDogs());

        /// <summary>Marks the mission done and returns the points it pays (a quarter on a replay).</summary>
        public long Complete(MissionDefinition m, IReadOnlyList<BreedDefinition> team)
        {
            bool replay = IsDone(m.Id);
            long reward = Missions.RewardFor(m, team, replay);
            if (!replay) save.missionsDone.Add(m.Id.ToString());
            return reward;
        }
    }
}
