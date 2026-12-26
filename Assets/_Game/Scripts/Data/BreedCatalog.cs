using System.Collections.Generic;
using UnityEngine;
using static PawfectPark.Data.CoatPattern;
using static PawfectPark.Data.EarType;
using static PawfectPark.Data.SizeTier;
using static PawfectPark.Data.TailType;

namespace PawfectPark.Data
{
    /// <summary>
    /// The 100 breeds. The first 50 are grouped by size, the next 50 too (added later, appended to keep save ids). <see cref="BreedDefinition.Index"/> is a breed's id (saves store it),
    /// so new breeds go at the end of their group only with a save migration.
    /// Visuals are stylised, not anatomically exact: each breed is a handful of proportions, colours and features.
    /// </summary>
    public static class BreedCatalog
    {
        static List<BreedDefinition> all;
        static List<BreedDefinition> unlockOrder;

        public static IReadOnlyList<BreedDefinition> All => all ??= Build();

        /// <summary>
        /// Breeds in the order they unlock: level by level (see <see cref="GameBalance.LevelTiers"/>),
        /// taking the next breed of each size from <see cref="All"/>.
        /// </summary>
        public static IReadOnlyList<BreedDefinition> UnlockOrder
        {
            get
            {
                if (all == null) all = Build(); // Build also fills the unlock order and thresholds
                return unlockOrder;
            }
        }

        /// <summary>Breeds that unlock in <paramref name="level"/> (1-based), in unlock order.</summary>
        public static IEnumerable<BreedDefinition> InLevel(int level)
        {
            foreach (var b in UnlockOrder)
                if (b.Level == level) yield return b;
        }
        public static int Count => All.Count;
        public static BreedDefinition Get(int index) => All[index];

        static Color C(string hex) => Util.ColorUtil.Hex(hex);

        static List<BreedDefinition> Build()
        {
            var list = new List<BreedDefinition>(100);

            void B(string name, SizeTier tier, BreedGroup group, int smarts, Talent talents, BreedVisual v) =>
                list.Add(new BreedDefinition
                {
                    Index = list.Count,
                    Name = name,
                    Tier = tier,
                    Group = group,
                    Smarts = smarts,
                    Talents = talents,
                    Visual = v,
                });

            Color black = C("#262323"), white = C("#FBF8F3"), tan = C("#B5733A");

            // ---------------- Toy (10) ----------------
            B("Chihuahua", Toy, BreedGroup.Companion, 3, Talent.None, new BreedVisual { Scale = .46f, BodyLength = 1.15f, BodyHeight = .6f, LegLength = .42f, LegThickness = .85f, HeadSize = .95f, SnoutLength = .16f, Ear = Bat, EarSize = .8f, Tail = Whip, TailLength = .5f, Primary = C("#E3B98A"), Secondary = C("#F6E3C8"), Pattern = Chest });
            B("Pomeranian", Toy, BreedGroup.Spitz, 3, Talent.Performer, new BreedVisual { Scale = .5f, BodyLength = 1.1f, BodyHeight = .72f, LegLength = .3f, HeadSize = .85f, SnoutLength = .14f, Ear = Pointy, EarSize = .42f, Tail = Fluffy, TailLength = .5f, Primary = C("#F0A04B"), Secondary = C("#F9CF95"), Fluff = .95f, Pattern = Chest });
            B("Yorkshire Terrier", Toy, BreedGroup.Terrier, 3, Talent.None, new BreedVisual { Scale = .48f, BodyLength = 1.2f, BodyHeight = .6f, LegLength = .36f, HeadSize = .8f, SnoutLength = .2f, Ear = Pointy, EarSize = .45f, Tail = Short, Primary = C("#C08A4E"), PatternColor = C("#5F6B7C"), Pattern = Saddle, Beard = true, Fluff = .35f });
            B("Maltese", Toy, BreedGroup.Companion, 3, Talent.Lap, new BreedVisual { Scale = .5f, BodyLength = 1.2f, BodyHeight = .66f, LegLength = .3f, HeadSize = .85f, SnoutLength = .16f, Ear = Floppy, EarSize = .72f, EarColor = C("#F1ECE4"), Tail = Fluffy, Primary = white, Secondary = C("#FFFFFF"), Fluff = .8f });
            B("Toy Poodle", Toy, BreedGroup.Companion, 5, Talent.Performer | Talent.Water, new BreedVisual { Scale = .52f, BodyLength = 1.15f, BodyHeight = .66f, LegLength = .55f, LegThickness = .9f, HeadSize = .75f, SnoutLength = .3f, SnoutHeight = .26f, Ear = Floppy, EarSize = .6f, Tail = Curly, TailLength = .4f, Primary = C("#D19564"), Fluff = .7f, MuzzleLight = false });
            B("Papillon", Toy, BreedGroup.Companion, 5, Talent.Performer, new BreedVisual { Scale = .5f, BodyLength = 1.2f, BodyHeight = .62f, LegLength = .42f, HeadSize = .8f, SnoutLength = .2f, Ear = Bat, EarSize = .9f, EarColor = C("#8B4A2B"), Tail = Fluffy, Primary = white, PatternColor = C("#8B4A2B"), Pattern = Mask | Patches, Fluff = .35f });
            B("Shih Tzu", Toy, BreedGroup.Companion, 2, Talent.Lap, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .66f, LegLength = .28f, HeadSize = .85f, SnoutLength = .1f, Ear = Floppy, EarSize = .72f, EarColor = C("#B8834A"), Tail = Fluffy, Primary = C("#D9AE72"), Secondary = white, Pattern = Chest, Fluff = .7f, Beard = true });
            B("Pug", Toy, BreedGroup.Companion, 2, Talent.Lap, new BreedVisual { Scale = .55f, BodyLength = 1.25f, BodyHeight = .74f, LegLength = .4f, HeadSize = .86f, SnoutLength = .08f, SnoutHeight = .3f, Ear = Folded, EarSize = .42f, EarColor = C("#3A3030"), Tail = Curly, TailLength = .4f, Primary = C("#E7CFA0"), PatternColor = C("#3A3030"), Pattern = Mask, MuzzleLight = false, Wrinkles = true });
            B("Pekingese", Toy, BreedGroup.Companion, 2, Talent.Lap, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .68f, LegLength = .25f, HeadSize = .82f, SnoutLength = .07f, Ear = Floppy, EarSize = .7f, EarColor = C("#8C5A2E"), Tail = Fluffy, Primary = C("#D9A35E"), PatternColor = C("#4A3324"), Pattern = Mask, MuzzleLight = false, Fluff = 1f });
            B("Italian Greyhound", Toy, BreedGroup.Sighthound, 3, Talent.Lap, new BreedVisual { Scale = .55f, BodyLength = 1.45f, BodyHeight = .55f, LegLength = .8f, LegThickness = .7f, HeadSize = .64f, SnoutLength = .45f, SnoutHeight = .22f, Ear = Folded, EarSize = .45f, Tail = Whip, TailLength = .7f, Primary = C("#9AA3AD"), Secondary = C("#EDEDED"), Pattern = Chest });

