using System;
using System.Collections.Generic;

namespace PawfectPark.Data
{
    /// <summary>All tunable numbers in one place.</summary>
    public static class GameBalance
    {
        public static readonly int[] TierBasePoints = { 1, 2, 4, 8, 15 };
        public static readonly float[] TierTrickMultiplier = { 5f, 5f, 6f, 6f, 8f };

        public const float AffectionBonusPerLevel = 0.15f;
        public const int MaxAffectionLevel = 10;

        /// <summary>Index i = total xp needed to reach level i + 1.</summary>
        public static readonly int[] AffectionXpThresholds = { 0, 10, 25, 50, 90, 150, 240, 370, 550, 800 };

        public const int PetXp = 1;
        public const int TrickXp = 5;

        public const float ComboStep = 0.1f;
        public const float ComboMax = 3f;
        public const float ComboWindowSeconds = 1.5f;

        public const int MaxYardDogs = 4;

        // dogs playing together
        public const float SocialMinGapSeconds = 6f;
        public const float SocialMaxGapSeconds = 12f;
        public const int SocialXp = 2;
        /// <summary>Each dog in a finished interaction earns this many "pets" worth of points.</summary>
        public const int SocialPointsInPets = 3;
        public const float CopycatChance = 0.35f;
        /// <summary>A copycat earns this share of the trick's normal points.</summary>
        public const float CopycatPointsShare = 0.5f;
        public const int InterstitialEveryNUnlocks = 3;

        // ball play and missions
        /// <summary>A fetch pays this many pets' worth of points plus one per Fetching star.</summary>
        public const int FetchPointsInPets = 2;
        public const int FetchXp = 3;
        public const int MissionXp = 25;

        /// <summary>
        /// Dogs unlock in levels of five. Every level has a toy, small, medium and large dog, plus one extra
        /// (from the tiers with more breeds than levels). 20 levels x 5 = all 100 breeds
        /// (20 toy, 24 small, 28 medium, 20 large, 8 giant).
        /// </summary>
        public const int BreedsPerLevel = 5;
        public static readonly SizeTier[] LevelExtras =
        {
            SizeTier.Medium, SizeTier.Small, SizeTier.Giant, SizeTier.Medium, SizeTier.Giant,
            SizeTier.Medium, SizeTier.Small, SizeTier.Giant, SizeTier.Medium, SizeTier.Giant,
            SizeTier.Medium, SizeTier.Small, SizeTier.Giant, SizeTier.Medium, SizeTier.Giant,
            SizeTier.Medium, SizeTier.Small, SizeTier.Giant, SizeTier.Medium, SizeTier.Giant,
        };
        public static int LevelCount => LevelExtras.Length;

        /// <summary>
        /// The sizes a level unlocks, in order: smallest, biggest, next smallest, next biggest, …
        /// so the park alternates small and big friends instead of a run of the same size.
        /// </summary>
        public static List<SizeTier> LevelTiers(int level)
        {
            var tiers = new List<SizeTier> { SizeTier.Toy, SizeTier.Small, SizeTier.Medium, SizeTier.Large, LevelExtras[level] };
            tiers.Sort();
            var ordered = new List<SizeTier>(tiers.Count);
            int lo = 0, hi = tiers.Count - 1;
            for (bool small = true; lo <= hi; small = !small)
                ordered.Add(small ? tiers[lo++] : tiers[hi--]);
            return ordered;
        }

        public const float UnlockBase = 25f;
        public const float UnlockGrowth = 1.125f; // 100 breeds: the last one needs about 2.6 million points

        /// <summary>Points needed for the breed at unlock position <paramref name="index"/> (0 = starter dog).</summary>
        public static long UnlockThreshold(int index)
        {
            if (index <= 0) return 0;
            return RoundNice(UnlockBase * Math.Pow(UnlockGrowth, index - 1));
        }

        /// <summary>Rounds to two significant digits so thresholds read nicely (1,234 → 1,200).</summary>
        public static long RoundNice(double v)
        {
            if (v < 100) return (long)Math.Round(v);
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return (long)(Math.Round(v / magnitude) * magnitude);
        }

        public static string TierLabel(SizeTier tier)
        {
            switch (tier)
            {
                case SizeTier.Toy: return "Toy";
                case SizeTier.Small: return "Small";
                case SizeTier.Medium: return "Medium";
                case SizeTier.Large: return "Large";
                default: return "Giant";
            }
        }
    }

    public enum TrickId { Sit, Paw, RollOver, Jump, Spin, PlayDead }

    public sealed class TrickDefinition
    {
        public TrickId Id;
        public string Name;
        public int UnlockLevel;
        public float CooldownSeconds;
        public float PointMultiplier;
    }

    public static class Tricks
    {
        public static readonly IReadOnlyList<TrickDefinition> All = new[]
        {
            new TrickDefinition { Id = TrickId.Sit, Name = "Sit", UnlockLevel = 1, CooldownSeconds = 3f, PointMultiplier = 1.0f },
            new TrickDefinition { Id = TrickId.Paw, Name = "Paw", UnlockLevel = 2, CooldownSeconds = 4f, PointMultiplier = 1.2f },
            new TrickDefinition { Id = TrickId.RollOver, Name = "Roll Over", UnlockLevel = 3, CooldownSeconds = 6f, PointMultiplier = 1.5f },
            new TrickDefinition { Id = TrickId.Jump, Name = "Jump", UnlockLevel = 5, CooldownSeconds = 8f, PointMultiplier = 1.8f },
            new TrickDefinition { Id = TrickId.Spin, Name = "Spin", UnlockLevel = 7, CooldownSeconds = 10f, PointMultiplier = 2.2f },
            new TrickDefinition { Id = TrickId.PlayDead, Name = "Play Dead", UnlockLevel = 9, CooldownSeconds = 14f, PointMultiplier = 3.0f },
        };

        public static TrickDefinition Get(TrickId id) => All[(int)id];
    }
}
