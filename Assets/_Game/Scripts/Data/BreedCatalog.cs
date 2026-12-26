using System.Collections.Generic;
using UnityEngine;
using static PawfectPark.Data.CoatPattern;
using static PawfectPark.Data.EarType;
using static PawfectPark.Data.SizeTier;
using static PawfectPark.Data.TailType;

namespace PawfectPark.Data
{
    /// <summary>
    /// The 50 breeds, ordered by unlock. Visuals are stylised, not anatomically exact:
    /// each breed is a handful of proportions, colours and features.
    /// </summary>
    public static class BreedCatalog
    {
        static List<BreedDefinition> all;

        public static IReadOnlyList<BreedDefinition> All => all ??= Build();
        public static int Count => All.Count;
        public static BreedDefinition Get(int index) => All[index];

        static Color C(string hex) => Util.ColorUtil.Hex(hex);

        static List<BreedDefinition> Build()
        {
            var list = new List<BreedDefinition>(50);

            void B(string name, SizeTier tier, BreedVisual v) =>
                list.Add(new BreedDefinition
                {
                    Index = list.Count,
                    Name = name,
                    Tier = tier,
                    Threshold = GameBalance.UnlockThreshold(list.Count),
                    Visual = v,
                });

            Color black = C("#262323"), white = C("#FBF8F3"), tan = C("#B5733A");

            // ---------------- Toy (10) ----------------
            B("Chihuahua", Toy, new BreedVisual { Scale = .46f, BodyLength = 1.15f, BodyHeight = .6f, LegLength = .42f, LegThickness = .85f, HeadSize = .95f, SnoutLength = .16f, Ear = Bat, EarSize = .8f, Tail = Whip, TailLength = .5f, Primary = C("#E3B98A"), Secondary = C("#F6E3C8"), Pattern = Chest });
            B("Pomeranian", Toy, new BreedVisual { Scale = .5f, BodyLength = 1.1f, BodyHeight = .72f, LegLength = .3f, HeadSize = .85f, SnoutLength = .14f, Ear = Pointy, EarSize = .42f, Tail = Fluffy, TailLength = .5f, Primary = C("#F0A04B"), Secondary = C("#F9CF95"), Fluff = .95f, Pattern = Chest });
            B("Yorkshire Terrier", Toy, new BreedVisual { Scale = .48f, BodyLength = 1.2f, BodyHeight = .6f, LegLength = .36f, HeadSize = .8f, SnoutLength = .2f, Ear = Pointy, EarSize = .45f, Tail = Short, Primary = C("#C08A4E"), PatternColor = C("#5F6B7C"), Pattern = Saddle, Beard = true, Fluff = .35f });
            B("Maltese", Toy, new BreedVisual { Scale = .5f, BodyLength = 1.2f, BodyHeight = .66f, LegLength = .3f, HeadSize = .85f, SnoutLength = .16f, Ear = Floppy, EarSize = .72f, EarColor = C("#F1ECE4"), Tail = Fluffy, Primary = white, Secondary = C("#FFFFFF"), Fluff = .8f });
            B("Toy Poodle", Toy, new BreedVisual { Scale = .52f, BodyLength = 1.15f, BodyHeight = .66f, LegLength = .55f, LegThickness = .9f, HeadSize = .75f, SnoutLength = .3f, SnoutHeight = .26f, Ear = Floppy, EarSize = .6f, Tail = Curly, TailLength = .4f, Primary = C("#D19564"), Fluff = .7f, MuzzleLight = false });
            B("Papillon", Toy, new BreedVisual { Scale = .5f, BodyLength = 1.2f, BodyHeight = .62f, LegLength = .42f, HeadSize = .8f, SnoutLength = .2f, Ear = Bat, EarSize = .9f, EarColor = C("#8B4A2B"), Tail = Fluffy, Primary = white, PatternColor = C("#8B4A2B"), Pattern = Mask | Patches, Fluff = .35f });
            B("Shih Tzu", Toy, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .66f, LegLength = .28f, HeadSize = .85f, SnoutLength = .1f, Ear = Floppy, EarSize = .72f, EarColor = C("#B8834A"), Tail = Fluffy, Primary = C("#D9AE72"), Secondary = white, Pattern = Chest, Fluff = .7f, Beard = true });
            B("Pug", Toy, new BreedVisual { Scale = .55f, BodyLength = 1.25f, BodyHeight = .74f, LegLength = .4f, HeadSize = .86f, SnoutLength = .08f, SnoutHeight = .3f, Ear = Folded, EarSize = .42f, EarColor = C("#3A3030"), Tail = Curly, TailLength = .4f, Primary = C("#E7CFA0"), PatternColor = C("#3A3030"), Pattern = Mask, MuzzleLight = false, Wrinkles = true });
            B("Pekingese", Toy, new BreedVisual { Scale = .5f, BodyLength = 1.25f, BodyHeight = .68f, LegLength = .25f, HeadSize = .82f, SnoutLength = .07f, Ear = Floppy, EarSize = .7f, EarColor = C("#8C5A2E"), Tail = Fluffy, Primary = C("#D9A35E"), PatternColor = C("#4A3324"), Pattern = Mask, MuzzleLight = false, Fluff = 1f });
            B("Italian Greyhound", Toy, new BreedVisual { Scale = .55f, BodyLength = 1.45f, BodyHeight = .55f, LegLength = .8f, LegThickness = .7f, HeadSize = .64f, SnoutLength = .45f, SnoutHeight = .22f, Ear = Folded, EarSize = .45f, Tail = Whip, TailLength = .7f, Primary = C("#9AA3AD"), Secondary = C("#EDEDED"), Pattern = Chest });

