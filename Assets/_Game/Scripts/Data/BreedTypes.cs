using System;
using UnityEngine;

namespace PawfectPark.Data
{
    public enum SizeTier { Toy, Small, Medium, Large, Giant }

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
        public long Threshold;
        public BreedVisual Visual;

        public override string ToString() => $"#{Index + 1} {Name} ({Tier})";
    }
}