            // ---------------- Small (12) ----------------
            B("Dachshund", Small, BreedGroup.ScentHound, 3, Talent.Digger, new BreedVisual { Scale = .62f, BodyLength = 2.0f, BodyHeight = .62f, LegLength = .28f, HeadSize = .72f, SnoutLength = .5f, SnoutHeight = .28f, Ear = Floppy, EarSize = .72f, EarColor = C("#6B3519"), Tail = Straight, TailLength = .5f, Primary = C("#A0532A"), Secondary = C("#C98352") });
            B("French Bulldog", Small, BreedGroup.Companion, 2, Talent.Lap, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .82f, LegLength = .45f, LegThickness = 1.2f, HeadSize = .92f, SnoutLength = .1f, SnoutHeight = .34f, Ear = Bat, EarSize = .7f, Tail = Short, Primary = C("#E8D3B0"), PatternColor = C("#3B302A"), Pattern = Mask, MuzzleLight = false, Wrinkles = true });
            B("Beagle", Small, BreedGroup.ScentHound, 3, Talent.None, new BreedVisual { Scale = .62f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .5f, HeadSize = .78f, SnoutLength = .36f, Ear = Floppy, EarSize = .72f, EarColor = C("#8B5A2B"), Tail = Straight, Primary = C("#D08B4B"), Secondary = white, PatternColor = C("#2E2622"), Pattern = Saddle | Tuxedo });
            B("Jack Russell Terrier", Small, BreedGroup.Terrier, 4, Talent.Digger | Talent.Performer, new BreedVisual { Scale = .6f, BodyLength = 1.35f, BodyHeight = .66f, LegLength = .5f, HeadSize = .76f, SnoutLength = .32f, Ear = Folded, EarSize = .45f, EarColor = tan, Tail = Straight, TailLength = .45f, Primary = white, PatternColor = tan, Pattern = Patches | Mask });
            B("Cavalier King Charles Spaniel", Small, BreedGroup.Companion, 3, Talent.Lap, new BreedVisual { Scale = .62f, BodyLength = 1.35f, BodyHeight = .7f, LegLength = .45f, HeadSize = .82f, SnoutLength = .22f, Ear = Floppy, EarSize = .92f, EarColor = C("#B5552B"), Tail = Fluffy, Primary = white, PatternColor = C("#B5552B"), Pattern = Patches | Mask, Fluff = .35f });
            B("Boston Terrier", Small, BreedGroup.Companion, 3, Talent.None, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .72f, LegLength = .5f, HeadSize = .86f, SnoutLength = .12f, Ear = Bat, EarSize = .7f, Tail = Short, Primary = black, Secondary = white, Pattern = Tuxedo });
            B("Miniature Schnauzer", Small, BreedGroup.Terrier, 4, Talent.None, new BreedVisual { Scale = .62f, BodyLength = 1.35f, BodyHeight = .7f, LegLength = .52f, HeadSize = .78f, SnoutLength = .4f, SnoutHeight = .34f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#8E9196"), Secondary = C("#DADADA"), Beard = true, Brows = true });
            B("West Highland Terrier", Small, BreedGroup.Terrier, 3, Talent.Digger, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .7f, LegLength = .4f, HeadSize = .82f, SnoutLength = .22f, Ear = Pointy, EarSize = .45f, Tail = Straight, TailLength = .42f, Primary = white, Secondary = C("#FFFFFF"), Fluff = .6f, Beard = true });
            B("Pembroke Welsh Corgi", Small, BreedGroup.Herding, 4, Talent.None, new BreedVisual { Scale = .64f, BodyLength = 1.6f, BodyHeight = .72f, LegLength = .28f, LegThickness = 1.1f, HeadSize = .82f, SnoutLength = .34f, Ear = Pointy, EarSize = .68f, Tail = Short, Primary = C("#D8873E"), Secondary = white, Pattern = Tuxedo, Fluff = .2f });
            B("Shiba Inu", Small, BreedGroup.Spitz, 3, Talent.None, new BreedVisual { Scale = .66f, BodyLength = 1.4f, BodyHeight = .72f, LegLength = .5f, HeadSize = .82f, SnoutLength = .3f, Ear = Pointy, EarSize = .5f, Tail = Curly, TailLength = .45f, Primary = C("#D27A3A"), Secondary = C("#F7E2C8"), Pattern = Chest, Fluff = .2f });
            B("Bichon Frise", Small, BreedGroup.Companion, 3, Talent.Lap | Talent.Performer, new BreedVisual { Scale = .58f, BodyLength = 1.25f, BodyHeight = .72f, LegLength = .4f, HeadSize = .86f, SnoutLength = .18f, Ear = Floppy, EarSize = .55f, EarColor = C("#F2EEE6"), Tail = Curly, Primary = white, Secondary = C("#FFFFFF"), Fluff = 1f });
            B("Cocker Spaniel", Small, BreedGroup.Sporting, 3, Talent.Water, new BreedVisual { Scale = .66f, BodyLength = 1.4f, BodyHeight = .74f, LegLength = .46f, HeadSize = .8f, SnoutLength = .3f, Ear = Floppy, EarSize = 1f, EarColor = C("#A86E30"), Tail = Short, Primary = C("#C98A43"), Fluff = .4f });

            // ---------------- Medium (14) ----------------
            B("Border Collie", Medium, BreedGroup.Herding, 5, Talent.Performer, new BreedVisual { Scale = .78f, BodyLength = 1.5f, BodyHeight = .72f, LegLength = .6f, HeadSize = .78f, SnoutLength = .36f, Ear = Folded, EarSize = .5f, Tail = Fluffy, TailLength = .6f, Primary = black, Secondary = white, Pattern = Tuxedo, Fluff = .4f });
            B("Australian Shepherd", Medium, BreedGroup.Herding, 5, Talent.Performer, new BreedVisual { Scale = .8f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .6f, HeadSize = .8f, SnoutLength = .34f, Ear = Folded, EarSize = .5f, Tail = Short, Primary = C("#9AA2AD"), Secondary = white, PatternColor = C("#2E2C2E"), Pattern = Merle | Tuxedo, Fluff = .35f, Eye = C("#3E8FD0") });
            B("Bulldog", Medium, BreedGroup.Companion, 1, Talent.Lap, new BreedVisual { Scale = .72f, BodyLength = 1.45f, BodyHeight = .88f, LegLength = .36f, LegThickness = 1.35f, HeadSize = .96f, SnoutLength = .1f, SnoutHeight = .36f, Ear = Rounded, EarSize = .4f, Tail = Short, Primary = white, PatternColor = C("#C08850"), Pattern = Patches, Wrinkles = true });
            B("Basset Hound", Medium, BreedGroup.ScentHound, 2, Talent.None, new BreedVisual { Scale = .72f, BodyLength = 1.9f, BodyHeight = .76f, LegLength = .28f, LegThickness = 1.2f, HeadSize = .8f, SnoutLength = .45f, SnoutHeight = .34f, Ear = Floppy, EarSize = 1.15f, EarColor = C("#7A4A22"), Tail = Straight, Primary = C("#C98A4E"), Secondary = white, PatternColor = C("#2E2622"), Pattern = Saddle | Tuxedo });
            B("Whippet", Medium, BreedGroup.Sighthound, 3, Talent.None, new BreedVisual { Scale = .78f, BodyLength = 1.5f, BodyHeight = .58f, LegLength = .9f, LegThickness = .7f, HeadSize = .64f, SnoutLength = .48f, SnoutHeight = .22f, Ear = Folded, EarSize = .4f, Tail = Whip, TailLength = .8f, Primary = C("#C9A27C"), Secondary = white, Pattern = Chest });
            B("Siberian Husky", Medium, BreedGroup.Spitz, 3, Talent.Sled, new BreedVisual { Scale = .85f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .62f, HeadSize = .8f, SnoutLength = .34f, Ear = Pointy, EarSize = .55f, Tail = Fluffy, TailLength = .6f, Primary = C("#6E737A"), Secondary = white, Pattern = Tuxedo, Fluff = .3f, Eye = C("#4FB3F0") });
            B("Dalmatian", Medium, BreedGroup.Working, 3, Talent.Performer, new BreedVisual { Scale = .85f, BodyLength = 1.5f, BodyHeight = .72f, LegLength = .72f, HeadSize = .74f, SnoutLength = .4f, Ear = Floppy, EarSize = .55f, EarColor = C("#2A2A2A"), Tail = Whip, TailLength = .65f, Primary = white, Secondary = C("#FFFFFF"), PatternColor = C("#222222"), Pattern = Spots });
            B("Samoyed", Medium, BreedGroup.Spitz, 3, Talent.Sled, new BreedVisual { Scale = .85f, BodyLength = 1.45f, BodyHeight = .8f, LegLength = .56f, HeadSize = .84f, SnoutLength = .3f, Ear = Pointy, EarSize = .45f, Tail = Fluffy, TailLength = .6f, Primary = C("#FCFBF7"), Secondary = C("#FFFFFF"), Fluff = 1f });
            B("Shar Pei", Medium, BreedGroup.Working, 3, Talent.Guard | Talent.Lap, new BreedVisual { Scale = .8f, BodyLength = 1.45f, BodyHeight = .8f, LegLength = .5f, HeadSize = .88f, SnoutLength = .34f, SnoutHeight = .44f, Ear = Rounded, EarSize = .32f, Tail = Curly, Primary = C("#C99560"), MuzzleLight = false, Wrinkles = true, Tongue = C("#5A4A8C") });
            B("Chow Chow", Medium, BreedGroup.Spitz, 2, Talent.Guard, new BreedVisual { Scale = .82f, BodyLength = 1.4f, BodyHeight = .82f, LegLength = .48f, HeadSize = .88f, SnoutLength = .22f, Ear = Rounded, EarSize = .32f, Tail = Curly, Primary = C("#C0682F"), MuzzleLight = false, Fluff = 1f, Tongue = C("#3B3A6E") });
            B("Brittany", Medium, BreedGroup.Sporting, 4, Talent.None, new BreedVisual { Scale = .82f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .62f, HeadSize = .76f, SnoutLength = .36f, Ear = Floppy, EarSize = .58f, EarColor = C("#C2602E"), Tail = Short, Primary = white, PatternColor = C("#C2602E"), Pattern = Patches | Mask });
            B("Staffordshire Bull Terrier", Medium, BreedGroup.Terrier, 3, Talent.Lap, new BreedVisual { Scale = .78f, BodyLength = 1.4f, BodyHeight = .8f, LegLength = .5f, LegThickness = 1.25f, HeadSize = .92f, SnoutLength = .26f, SnoutHeight = .36f, Ear = Rounded, EarSize = .36f, Tail = Whip, TailLength = .45f, Primary = C("#7A5238"), Secondary = white, PatternColor = C("#3A271C"), Pattern = Brindle | Chest });
            B("Vizsla", Medium, BreedGroup.Sporting, 4, Talent.None, new BreedVisual { Scale = .86f, BodyLength = 1.5f, BodyHeight = .7f, LegLength = .78f, HeadSize = .74f, SnoutLength = .44f, Ear = Floppy, EarSize = .62f, Tail = Whip, TailLength = .7f, Primary = C("#C0703A"), MuzzleLight = false, Eye = C("#9A6A2E") });
            B("Keeshond", Medium, BreedGroup.Spitz, 4, Talent.None, new BreedVisual { Scale = .82f, BodyLength = 1.4f, BodyHeight = .8f, LegLength = .5f, HeadSize = .84f, SnoutLength = .26f, Ear = Pointy, EarSize = .4f, Tail = Curly, Primary = C("#9A9A92"), Secondary = C("#DADAD2"), PatternColor = C("#3A3A38"), Pattern = Mask | Chest, Fluff = .9f });

            // ---------------- Large (10) ----------------
            B("Labrador Retriever", Large, BreedGroup.Sporting, 5, Talent.Water | Talent.Rescue, new BreedVisual { Scale = 1f, BodyLength = 1.55f, BodyHeight = .8f, LegLength = .66f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .4f, SnoutHeight = .36f, Ear = Floppy, EarSize = .52f, Tail = Straight, TailLength = .6f, Primary = C("#EAC77E"), MuzzleLight = false });
            B("Golden Retriever", Large, BreedGroup.Sporting, 5, Talent.Water | Talent.Lap, new BreedVisual { Scale = 1.02f, BodyLength = 1.55f, BodyHeight = .8f, LegLength = .66f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .4f, Ear = Floppy, EarSize = .6f, EarColor = C("#C47F2C"), Tail = Fluffy, TailLength = .65f, Primary = C("#DC9C45"), Secondary = C("#F2C98A"), Pattern = Chest, Fluff = .45f });
            B("German Shepherd", Large, BreedGroup.Herding, 5, Talent.Guard | Talent.Rescue, new BreedVisual { Scale = 1.05f, BodyLength = 1.6f, BodyHeight = .8f, LegLength = .7f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .48f, Ear = Pointy, EarSize = .7f, EarColor = C("#2A2420"), Tail = Fluffy, TailLength = .7f, Primary = C("#BF7F40"), PatternColor = C("#2A2420"), Pattern = Saddle | Mask, MuzzleLight = false, Fluff = .2f });
            B("Boxer", Large, BreedGroup.Working, 3, Talent.Performer, new BreedVisual { Scale = 1f, BodyLength = 1.5f, BodyHeight = .8f, LegLength = .74f, LegThickness = 1.1f, HeadSize = .84f, SnoutLength = .18f, SnoutHeight = .4f, Ear = Folded, EarSize = .42f, Tail = Short, Primary = C("#C97C3C"), Secondary = white, PatternColor = C("#2B2421"), Pattern = Mask | Chest, MuzzleLight = false });
            B("Dobermann", Large, BreedGroup.Working, 5, Talent.Guard, new BreedVisual { Scale = 1.05f, BodyLength = 1.5f, BodyHeight = .74f, LegLength = .84f, HeadSize = .74f, SnoutLength = .5f, SnoutHeight = .28f, Ear = Pointy, EarSize = .75f, Tail = Short, Primary = C("#232025"), Secondary = C("#B8642A") });
            B("Rottweiler", Large, BreedGroup.Working, 4, Talent.Guard, new BreedVisual { Scale = 1.08f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .66f, LegThickness = 1.25f, HeadSize = .96f, SnoutLength = .3f, SnoutHeight = .38f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#1F1C1C"), Secondary = C("#A85A26"), Pattern = Chest });
            B("Weimaraner", Large, BreedGroup.Sporting, 4, Talent.None, new BreedVisual { Scale = 1.04f, BodyLength = 1.55f, BodyHeight = .74f, LegLength = .8f, HeadSize = .76f, SnoutLength = .48f, Ear = Floppy, EarSize = .66f, Tail = Whip, TailLength = .6f, Primary = C("#A7A49C"), MuzzleLight = false, Eye = C("#D9A441") });
            B("Bernese Mountain Dog", Large, BreedGroup.Working, 3, Talent.Lap, new BreedVisual { Scale = 1.1f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .64f, LegThickness = 1.2f, HeadSize = .88f, SnoutLength = .34f, Ear = Floppy, EarSize = .55f, Tail = Fluffy, TailLength = .65f, Primary = C("#1E1C1C"), Secondary = white, Pattern = Tuxedo, Fluff = .5f });
            B("Rhodesian Ridgeback", Large, BreedGroup.ScentHound, 3, Talent.Guard, new BreedVisual { Scale = 1.05f, BodyLength = 1.6f, BodyHeight = .76f, LegLength = .8f, HeadSize = .78f, SnoutLength = .46f, Ear = Floppy, EarSize = .55f, Tail = Whip, TailLength = .7f, Primary = C("#C8843F"), PatternColor = C("#5A3418"), MuzzleLight = false, Pattern = Mask });
            B("Alaskan Malamute", Large, BreedGroup.Spitz, 3, Talent.Sled, new BreedVisual { Scale = 1.12f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .68f, LegThickness = 1.2f, HeadSize = .88f, SnoutLength = .36f, Ear = Pointy, EarSize = .48f, Tail = Fluffy, TailLength = .6f, Primary = C("#5E6066"), Secondary = white, Pattern = Tuxedo, Fluff = .55f });

            // ---------------- Giant (4) ----------------
            B("Great Dane", Giant, BreedGroup.Working, 3, Talent.Guard, new BreedVisual { Scale = 1.38f, BodyLength = 1.7f, BodyHeight = .8f, LegLength = 1f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .46f, SnoutHeight = .4f, Ear = Floppy, EarSize = .5f, Tail = Whip, TailLength = .8f, Primary = C("#D6A764"), PatternColor = C("#2B2421"), Pattern = Mask, MuzzleLight = false });
            B("Saint Bernard", Giant, BreedGroup.Working, 3, Talent.Rescue, new BreedVisual { Scale = 1.32f, BodyLength = 1.7f, BodyHeight = .92f, LegLength = .72f, LegThickness = 1.35f, HeadSize = 1f, SnoutLength = .3f, SnoutHeight = .44f, Ear = Floppy, EarSize = .6f, EarColor = C("#A2532A"), Tail = Fluffy, TailLength = .7f, Primary = white, PatternColor = C("#A2532A"), Pattern = Saddle | Patches | Mask, Fluff = .4f });
            B("Newfoundland", Giant, BreedGroup.Working, 3, Talent.Water | Talent.Rescue, new BreedVisual { Scale = 1.35f, BodyLength = 1.7f, BodyHeight = .92f, LegLength = .7f, LegThickness = 1.35f, HeadSize = .96f, SnoutLength = .3f, SnoutHeight = .42f, Ear = Floppy, EarSize = .52f, Tail = Fluffy, TailLength = .7f, Primary = C("#1C1A1A"), MuzzleLight = false, Fluff = .8f });
            B("Irish Wolfhound", Giant, BreedGroup.Sighthound, 3, Talent.None, new BreedVisual { Scale = 1.42f, BodyLength = 1.7f, BodyHeight = .78f, LegLength = .98f, HeadSize = .76f, SnoutLength = .48f, SnoutHeight = .32f, Ear = Folded, EarSize = .42f, Tail = Straight, TailLength = .8f, Primary = C("#9C9488"), Secondary = C("#B9B2A6"), Fluff = .3f, Beard = true, Brows = true });

            // ================= Added later =================
            // New breeds go after the first 50 so saved breed ids (list positions) keep pointing at the same dogs.
            // The unlock order and the collection still sort them into their size groups.

            // ---------------- Toy (+10) ----------------
            B("Miniature Pinscher", Toy, BreedGroup.Terrier, 3, Talent.None, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .58f, LegLength = .6f, LegThickness = .75f, HeadSize = .7f, SnoutLength = .3f, Ear = Pointy, EarSize = .62f, Tail = Short, Primary = C("#2A2224"), Secondary = C("#B8642A") });
            B("Japanese Chin", Toy, BreedGroup.Companion, 3, Talent.Lap, new BreedVisual { Scale = .48f, BodyLength = 1.15f, BodyHeight = .64f, LegLength = .32f, HeadSize = .86f, SnoutLength = .08f, Ear = Floppy, EarSize = .6f, EarColor = C("#2A2626"), Tail = Fluffy, Primary = white, PatternColor = C("#2A2626"), Pattern = Patches | Mask, Fluff = .6f });
            B("Havanese", Toy, BreedGroup.Companion, 4, Talent.Lap | Talent.Performer, new BreedVisual { Scale = .52f, BodyLength = 1.2f, BodyHeight = .66f, LegLength = .36f, HeadSize = .82f, SnoutLength = .18f, Ear = Floppy, EarSize = .7f, EarColor = C("#C9A87C"), Tail = Fluffy, Primary = C("#E8D2B0"), Fluff = .85f, Beard = true });
            B("Affenpinscher", Toy, BreedGroup.Terrier, 3, Talent.None, new BreedVisual { Scale = .48f, BodyLength = 1.1f, BodyHeight = .66f, LegLength = .4f, HeadSize = .88f, SnoutLength = .1f, Ear = Pointy, EarSize = .4f, Tail = Short, Primary = C("#2E2A2A"), Fluff = .6f, Beard = true, Brows = true, MuzzleLight = false });
            B("Brussels Griffon", Toy, BreedGroup.Companion, 3, Talent.None, new BreedVisual { Scale = .48f, BodyLength = 1.1f, BodyHeight = .64f, LegLength = .4f, HeadSize = .9f, SnoutLength = .08f, Ear = Folded, EarSize = .42f, Tail = Short, Primary = C("#A0522D"), PatternColor = C("#3A2618"), Pattern = Mask, Beard = true, MuzzleLight = false });
            B("Chinese Crested", Toy, BreedGroup.Companion, 3, Talent.Lap, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .55f, LegLength = .62f, LegThickness = .72f, HeadSize = .72f, SnoutLength = .32f, Ear = Bat, EarSize = .8f, Tail = Whip, TailLength = .6f, Primary = C("#E8C6B4"), PatternColor = C("#8A6E62"), Pattern = Spots });
            B("Toy Fox Terrier", Toy, BreedGroup.Terrier, 4, Talent.Performer, new BreedVisual { Scale = .48f, BodyLength = 1.2f, BodyHeight = .6f, LegLength = .52f, HeadSize = .74f, SnoutLength = .26f, Ear = Pointy, EarSize = .58f, Tail = Short, Primary = white, PatternColor = C("#2A2424"), Pattern = Patches | Mask });
            B("Bolognese", Toy, BreedGroup.Companion, 3, Talent.Lap, new BreedVisual { Scale = .5f, BodyLength = 1.15f, BodyHeight = .66f, LegLength = .36f, HeadSize = .84f, SnoutLength = .16f, Ear = Floppy, EarSize = .55f, EarColor = C("#F4F0E8"), Tail = Fluffy, Primary = C("#FBF8F3"), Secondary = C("#FFFFFF"), Fluff = .95f });
            B("Coton de Tulear", Toy, BreedGroup.Companion, 4, Talent.Lap | Talent.Performer, new BreedVisual { Scale = .52f, BodyLength = 1.2f, BodyHeight = .68f, LegLength = .38f, HeadSize = .84f, SnoutLength = .18f, Ear = Floppy, EarSize = .62f, EarColor = C("#EFE6DA"), Tail = Fluffy, Primary = C("#FFFDF8"), Secondary = C("#FFFFFF"), Fluff = .9f });
            B("Russian Toy", Toy, BreedGroup.Companion, 3, Talent.None, new BreedVisual { Scale = .46f, BodyLength = 1.15f, BodyHeight = .56f, LegLength = .6f, LegThickness = .72f, HeadSize = .72f, SnoutLength = .24f, Ear = Bat, EarSize = .85f, Tail = Whip, Primary = C("#8B4A2B"), Secondary = C("#D9A170"), Pattern = Chest });

            // ---------------- Small (+12) ----------------
            B("Scottish Terrier", Small, BreedGroup.Terrier, 3, Talent.Digger, new BreedVisual { Scale = .6f, BodyLength = 1.45f, BodyHeight = .7f, LegLength = .3f, LegThickness = 1.1f, HeadSize = .82f, SnoutLength = .42f, SnoutHeight = .34f, Ear = Pointy, EarSize = .5f, Tail = Straight, TailLength = .4f, Primary = C("#262323"), Fluff = .3f, Beard = true, Brows = true, MuzzleLight = false });
            B("Cairn Terrier", Small, BreedGroup.Terrier, 4, Talent.Digger, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .68f, LegLength = .38f, HeadSize = .8f, SnoutLength = .26f, Ear = Pointy, EarSize = .45f, Tail = Straight, TailLength = .42f, Primary = C("#C9A273"), PatternColor = C("#6B5A48"), Pattern = Mask, Fluff = .5f, Beard = true });
            B("Lhasa Apso", Small, BreedGroup.Companion, 3, Talent.Guard, new BreedVisual { Scale = .6f, BodyLength = 1.35f, BodyHeight = .66f, LegLength = .28f, HeadSize = .84f, SnoutLength = .14f, Ear = Floppy, EarSize = .75f, EarColor = C("#B08A5A"), Tail = Fluffy, Primary = C("#D8BC8C"), Fluff = 1f, Beard = true });
            B("Border Terrier", Small, BreedGroup.Terrier, 4, Talent.Digger, new BreedVisual { Scale = .62f, BodyLength = 1.35f, BodyHeight = .66f, LegLength = .48f, HeadSize = .78f, SnoutLength = .24f, Ear = Folded, EarSize = .45f, Tail = Straight, TailLength = .45f, Primary = C("#B88A5A"), PatternColor = C("#4A3A2E"), Pattern = Saddle, Fluff = .25f, Beard = true });
            B("Shetland Sheepdog", Small, BreedGroup.Herding, 5, Talent.Performer, new BreedVisual { Scale = .66f, BodyLength = 1.35f, BodyHeight = .7f, LegLength = .5f, HeadSize = .78f, SnoutLength = .4f, Ear = Folded, EarSize = .45f, Tail = Fluffy, TailLength = .55f, Primary = C("#C8782E"), Secondary = white, Pattern = Tuxedo, Fluff = .75f });
            B("Miniature Poodle", Small, BreedGroup.Companion, 5, Talent.Water | Talent.Performer, new BreedVisual { Scale = .62f, BodyLength = 1.2f, BodyHeight = .68f, LegLength = .56f, LegThickness = .9f, HeadSize = .76f, SnoutLength = .32f, SnoutHeight = .26f, Ear = Floppy, EarSize = .6f, Tail = Curly, TailLength = .4f, Primary = C("#2B2829"), Fluff = .7f, MuzzleLight = false });
            B("Basenji", Small, BreedGroup.Sighthound, 3, Talent.None, new BreedVisual { Scale = .64f, BodyLength = 1.35f, BodyHeight = .64f, LegLength = .6f, HeadSize = .74f, SnoutLength = .3f, Ear = Pointy, EarSize = .6f, Tail = Curly, TailLength = .45f, Primary = C("#C0703A"), Secondary = white, Pattern = Tuxedo });
            B("Schipperke", Small, BreedGroup.Spitz, 4, Talent.Guard, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .68f, LegLength = .42f, HeadSize = .8f, SnoutLength = .26f, Ear = Pointy, EarSize = .5f, Tail = Short, Primary = C("#1E1C1C"), Fluff = .45f, MuzzleLight = false });
            B("Cardigan Welsh Corgi", Small, BreedGroup.Herding, 4, Talent.None, new BreedVisual { Scale = .66f, BodyLength = 1.65f, BodyHeight = .72f, LegLength = .28f, LegThickness = 1.1f, HeadSize = .82f, SnoutLength = .34f, Ear = Pointy, EarSize = .72f, Tail = Fluffy, TailLength = .55f, Primary = C("#5E6066"), Secondary = white, PatternColor = C("#2A2626"), Pattern = Merle | Tuxedo, Fluff = .2f });
            B("Skye Terrier", Small, BreedGroup.Terrier, 3, Talent.Digger, new BreedVisual { Scale = .62f, BodyLength = 1.7f, BodyHeight = .62f, LegLength = .26f, HeadSize = .8f, SnoutLength = .3f, Ear = Pointy, EarSize = .55f, Tail = Fluffy, TailLength = .5f, Primary = C("#8A8C90"), Fluff = .9f, Beard = true });
            B("Norfolk Terrier", Small, BreedGroup.Terrier, 3, Talent.Digger, new BreedVisual { Scale = .58f, BodyLength = 1.25f, BodyHeight = .66f, LegLength = .36f, HeadSize = .8f, SnoutLength = .24f, Ear = Folded, EarSize = .4f, Tail = Short, Primary = C("#C2803E"), Fluff = .4f, Beard = true, Brows = true });
            B("Japanese Spitz", Small, BreedGroup.Spitz, 4, Talent.Performer, new BreedVisual { Scale = .64f, BodyLength = 1.3f, BodyHeight = .72f, LegLength = .46f, HeadSize = .8f, SnoutLength = .26f, Ear = Pointy, EarSize = .42f, Tail = Curly, Primary = C("#FCFBF7"), Secondary = C("#FFFFFF"), Fluff = 1f });

            // ---------------- Medium (+14) ----------------
            B("English Springer Spaniel", Medium, BreedGroup.Sporting, 4, Talent.Water, new BreedVisual { Scale = .8f, BodyLength = 1.45f, BodyHeight = .74f, LegLength = .56f, HeadSize = .78f, SnoutLength = .36f, Ear = Floppy, EarSize = .9f, EarColor = C("#5A3420"), Tail = Short, Primary = white, PatternColor = C("#5A3420"), Pattern = Patches | Mask, Fluff = .3f });
            B("Bull Terrier", Medium, BreedGroup.Terrier, 2, Talent.None, new BreedVisual { Scale = .78f, BodyLength = 1.4f, BodyHeight = .8f, LegLength = .52f, LegThickness = 1.25f, HeadSize = .9f, SnoutLength = .44f, SnoutHeight = .4f, Ear = Pointy, EarSize = .5f, Tail = Whip, TailLength = .5f, Primary = white, PatternColor = C("#3A2C28"), Pattern = Patches, MuzzleLight = false });
            B("Australian Cattle Dog", Medium, BreedGroup.Herding, 5, Talent.None, new BreedVisual { Scale = .8f, BodyLength = 1.45f, BodyHeight = .74f, LegLength = .6f, HeadSize = .8f, SnoutLength = .36f, Ear = Pointy, EarSize = .6f, Tail = Fluffy, TailLength = .55f, Primary = C("#6E7C92"), Secondary = C("#D9D2C8"), PatternColor = C("#2E3440"), Pattern = Merle | Mask });
            B("Standard Schnauzer", Medium, BreedGroup.Working, 4, Talent.Guard, new BreedVisual { Scale = .8f, BodyLength = 1.4f, BodyHeight = .74f, LegLength = .6f, HeadSize = .8f, SnoutLength = .44f, SnoutHeight = .36f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#3A3A3E"), Secondary = C("#A8A8AA"), Beard = true, Brows = true });
            B("Portuguese Water Dog", Medium, BreedGroup.Sporting, 4, Talent.Water, new BreedVisual { Scale = .82f, BodyLength = 1.45f, BodyHeight = .76f, LegLength = .58f, HeadSize = .82f, SnoutLength = .34f, Ear = Floppy, EarSize = .6f, Tail = Fluffy, Primary = C("#262323"), Secondary = white, Pattern = Chest, Fluff = .8f });
            B("Finnish Spitz", Medium, BreedGroup.Spitz, 3, Talent.None, new BreedVisual { Scale = .76f, BodyLength = 1.4f, BodyHeight = .72f, LegLength = .52f, HeadSize = .78f, SnoutLength = .3f, Ear = Pointy, EarSize = .5f, Tail = Curly, Primary = C("#D36A2E"), Secondary = C("#F2C18A"), Pattern = Chest, Fluff = .45f });
            B("Irish Terrier", Medium, BreedGroup.Terrier, 3, Talent.None, new BreedVisual { Scale = .78f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .6f, HeadSize = .78f, SnoutLength = .42f, Ear = Folded, EarSize = .42f, Tail = Straight, TailLength = .45f, Primary = C("#B5552B"), Fluff = .2f, Beard = true, Brows = true, MuzzleLight = false });
            B("Airedale Terrier", Medium, BreedGroup.Terrier, 4, Talent.Guard, new BreedVisual { Scale = .86f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .64f, HeadSize = .8f, SnoutLength = .48f, SnoutHeight = .34f, Ear = Folded, EarSize = .45f, Tail = Straight, TailLength = .45f, Primary = C("#B8783E"), PatternColor = C("#262222"), Pattern = Saddle, Fluff = .25f, Beard = true, Brows = true });
            B("Soft Coated Wheaten Terrier", Medium, BreedGroup.Terrier, 3, Talent.Lap, new BreedVisual { Scale = .8f, BodyLength = 1.4f, BodyHeight = .74f, LegLength = .54f, HeadSize = .82f, SnoutLength = .34f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#E8C98E"), Fluff = .8f, Beard = true });
            B("American Eskimo Dog", Medium, BreedGroup.Spitz, 4, Talent.Performer, new BreedVisual { Scale = .76f, BodyLength = 1.4f, BodyHeight = .76f, LegLength = .5f, HeadSize = .82f, SnoutLength = .28f, Ear = Pointy, EarSize = .45f, Tail = Fluffy, TailLength = .6f, Primary = C("#FCFBF7"), Secondary = C("#FFFFFF"), Fluff = 1f });
            B("Nova Scotia Duck Tolling Retriever", Medium, BreedGroup.Sporting, 4, Talent.Water, new BreedVisual { Scale = .8f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .58f, HeadSize = .78f, SnoutLength = .36f, Ear = Floppy, EarSize = .55f, Tail = Fluffy, TailLength = .6f, Primary = C("#D0702F"), Secondary = white, Pattern = Tuxedo, Fluff = .4f });
            B("Pharaoh Hound", Medium, BreedGroup.Sighthound, 3, Talent.None, new BreedVisual { Scale = .86f, BodyLength = 1.5f, BodyHeight = .64f, LegLength = .84f, LegThickness = .75f, HeadSize = .7f, SnoutLength = .48f, SnoutHeight = .24f, Ear = Pointy, EarSize = .8f, Tail = Whip, TailLength = .75f, Primary = C("#C76E3A"), Secondary = C("#F2D0B0"), Pattern = Chest, MuzzleLight = false, Eye = C("#B8892E") });
            B("Kooikerhondje", Medium, BreedGroup.Sporting, 4, Talent.Water, new BreedVisual { Scale = .74f, BodyLength = 1.4f, BodyHeight = .7f, LegLength = .52f, HeadSize = .76f, SnoutLength = .32f, Ear = Floppy, EarSize = .6f, EarColor = C("#262222"), Tail = Fluffy, Primary = white, PatternColor = C("#C0602E"), Pattern = Patches, Fluff = .35f });
            B("Entlebucher Mountain Dog", Medium, BreedGroup.Herding, 4, Talent.None, new BreedVisual { Scale = .8f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .48f, LegThickness = 1.15f, HeadSize = .82f, SnoutLength = .32f, Ear = Folded, EarSize = .5f, Tail = Short, Primary = C("#1E1C1C"), Secondary = white, Pattern = Tuxedo });

            // ---------------- Large (+10) ----------------
            B("Borzoi", Large, BreedGroup.Sighthound, 3, Talent.None, new BreedVisual { Scale = 1.1f, BodyLength = 1.6f, BodyHeight = .66f, LegLength = 1f, LegThickness = .72f, HeadSize = .66f, SnoutLength = .6f, SnoutHeight = .24f, Ear = Folded, EarSize = .4f, Tail = Fluffy, TailLength = .85f, Primary = white, PatternColor = C("#C9A06A"), Pattern = Patches, Fluff = .55f });
            B("Belgian Malinois", Large, BreedGroup.Herding, 5, Talent.Guard | Talent.Rescue, new BreedVisual { Scale = 1.02f, BodyLength = 1.55f, BodyHeight = .76f, LegLength = .74f, HeadSize = .78f, SnoutLength = .46f, Ear = Pointy, EarSize = .7f, EarColor = C("#2A2420"), Tail = Fluffy, TailLength = .6f, Primary = C("#C98A4A"), PatternColor = C("#2A2420"), Pattern = Mask, MuzzleLight = false });
            B("Rough Collie", Large, BreedGroup.Herding, 5, Talent.Rescue, new BreedVisual { Scale = 1.04f, BodyLength = 1.55f, BodyHeight = .78f, LegLength = .66f, HeadSize = .76f, SnoutLength = .5f, SnoutHeight = .28f, Ear = Folded, EarSize = .45f, Tail = Fluffy, TailLength = .7f, Primary = C("#C27A30"), Secondary = white, Pattern = Tuxedo, Fluff = .9f });
            B("Standard Poodle", Large, BreedGroup.Sporting, 5, Talent.Water | Talent.Performer, new BreedVisual { Scale = 1f, BodyLength = 1.4f, BodyHeight = .72f, LegLength = .78f, LegThickness = .9f, HeadSize = .72f, SnoutLength = .4f, SnoutHeight = .26f, Ear = Floppy, EarSize = .66f, Tail = Curly, TailLength = .45f, Primary = C("#E8B98A"), Fluff = .75f, MuzzleLight = false });
            B("Afghan Hound", Large, BreedGroup.Sighthound, 2, Talent.None, new BreedVisual { Scale = 1.08f, BodyLength = 1.55f, BodyHeight = .7f, LegLength = .88f, LegThickness = .8f, HeadSize = .7f, SnoutLength = .52f, SnoutHeight = .24f, Ear = Floppy, EarSize = 1f, EarColor = C("#C9A46E"), Tail = Curly, TailLength = .6f, Primary = C("#E3C189"), PatternColor = C("#3A2C22"), Pattern = Mask, Fluff = 1f, MuzzleLight = false });
            B("German Shorthaired Pointer", Large, BreedGroup.Sporting, 4, Talent.Water, new BreedVisual { Scale = 1.02f, BodyLength = 1.55f, BodyHeight = .74f, LegLength = .74f, HeadSize = .76f, SnoutLength = .48f, Ear = Floppy, EarSize = .62f, EarColor = C("#5A3420"), Tail = Short, Primary = C("#EDE6DE"), PatternColor = C("#5A3420"), Pattern = Patches | Spots | Mask });
            B("Akita", Large, BreedGroup.Working, 3, Talent.Guard, new BreedVisual { Scale = 1.08f, BodyLength = 1.5f, BodyHeight = .84f, LegLength = .62f, LegThickness = 1.2f, HeadSize = .88f, SnoutLength = .3f, Ear = Pointy, EarSize = .45f, Tail = Curly, TailLength = .5f, Primary = C("#C9783A"), Secondary = white, Pattern = Chest, Fluff = .4f });
            B("Old English Sheepdog", Large, BreedGroup.Herding, 3, Talent.Lap, new BreedVisual { Scale = 1.06f, BodyLength = 1.5f, BodyHeight = .86f, LegLength = .56f, LegThickness = 1.2f, HeadSize = .9f, SnoutLength = .26f, Ear = Floppy, EarSize = .5f, Tail = Short, Primary = C("#9AA0A8"), Secondary = white, Pattern = Tuxedo, Fluff = 1f, Beard = true });
            B("Bloodhound", Large, BreedGroup.ScentHound, 3, Talent.Rescue, new BreedVisual { Scale = 1.06f, BodyLength = 1.65f, BodyHeight = .8f, LegLength = .62f, LegThickness = 1.15f, HeadSize = .86f, SnoutLength = .5f, SnoutHeight = .44f, Ear = Floppy, EarSize = 1.2f, EarColor = C("#6A3A1C"), Tail = Whip, TailLength = .6f, Primary = C("#A65A2A"), PatternColor = C("#3A2418"), Pattern = Saddle, Wrinkles = true, MuzzleLight = false });
            B("Greyhound", Large, BreedGroup.Sighthound, 3, Talent.Lap, new BreedVisual { Scale = 1.04f, BodyLength = 1.6f, BodyHeight = .6f, LegLength = 1f, LegThickness = .7f, HeadSize = .64f, SnoutLength = .55f, SnoutHeight = .22f, Ear = Folded, EarSize = .4f, Tail = Whip, TailLength = .85f, Primary = C("#8A8C94"), Secondary = white, Pattern = Chest });

            // ---------------- Giant (+4) ----------------
            B("Leonberger", Giant, BreedGroup.Working, 3, Talent.Water | Talent.Rescue, new BreedVisual { Scale = 1.34f, BodyLength = 1.7f, BodyHeight = .9f, LegLength = .7f, LegThickness = 1.3f, HeadSize = .96f, SnoutLength = .32f, SnoutHeight = .4f, Ear = Floppy, EarSize = .5f, Tail = Fluffy, TailLength = .7f, Primary = C("#C98A3E"), PatternColor = C("#2E2620"), Pattern = Mask, Fluff = .9f, MuzzleLight = false });
            B("Great Pyrenees", Giant, BreedGroup.Working, 3, Talent.Guard, new BreedVisual { Scale = 1.36f, BodyLength = 1.7f, BodyHeight = .9f, LegLength = .7f, LegThickness = 1.3f, HeadSize = .94f, SnoutLength = .32f, Ear = Floppy, EarSize = .5f, Tail = Fluffy, TailLength = .7f, Primary = C("#FCFBF7"), Secondary = C("#FFFFFF"), Fluff = .85f });
            B("English Mastiff", Giant, BreedGroup.Working, 2, Talent.Guard, new BreedVisual { Scale = 1.4f, BodyLength = 1.7f, BodyHeight = .94f, LegLength = .7f, LegThickness = 1.45f, HeadSize = 1.02f, SnoutLength = .2f, SnoutHeight = .46f, Ear = Folded, EarSize = .42f, Tail = Whip, TailLength = .6f, Primary = C("#D8B47A"), PatternColor = C("#2B2421"), Pattern = Mask, Wrinkles = true, MuzzleLight = false });
            B("Tibetan Mastiff", Giant, BreedGroup.Working, 2, Talent.Guard, new BreedVisual { Scale = 1.36f, BodyLength = 1.65f, BodyHeight = .94f, LegLength = .66f, LegThickness = 1.4f, HeadSize = 1f, SnoutLength = .28f, SnoutHeight = .42f, Ear = Folded, EarSize = .45f, Tail = Curly, Primary = C("#3A2A22"), Secondary = C("#B8642A"), Fluff = 1f, MuzzleLight = false });

            foreach (var b in list) b.Skills = SkillRules.Compute(b);
            unlockOrder = BuildUnlockOrder(list);
            return list;
        }

        static List<BreedDefinition> BuildUnlockOrder(IReadOnlyList<BreedDefinition> breeds)
        {
            var queues = new Dictionary<SizeTier, Queue<BreedDefinition>>();
            foreach (var b in breeds)
            {
                if (!queues.TryGetValue(b.Tier, out var q)) queues[b.Tier] = q = new Queue<BreedDefinition>();
                q.Enqueue(b);
            }

            var order = new List<BreedDefinition>(breeds.Count);
            for (int level = 0; level < GameBalance.LevelCount; level++)
                foreach (var tier in GameBalance.LevelTiers(level))
                {
                    var b = queues[tier].Dequeue();
                    b.UnlockOrder = order.Count;
                    b.Level = level + 1;
                    b.Threshold = GameBalance.UnlockThreshold(order.Count);
                    order.Add(b);
                }

            if (order.Count != breeds.Count)
                throw new System.InvalidOperationException($"Levels cover {order.Count} breeds but the catalog has {breeds.Count}");
            return order;
        }
    }
}