            // ---------------- Small (12) ----------------
            B("Dachshund", Small, new BreedVisual { Scale = .62f, BodyLength = 2.0f, BodyHeight = .62f, LegLength = .28f, HeadSize = .72f, SnoutLength = .5f, SnoutHeight = .28f, Ear = Floppy, EarSize = .72f, EarColor = C("#6B3519"), Tail = Straight, TailLength = .5f, Primary = C("#A0532A"), Secondary = C("#C98352") });
            B("French Bulldog", Small, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .82f, LegLength = .45f, LegThickness = 1.2f, HeadSize = .92f, SnoutLength = .1f, SnoutHeight = .34f, Ear = Bat, EarSize = .7f, Tail = Short, Primary = C("#E8D3B0"), PatternColor = C("#3B302A"), Pattern = Mask, MuzzleLight = false, Wrinkles = true });
            B("Beagle", Small, new BreedVisual { Scale = .62f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .5f, HeadSize = .78f, SnoutLength = .36f, Ear = Floppy, EarSize = .72f, EarColor = C("#8B5A2B"), Tail = Straight, Primary = C("#D08B4B"), Secondary = white, PatternColor = C("#2E2622"), Pattern = Saddle | Tuxedo });
            B("Jack Russell Terrier", Small, new BreedVisual { Scale = .6f, BodyLength = 1.35f, BodyHeight = .66f, LegLength = .5f, HeadSize = .76f, SnoutLength = .32f, Ear = Folded, EarSize = .45f, EarColor = tan, Tail = Straight, TailLength = .45f, Primary = white, PatternColor = tan, Pattern = Patches | Mask });
            B("Cavalier King Charles Spaniel", Small, new BreedVisual { Scale = .62f, BodyLength = 1.35f, BodyHeight = .7f, LegLength = .45f, HeadSize = .82f, SnoutLength = .22f, Ear = Floppy, EarSize = .92f, EarColor = C("#B5552B"), Tail = Fluffy, Primary = white, PatternColor = C("#B5552B"), Pattern = Patches | Mask, Fluff = .35f });
            B("Boston Terrier", Small, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .72f, LegLength = .5f, HeadSize = .86f, SnoutLength = .12f, Ear = Bat, EarSize = .7f, Tail = Short, Primary = black, Secondary = white, Pattern = Tuxedo });
            B("Miniature Schnauzer", Small, new BreedVisual { Scale = .62f, BodyLength = 1.35f, BodyHeight = .7f, LegLength = .52f, HeadSize = .78f, SnoutLength = .4f, SnoutHeight = .34f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#8E9196"), Secondary = C("#DADADA"), Beard = true, Brows = true });
            B("West Highland Terrier", Small, new BreedVisual { Scale = .6f, BodyLength = 1.3f, BodyHeight = .7f, LegLength = .4f, HeadSize = .82f, SnoutLength = .22f, Ear = Pointy, EarSize = .45f, Tail = Straight, TailLength = .42f, Primary = white, Secondary = C("#FFFFFF"), Fluff = .6f, Beard = true });
            B("Pembroke Welsh Corgi", Small, new BreedVisual { Scale = .64f, BodyLength = 1.6f, BodyHeight = .72f, LegLength = .28f, LegThickness = 1.1f, HeadSize = .82f, SnoutLength = .34f, Ear = Pointy, EarSize = .68f, Tail = Short, Primary = C("#D8873E"), Secondary = white, Pattern = Tuxedo, Fluff = .2f });
            B("Shiba Inu", Small, new BreedVisual { Scale = .66f, BodyLength = 1.4f, BodyHeight = .72f, LegLength = .5f, HeadSize = .82f, SnoutLength = .3f, Ear = Pointy, EarSize = .5f, Tail = Curly, TailLength = .45f, Primary = C("#D27A3A"), Secondary = C("#F7E2C8"), Pattern = Chest, Fluff = .2f });
            B("Bichon Frise", Small, new BreedVisual { Scale = .58f, BodyLength = 1.25f, BodyHeight = .72f, LegLength = .4f, HeadSize = .86f, SnoutLength = .18f, Ear = Floppy, EarSize = .55f, EarColor = C("#F2EEE6"), Tail = Curly, Primary = white, Secondary = C("#FFFFFF"), Fluff = 1f });
            B("Cocker Spaniel", Small, new BreedVisual { Scale = .66f, BodyLength = 1.4f, BodyHeight = .74f, LegLength = .46f, HeadSize = .8f, SnoutLength = .3f, Ear = Floppy, EarSize = 1f, EarColor = C("#A86E30"), Tail = Short, Primary = C("#C98A43"), Fluff = .4f });

            // ---------------- Medium (14) ----------------
            B("Border Collie", Medium, new BreedVisual { Scale = .78f, BodyLength = 1.5f, BodyHeight = .72f, LegLength = .6f, HeadSize = .78f, SnoutLength = .36f, Ear = Folded, EarSize = .5f, Tail = Fluffy, TailLength = .6f, Primary = black, Secondary = white, Pattern = Tuxedo, Fluff = .4f });
            B("Australian Shepherd", Medium, new BreedVisual { Scale = .8f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .6f, HeadSize = .8f, SnoutLength = .34f, Ear = Folded, EarSize = .5f, Tail = Short, Primary = C("#9AA2AD"), Secondary = white, PatternColor = C("#2E2C2E"), Pattern = Merle | Tuxedo, Fluff = .35f, Eye = C("#3E8FD0") });
            B("Bulldog", Medium, new BreedVisual { Scale = .72f, BodyLength = 1.45f, BodyHeight = .88f, LegLength = .36f, LegThickness = 1.35f, HeadSize = .96f, SnoutLength = .1f, SnoutHeight = .36f, Ear = Rounded, EarSize = .4f, Tail = Short, Primary = white, PatternColor = C("#C08850"), Pattern = Patches, Wrinkles = true });
            B("Basset Hound", Medium, new BreedVisual { Scale = .72f, BodyLength = 1.9f, BodyHeight = .76f, LegLength = .28f, LegThickness = 1.2f, HeadSize = .8f, SnoutLength = .45f, SnoutHeight = .34f, Ear = Floppy, EarSize = 1.15f, EarColor = C("#7A4A22"), Tail = Straight, Primary = C("#C98A4E"), Secondary = white, PatternColor = C("#2E2622"), Pattern = Saddle | Tuxedo });
            B("Whippet", Medium, new BreedVisual { Scale = .78f, BodyLength = 1.5f, BodyHeight = .58f, LegLength = .9f, LegThickness = .7f, HeadSize = .64f, SnoutLength = .48f, SnoutHeight = .22f, Ear = Folded, EarSize = .4f, Tail = Whip, TailLength = .8f, Primary = C("#C9A27C"), Secondary = white, Pattern = Chest });
            B("Siberian Husky", Medium, new BreedVisual { Scale = .85f, BodyLength = 1.5f, BodyHeight = .76f, LegLength = .62f, HeadSize = .8f, SnoutLength = .34f, Ear = Pointy, EarSize = .55f, Tail = Fluffy, TailLength = .6f, Primary = C("#6E737A"), Secondary = white, Pattern = Tuxedo, Fluff = .3f, Eye = C("#4FB3F0") });
            B("Dalmatian", Medium, new BreedVisual { Scale = .85f, BodyLength = 1.5f, BodyHeight = .72f, LegLength = .72f, HeadSize = .74f, SnoutLength = .4f, Ear = Floppy, EarSize = .55f, EarColor = C("#2A2A2A"), Tail = Whip, TailLength = .65f, Primary = white, Secondary = C("#FFFFFF"), PatternColor = C("#222222"), Pattern = Spots });
            B("Samoyed", Medium, new BreedVisual { Scale = .85f, BodyLength = 1.45f, BodyHeight = .8f, LegLength = .56f, HeadSize = .84f, SnoutLength = .3f, Ear = Pointy, EarSize = .45f, Tail = Fluffy, TailLength = .6f, Primary = C("#FCFBF7"), Secondary = C("#FFFFFF"), Fluff = 1f });
            B("Shar Pei", Medium, new BreedVisual { Scale = .8f, BodyLength = 1.45f, BodyHeight = .8f, LegLength = .5f, HeadSize = .88f, SnoutLength = .34f, SnoutHeight = .44f, Ear = Rounded, EarSize = .32f, Tail = Curly, Primary = C("#C99560"), MuzzleLight = false, Wrinkles = true, Tongue = C("#5A4A8C") });
            B("Chow Chow", Medium, new BreedVisual { Scale = .82f, BodyLength = 1.4f, BodyHeight = .82f, LegLength = .48f, HeadSize = .88f, SnoutLength = .22f, Ear = Rounded, EarSize = .32f, Tail = Curly, Primary = C("#C0682F"), MuzzleLight = false, Fluff = 1f, Tongue = C("#3B3A6E") });
            B("Brittany", Medium, new BreedVisual { Scale = .82f, BodyLength = 1.45f, BodyHeight = .72f, LegLength = .62f, HeadSize = .76f, SnoutLength = .36f, Ear = Floppy, EarSize = .58f, EarColor = C("#C2602E"), Tail = Short, Primary = white, PatternColor = C("#C2602E"), Pattern = Patches | Mask });
            B("Staffordshire Bull Terrier", Medium, new BreedVisual { Scale = .78f, BodyLength = 1.4f, BodyHeight = .8f, LegLength = .5f, LegThickness = 1.25f, HeadSize = .92f, SnoutLength = .26f, SnoutHeight = .36f, Ear = Rounded, EarSize = .36f, Tail = Whip, TailLength = .45f, Primary = C("#7A5238"), Secondary = white, PatternColor = C("#3A271C"), Pattern = Brindle | Chest });
            B("Vizsla", Medium, new BreedVisual { Scale = .86f, BodyLength = 1.5f, BodyHeight = .7f, LegLength = .78f, HeadSize = .74f, SnoutLength = .44f, Ear = Floppy, EarSize = .62f, Tail = Whip, TailLength = .7f, Primary = C("#C0703A"), MuzzleLight = false, Eye = C("#9A6A2E") });
            B("Keeshond", Medium, new BreedVisual { Scale = .82f, BodyLength = 1.4f, BodyHeight = .8f, LegLength = .5f, HeadSize = .84f, SnoutLength = .26f, Ear = Pointy, EarSize = .4f, Tail = Curly, Primary = C("#9A9A92"), Secondary = C("#DADAD2"), PatternColor = C("#3A3A38"), Pattern = Mask | Chest, Fluff = .9f });

            // ---------------- Large (10) ----------------
            B("Labrador Retriever", Large, new BreedVisual { Scale = 1f, BodyLength = 1.55f, BodyHeight = .8f, LegLength = .66f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .4f, SnoutHeight = .36f, Ear = Floppy, EarSize = .52f, Tail = Straight, TailLength = .6f, Primary = C("#EAC77E"), MuzzleLight = false });
            B("Golden Retriever", Large, new BreedVisual { Scale = 1.02f, BodyLength = 1.55f, BodyHeight = .8f, LegLength = .66f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .4f, Ear = Floppy, EarSize = .6f, EarColor = C("#C47F2C"), Tail = Fluffy, TailLength = .65f, Primary = C("#DC9C45"), Secondary = C("#F2C98A"), Pattern = Chest, Fluff = .45f });
            B("German Shepherd", Large, new BreedVisual { Scale = 1.05f, BodyLength = 1.6f, BodyHeight = .8f, LegLength = .7f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .48f, Ear = Pointy, EarSize = .7f, EarColor = C("#2A2420"), Tail = Fluffy, TailLength = .7f, Primary = C("#BF7F40"), PatternColor = C("#2A2420"), Pattern = Saddle | Mask, MuzzleLight = false, Fluff = .2f });
            B("Boxer", Large, new BreedVisual { Scale = 1f, BodyLength = 1.5f, BodyHeight = .8f, LegLength = .74f, LegThickness = 1.1f, HeadSize = .84f, SnoutLength = .18f, SnoutHeight = .4f, Ear = Folded, EarSize = .42f, Tail = Short, Primary = C("#C97C3C"), Secondary = white, PatternColor = C("#2B2421"), Pattern = Mask | Chest, MuzzleLight = false });
            B("Dobermann", Large, new BreedVisual { Scale = 1.05f, BodyLength = 1.5f, BodyHeight = .74f, LegLength = .84f, HeadSize = .74f, SnoutLength = .5f, SnoutHeight = .28f, Ear = Pointy, EarSize = .75f, Tail = Short, Primary = C("#232025"), Secondary = C("#B8642A") });
            B("Rottweiler", Large, new BreedVisual { Scale = 1.08f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .66f, LegThickness = 1.25f, HeadSize = .96f, SnoutLength = .3f, SnoutHeight = .38f, Ear = Folded, EarSize = .45f, Tail = Short, Primary = C("#1F1C1C"), Secondary = C("#A85A26"), Pattern = Chest });
            B("Weimaraner", Large, new BreedVisual { Scale = 1.04f, BodyLength = 1.55f, BodyHeight = .74f, LegLength = .8f, HeadSize = .76f, SnoutLength = .48f, Ear = Floppy, EarSize = .66f, Tail = Whip, TailLength = .6f, Primary = C("#A7A49C"), MuzzleLight = false, Eye = C("#D9A441") });
            B("Bernese Mountain Dog", Large, new BreedVisual { Scale = 1.1f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .64f, LegThickness = 1.2f, HeadSize = .88f, SnoutLength = .34f, Ear = Floppy, EarSize = .55f, Tail = Fluffy, TailLength = .65f, Primary = C("#1E1C1C"), Secondary = white, Pattern = Tuxedo, Fluff = .5f });
            B("Rhodesian Ridgeback", Large, new BreedVisual { Scale = 1.05f, BodyLength = 1.6f, BodyHeight = .76f, LegLength = .8f, HeadSize = .78f, SnoutLength = .46f, Ear = Floppy, EarSize = .55f, Tail = Whip, TailLength = .7f, Primary = C("#C8843F"), PatternColor = C("#5A3418"), MuzzleLight = false, Pattern = Mask });
            B("Alaskan Malamute", Large, new BreedVisual { Scale = 1.12f, BodyLength = 1.6f, BodyHeight = .86f, LegLength = .68f, LegThickness = 1.2f, HeadSize = .88f, SnoutLength = .36f, Ear = Pointy, EarSize = .48f, Tail = Fluffy, TailLength = .6f, Primary = C("#5E6066"), Secondary = white, Pattern = Tuxedo, Fluff = .55f });

            // ---------------- Giant (4) ----------------
            B("Great Dane", Giant, new BreedVisual { Scale = 1.38f, BodyLength = 1.7f, BodyHeight = .8f, LegLength = 1f, LegThickness = 1.1f, HeadSize = .8f, SnoutLength = .46f, SnoutHeight = .4f, Ear = Floppy, EarSize = .5f, Tail = Whip, TailLength = .8f, Primary = C("#D6A764"), PatternColor = C("#2B2421"), Pattern = Mask, MuzzleLight = false });
            B("Saint Bernard", Giant, new BreedVisual { Scale = 1.32f, BodyLength = 1.7f, BodyHeight = .92f, LegLength = .72f, LegThickness = 1.35f, HeadSize = 1f, SnoutLength = .3f, SnoutHeight = .44f, Ear = Floppy, EarSize = .6f, EarColor = C("#A2532A"), Tail = Fluffy, TailLength = .7f, Primary = white, PatternColor = C("#A2532A"), Pattern = Saddle | Patches | Mask, Fluff = .4f });
            B("Newfoundland", Giant, new BreedVisual { Scale = 1.35f, BodyLength = 1.7f, BodyHeight = .92f, LegLength = .7f, LegThickness = 1.35f, HeadSize = .96f, SnoutLength = .3f, SnoutHeight = .42f, Ear = Floppy, EarSize = .52f, Tail = Fluffy, TailLength = .7f, Primary = C("#1C1A1A"), MuzzleLight = false, Fluff = .8f });
            B("Irish Wolfhound", Giant, new BreedVisual { Scale = 1.42f, BodyLength = 1.7f, BodyHeight = .78f, LegLength = .98f, HeadSize = .76f, SnoutLength = .48f, SnoutHeight = .32f, Ear = Folded, EarSize = .42f, Tail = Straight, TailLength = .8f, Primary = C("#9C9488"), Secondary = C("#B9B2A6"), Fluff = .3f, Beard = true, Brows = true });

            return list;
        }
    }
}
