using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawfectPark.Data
{
    /// <summary>The 30 things a dog can be good at. Missions ask for them; the collection shows them.</summary>
    public enum SkillId
    {
        Sniffing, Tracking, Digging, Tunneling, Fetching,
        Catching, Swimming, WaterRescue, Sprinting, Endurance,
        Jumping, Climbing, Pulling, Carrying, Guarding,
        Herding, DeepBark, AlarmBark, PestPatrol, PuzzleSolving,
        TrickMaster, SearchRescue, SnowTrekking, Comforting, Agility,
        Patience, Pointing, GentleMouth, KeenHearing, Charm,
    }

    public sealed class SkillInfo
    {
        public SkillId Id;
        public string Name;
        public string Description;
    }

    public static class Skills
    {
        public const int Count = 30;
        public const int MaxStars = 5;
        /// <summary>A dog "has" a skill (it shows on its card) from this many stars.</summary>
        public const int HasSkillStars = 3;

        public static readonly SkillInfo[] All =
        {
            S(SkillId.Sniffing, "Sniffing", "Smells things hidden under the grass"),
            S(SkillId.Tracking, "Tracking", "Follows a trail to the end"),
            S(SkillId.Digging, "Digging", "Digs holes in no time"),
            S(SkillId.Tunneling, "Tunneling", "Small enough to crawl into burrows"),
            S(SkillId.Fetching, "Fetching", "Brings the ball back, every time"),
            S(SkillId.Catching, "Catching", "Catches things in mid-air"),
            S(SkillId.Swimming, "Swimming", "Paddles happily through water"),
            S(SkillId.WaterRescue, "Water rescue", "Strong enough to pull friends out of water"),
            S(SkillId.Sprinting, "Sprinting", "Very fast over short distances"),
            S(SkillId.Endurance, "Endurance", "Keeps going all day"),
            S(SkillId.Jumping, "Jumping", "Jumps high"),
            S(SkillId.Climbing, "Climbing", "Scrambles up rocks and logs"),
            S(SkillId.Pulling, "Pulling", "Pulls sleds and stuck carts"),
            S(SkillId.Carrying, "Carrying", "Carries heavy loads"),
            S(SkillId.Guarding, "Guarding", "Keeps watch over its friends"),
            S(SkillId.Herding, "Herding", "Rounds up ducks, sheep and people"),
            S(SkillId.DeepBark, "Deep bark", "A booming bark that scares trouble away"),
            S(SkillId.AlarmBark, "Alarm bark", "Yaps the moment something is wrong"),
            S(SkillId.PestPatrol, "Pest patrol", "Chases squirrels and mice off"),
            S(SkillId.PuzzleSolving, "Puzzle solving", "Figures out latches and knots"),
            S(SkillId.TrickMaster, "Trick master", "Learns new tricks fast"),
            S(SkillId.SearchRescue, "Search & rescue", "Finds lost friends"),
            S(SkillId.SnowTrekking, "Snow trekking", "Happy in deep snow"),
            S(SkillId.Comforting, "Comforting", "Cheers up anyone who is sad"),
            S(SkillId.Agility, "Agility", "Weaves, balances and turns on a dime"),
            S(SkillId.Patience, "Patience", "Sits still for a very long time"),
            S(SkillId.Pointing, "Pointing", "Freezes and points at what it found"),
            S(SkillId.GentleMouth, "Gentle mouth", "Carries things without a scratch"),
            S(SkillId.KeenHearing, "Keen hearing", "Hears a squeak from across the park"),
            S(SkillId.Charm, "Charm", "Wins everybody's heart"),
        };

        static SkillInfo S(SkillId id, string name, string description) => new SkillInfo { Id = id, Name = name, Description = description };

        public static SkillInfo Get(SkillId id) => All[(int)id];
        public static string Name(SkillId id) => All[(int)id].Name;

        /// <summary>"★★★☆☆" for 3 of 5.</summary>
        public static string StarText(int stars) =>
            new string('★', Mathf.Clamp(stars, 0, MaxStars)) + new string('☆', MaxStars - Mathf.Clamp(stars, 0, MaxStars));

        /// <summary>The breed's best skills, strongest first (ties keep the list order).</summary>
        public static List<SkillId> Top(BreedDefinition b, int count, int minStars = HasSkillStars)
        {
            var list = new List<SkillId>();
            for (int i = 0; i < Count; i++) if (b.Skills[i] >= minStars) list.Add((SkillId)i);
            list.Sort((x, y) => b.Skills[(int)y] != b.Skills[(int)x] ? b.Skills[(int)y].CompareTo(b.Skills[(int)x]) : x.CompareTo(y));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }
    }

    /// <summary>
    /// Turns what a breed is like (group, size, strength, smarts, build, coat, talents) into stars for every skill.
    /// Pure functions, so the whole table is unit tested.
    /// </summary>
    public static class SkillRules
    {
        /// <summary>Plain numbers (roughly 0–5) that the skill formulas combine.</summary>
        public struct Traits
        {
            public float Size;      // 0 toy … 4 giant
            public float Strength;  // body mass and leg thickness
            public float Speed;     // long legs, sighthounds
            public float Nose;      // scent hounds, long snouts
            public float Smarts;    // 1–5 from the catalog
            public float Energy;    // herding dogs and terriers never stop
            public float Coat;      // fluff, for snow
            public bool Small;      // toy or small: fits in a burrow
            public bool ShortLegs;  // dachshunds, corgis, bassets
            public bool FlatFace;   // pugs and bulldogs: no swimming, no long runs
            public bool UprightEars;
        }

        static readonly float[] GroupEnergy = { 2f, 5f, 3f, 3.5f, 5f, 4f, 3f, 4f };
        static readonly float[] GroupNose = { 2f, 3f, 5f, 2f, 3f, 4f, 3f, 2.5f };

        public static Traits TraitsOf(BreedDefinition b)
        {
            var v = b.Visual;
            float size = (int)b.Tier;
            var t = new Traits
            {
                Size = size,
                Smarts = b.Smarts,
                Energy = GroupEnergy[(int)b.Group],
                Coat = v.Fluff * 5f,
                Small = b.Tier <= SizeTier.Small,
                ShortLegs = v.LegLength < 0.36f,
                FlatFace = v.SnoutLength < 0.13f,
                UprightEars = v.Ear == EarType.Pointy || v.Ear == EarType.Bat,
            };
            t.Strength = Mathf.Clamp(size * 1.15f + (v.LegThickness - 1f) * 3f + 0.4f, 0f, 5f);
            float legs = Mathf.Clamp01((v.LegLength - 0.25f) / 0.7f);
            t.Speed = Mathf.Clamp(1f + legs * 3.2f + (b.Group == BreedGroup.Sighthound ? 1.8f : 0f)
                                  + (b.Group == BreedGroup.Herding || b.Group == BreedGroup.Sporting ? 0.6f : 0f)
                                  - (t.FlatFace ? 1f : 0f) - (t.ShortLegs ? 0.8f : 0f), 0f, 6f);
            t.Nose = Mathf.Clamp(GroupNose[(int)b.Group] + (v.SnoutLength > 0.38f ? 0.6f : 0f) - (t.FlatFace ? 1.2f : 0f)
                                 + (v.Ear == EarType.Floppy && v.EarSize > 0.9f ? 0.6f : 0f), 0f, 6f);
            if (b.Group == BreedGroup.Companion && b.Tier >= SizeTier.Medium) t.Energy = 1.5f; // bulldogs nap
            return t;
        }

        const float Specialise = 0.5f;

        public static int[] Compute(BreedDefinition b)
        {
            var t = TraitsOf(b);
            bool Has(Talent x) => (b.Talents & x) != 0;
            bool Is(BreedGroup g) => b.Group == g;
            var s = new float[Skills.Count];

            s[(int)SkillId.Sniffing] = t.Nose;
            s[(int)SkillId.Tracking] = t.Nose * 0.75f + t.Energy * 0.25f + (Is(BreedGroup.ScentHound) ? 0.6f : 0f) - 0.3f;
            s[(int)SkillId.Digging] = (Is(BreedGroup.Terrier) ? 4.2f : 1.4f) + (Has(Talent.Digger) ? 3f : 0f) + (t.ShortLegs ? 0.8f : 0f);
            s[(int)SkillId.Tunneling] = (b.Tier == SizeTier.Toy ? 4.4f : b.Tier == SizeTier.Small ? 3.6f : 0.6f)
                                        + (Is(BreedGroup.Terrier) || Has(Talent.Digger) ? 0.8f : 0f) - (t.Coat > 4f ? 0.5f : 0f);
            s[(int)SkillId.Fetching] = (Is(BreedGroup.Sporting) ? 4.6f : 1.2f) + t.Energy * 0.3f + (Has(Talent.Water) ? 0.4f : 0f)
                                       + (Is(BreedGroup.Herding) ? 1.4f : 0f) - (t.FlatFace ? 0.8f : 0f);
            s[(int)SkillId.Catching] = t.Speed * 0.35f + t.Energy * 0.35f + t.Smarts * 0.3f - 0.3f + (Is(BreedGroup.Herding) || Is(BreedGroup.Sporting) ? 0.9f : 0f);
            s[(int)SkillId.Swimming] = (Has(Talent.Water) ? 5.4f : Is(BreedGroup.Sporting) ? 3.2f : 1.5f) - (t.FlatFace || t.ShortLegs ? 1.5f : 0f);
            s[(int)SkillId.WaterRescue] = Has(Talent.Water) ? 1.6f + t.Strength * 0.75f : t.Strength * 0.35f;
            s[(int)SkillId.Sprinting] = t.Speed;
            s[(int)SkillId.Endurance] = t.Energy * 0.55f + t.Strength * 0.25f + (Is(BreedGroup.Spitz) ? 1f : 0f) + (Has(Talent.Sled) ? 1f : 0f)
                                        - (t.FlatFace ? 1.5f : 0f);
            s[(int)SkillId.Jumping] = t.Speed * 0.45f + t.Energy * 0.45f + (b.Tier == SizeTier.Medium ? 0.5f : 0f) - (t.ShortLegs ? 1.6f : 0f)
                                      - (b.Tier == SizeTier.Giant ? 1f : 0f);
            s[(int)SkillId.Climbing] = t.Energy * 0.5f + (b.Tier <= SizeTier.Medium ? 0.8f : 0f) + t.Smarts * 0.2f - (t.ShortLegs ? 0.8f : 0f);
            s[(int)SkillId.Pulling] = t.Strength * 0.85f + (Has(Talent.Sled) ? 1.8f : 0f) + (Is(BreedGroup.Working) ? 0.4f : 0f);
            s[(int)SkillId.Carrying] = t.Strength * 0.8f + (Is(BreedGroup.Working) ? 0.8f : 0f) + (Is(BreedGroup.Sporting) ? 0.3f : 0f);
            s[(int)SkillId.Guarding] = (Has(Talent.Guard) ? 2.6f : 0f) + (Is(BreedGroup.Working) ? 1.6f : Is(BreedGroup.Herding) ? 1.2f : 0.3f)
                                       + t.Size * 0.55f + t.Smarts * 0.15f - (Has(Talent.Lap) ? 1f : 0f);
            s[(int)SkillId.Herding] = Is(BreedGroup.Herding) ? 3.6f + t.Smarts * 0.3f : 0.8f + t.Energy * 0.1f;
            s[(int)SkillId.DeepBark] = 0.6f + t.Size * 1.1f + (Has(Talent.Guard) ? 0.4f : 0f);   // bigger dog, deeper bark
            s[(int)SkillId.AlarmBark] = 4.6f - t.Size * 0.9f + (Is(BreedGroup.Terrier) ? 0.8f : 0f) + (t.UprightEars ? 0.3f : 0f);
            s[(int)SkillId.PestPatrol] = Is(BreedGroup.Terrier) ? 4.6f : 1f + t.Energy * 0.2f + (Is(BreedGroup.Spitz) ? 1f : 0f);
            s[(int)SkillId.PuzzleSolving] = t.Smarts * 1.1f - 0.4f;
            s[(int)SkillId.TrickMaster] = t.Smarts * 0.75f + t.Energy * 0.15f - 0.3f + (Has(Talent.Performer) ? 1.6f : 0f);
            s[(int)SkillId.SearchRescue] = (Has(Talent.Rescue) ? 2.2f : 0f) + t.Nose * 0.35f + t.Smarts * 0.3f + t.Strength * 0.2f;
            s[(int)SkillId.SnowTrekking] = t.Coat * 0.55f + (Is(BreedGroup.Spitz) ? 2f : 0f) + (Has(Talent.Sled) ? 1f : 0f) + t.Size * 0.2f
                                           - (t.FlatFace ? 1f : 0f) + 0.3f;
            s[(int)SkillId.Comforting] = (Has(Talent.Lap) ? 3.9f : 1f) + (Is(BreedGroup.Companion) ? 1.6f : 0f)
                                         + (Is(BreedGroup.Sporting) && b.Tier >= SizeTier.Large ? 1.6f : 0f);
            s[(int)SkillId.Agility] = t.Speed * 0.35f + t.Energy * 0.35f + t.Smarts * 0.35f + (b.Tier <= SizeTier.Medium ? 0f : -0.6f)
                                      - (t.ShortLegs ? 0.8f : 0f);
            s[(int)SkillId.Patience] = 5.4f - t.Energy * 0.8f + (b.Tier >= SizeTier.Large ? 0.5f : 0f) + (Has(Talent.Lap) ? 0.6f : 0f);
            s[(int)SkillId.Pointing] = Is(BreedGroup.Sporting) ? 3f + t.Nose * 0.45f : t.Nose * 0.35f;
            s[(int)SkillId.GentleMouth] = (Is(BreedGroup.Sporting) ? 4.7f : Is(BreedGroup.Herding) ? 2.6f : 1.4f) + (Has(Talent.Water) ? 0.5f : 0f);
            s[(int)SkillId.KeenHearing] = 1.2f + (t.UprightEars ? 2.3f : 0f) + t.Smarts * 0.25f + (Is(BreedGroup.Herding) || Is(BreedGroup.Spitz) ? 0.6f : 0f);
            s[(int)SkillId.Charm] = (Is(BreedGroup.Companion) ? 4.2f : 1.6f) + (Has(Talent.Lap) ? 0.8f : 0f) + (Has(Talent.Performer) ? 0.6f : 0f)
                                    + (b.Tier == SizeTier.Toy ? 0.4f : 0f);

            var stars = new int[Skills.Count];
            // The half-star offset keeps dogs specialists: a typical breed is really good at a handful of things.
            for (int i = 0; i < stars.Length; i++) stars[i] = Mathf.Clamp(Mathf.RoundToInt(s[i] - Specialise), 1, Skills.MaxStars);
            return stars;
        }
    }
}
