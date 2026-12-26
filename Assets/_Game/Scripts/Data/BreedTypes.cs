using System;
using UnityEngine;

namespace PawfectPark.Data
{
    public enum SizeTier { Toy, Small, Medium, Large, Giant }

    /// <summary>What a breed was originally bred for. Skills are derived from it (see <see cref="SkillRules"/>).</summary>
    public enum BreedGroup
    {
        Companion,   // lap and family dogs
        Terrier,     // diggers and pest hunters
        ScentHound,  // follow a smell anywhere
        Sighthound,  // built for speed
        Herding,     // clever, tireless shepherds
        Sporting,    // retrievers, spaniels and pointers
        Working,     // guards, rescuers and cart dogs
        Spitz,       // northern dogs: thick coats, sleds
    }

    /// <summary>Special talents a breed is famous for, on top of its group.</summary>
    [Flags]
    public enum Talent
    {
        None = 0,
        Water = 1,      // loves swimming
        Digger = 2,     // digs like a terrier
        Rescue = 4,     // search and rescue history
        Guard = 8,      // natural guardian
        Sled = 16,      // pulls sleds
        Lap = 32,       // champion cuddler
        Performer = 64, // circus and show tricks
    }

    public enum EarType { Pointy, Floppy, Rounded, Folded, Bat }

    public enum TailType { Straight, Whip, Fluffy, Curly, Short }

    [Flags]
    public enum CoatPattern
    {
        None = 0,
        Chest = 1,     // light chest patch (secondary color)
        Tuxedo = 2,    // light chest + light paws
        Saddle = 4,    // dark saddle on the back (pattern color)
        Mask = 8,      // dark mask around the eyes (pattern color)
        Spots = 16,    // many small spots (pattern color)
        Patches = 32,  // a few large patches (pattern color)
        Merle = 64,    // irregular marbled patches
        Brindle = 128, // soft vertical stripes
    }

    /// <summary>
    /// Everything the procedural art builder needs to draw one breed.
    /// Units are "canonical dog units": Scale is applied on top of them.
    /// </summary>
    public sealed class BreedVisual
    {
        public float Scale = 1f;
        public float BodyLength = 1.5f;
        public float BodyHeight = 0.75f;
        public float LegLength = 0.55f;
        public float LegThickness = 1f;
        public float HeadSize = 0.85f;
        public float SnoutLength = 0.3f;
        public float SnoutHeight = 0.32f;

        public EarType Ear = EarType.Floppy;
        public float EarSize = 0.6f;
        public TailType Tail = TailType.Straight;
        public float TailLength = 0.55f;

        public Color Primary = Color.white;
        public Color? Secondary;
        public Color? PatternColor;
        public Color? EarColor;
        public Color Eye = new Color(0.13f, 0.1f, 0.09f);
        public Color Nose = new Color(0.17f, 0.14f, 0.13f);
        public Color Tongue = new Color(1f, 0.47f, 0.55f);

        public CoatPattern Pattern = CoatPattern.None;
        public float Fluff;
        public bool Beard;
        public bool Brows;
        public bool Wrinkles;
        public bool MuzzleLight = true;

        public Color SecondaryColor => Secondary ?? Color.Lerp(Primary, Color.white, 0.55f);
        public Color PatternColorOrDefault => PatternColor ?? Color.Lerp(Primary, Color.black, 0.6f);
        public Color EarColorOrDefault => EarColor ?? Color.Lerp(Primary, Color.black, 0.12f);
    }

    public sealed class BreedDefinition
    {
        public int Index;
        public string Name;
        public SizeTier Tier;
        /// <summary>Position in the unlock sequence (0 = starter dog). See <see cref="BreedCatalog.UnlockOrder"/>.</summary>
        public int UnlockOrder;
        /// <summary>Unlock level, starting at 1. A level opens one dog of each size, alternating small and big.</summary>
        public int Level;
        public long Threshold;
        public BreedGroup Group;
        /// <summary>How quickly it learns, 1 to 5.</summary>
        public int Smarts;
        public Talent Talents;
        public BreedVisual Visual;
        /// <summary>Stars (0–5) for every <see cref="SkillId"/>, filled by <see cref="SkillRules.Compute"/>.</summary>
        public int[] Skills;

        public int Stars(SkillId skill) => Skills[(int)skill];

        public override string ToString() => $"#{Index + 1} {Name} ({Tier})";
    }
}
