using System;
using NUnit.Framework;
using PawfectPark.Audio;
using PawfectPark.Data;
using PawfectPark.Dogs;
using UnityEngine;

namespace PawfectPark.Tests
{
    public class DogVoiceTests
    {
        const int Rate = 44100;

        [Test]
        public void EverySoundRendersForEveryTier()
        {
            foreach (DogSound s in Enum.GetValues(typeof(DogSound)))
            foreach (SizeTier t in Enum.GetValues(typeof(SizeTier)))
            {
                var data = DogVoice.Render(s, t, Rate);
                Assert.Greater(data.Length, Rate / 20, $"{s}/{t} too short");
                Assert.Less(data.Length, Rate * 2, $"{s}/{t} too long");
                float peak = 0f;
                foreach (var v in data)
                {
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"{s}/{t} has NaN");
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                }
                Assert.That(peak, Is.InRange(0.3f, 1f), $"{s}/{t} peak");
                Assert.Less(Mathf.Abs(data[0]) + Mathf.Abs(data[data.Length - 1]), 0.01f, $"{s}/{t} clicks at the edges");
            }
        }

        [Test]
        public void BigDogsBarkLowerThanToyDogs()
        {
            float toy = Pitch(DogVoice.Render(DogSound.Bark, SizeTier.Toy, Rate));
            float giant = Pitch(DogVoice.Render(DogSound.Bark, SizeTier.Giant, Rate));
            Assert.Greater(toy, giant * 1.8f, $"toy {toy:0} Hz vs giant {giant:0} Hz");
        }

        [Test]
        public void SameSeedIsDeterministic()
        {
            CollectionAssert.AreEqual(DogVoice.Render(DogSound.Growl, SizeTier.Large, Rate, 5),
                DogVoice.Render(DogSound.Growl, SizeTier.Large, Rate, 5));
        }

        /// <summary>Autocorrelation pitch over the middle of the clip.</summary>
        static float Pitch(float[] d)
        {
            int start = d.Length / 4, len = d.Length / 2;
            int minLag = Rate / 1500, maxLag = Rate / 90;
            int best = minLag;
            double bestScore = double.MinValue;
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                double sum = 0;
                for (int i = start; i < start + len - lag; i++) sum += d[i] * d[i + lag];
                sum /= len - lag;
                if (sum > bestScore * 1.05) { bestScore = sum; best = lag; }
            }
            return Rate / (float)best;
        }
    }

    public class SocialRulesTests
    {
        static readonly Rect Park = Rect.MinMaxRect(-8.2f, -3.3f, 8.2f, -1.15f);

        [Test]
        public void EveryInteractionCanBePicked()
        {
            var seen = new System.Collections.Generic.HashSet<Interaction>();
            for (float r = 0f; r < 1f; r += 0.01f) seen.Add(SocialRules.Pick(r));
            Assert.AreEqual(Enum.GetValues(typeof(Interaction)).Length, seen.Count);
            Assert.AreEqual(Interaction.Squabble, SocialRules.Pick(0.9999f));
        }

        [Test]
        public void BarkWordsGetLouderWithSize()
        {
            Assert.AreEqual("Yip!", SocialRules.BarkWord(SizeTier.Toy));
            Assert.AreEqual("WOOF!", SocialRules.BarkWord(SizeTier.Giant));
        }

        [Test]
        public void RunnerFleesAwayFromTheChaser()
        {
            var to = SocialRules.FleeSpot(new Vector2(0f, -2f), new Vector2(-2f, -2f), 5f, -2.5f, Park);
            Assert.AreEqual(5f, to.x, 1e-4f, "runs right, away from a chaser on its left");
            Assert.AreEqual(-2.5f, to.y, 1e-4f);

            // cornered against the right fence: dodges back past the chaser instead
            var cornered = SocialRules.FleeSpot(new Vector2(7.5f, -2f), new Vector2(5f, -2f), 5f, -2f, Park);
            Assert.AreEqual(2.5f, cornered.x, 1e-4f);
            Assert.That(cornered.x, Is.InRange(Park.xMin, Park.xMax));
        }

        [Test]
        public void ButtSniffStandsBehindTheOtherDog()
        {
            // target looks right: the sniffer stands on its left, close enough for a nose to reach
            var spot = SocialRules.BehindSpot(new Vector2(0f, -2f), 1f, 1f, 0.5f, Park, out bool fits);
            Assert.IsTrue(fits);
            Assert.AreEqual(-1.2f, spot.x, 1e-4f);
            var left = SocialRules.BehindSpot(new Vector2(0f, -2f), -1f, 1f, 0.5f, Park, out _);
            Assert.AreEqual(1.2f, left.x, 1e-4f, "looking left: behind is on the right");

            // against the fence there is no room behind
            var fence = SocialRules.BehindSpot(new Vector2(-7.8f, -2f), 1f, 1f, 0.5f, Park, out bool fitsAtFence);
            Assert.IsFalse(fitsAtFence);
            Assert.That(fence.x, Is.InRange(Park.xMin, Park.xMax));
        }

        [Test]
        public void SquabblesEndAsFriends()
        {
            Assert.AreEqual("Friends again!", SocialRules.Label(Interaction.Squabble));
            Assert.AreEqual("Sniff sniff!", SocialRules.Label(Interaction.ButtSniff));
        }

        [Test]
        public void MeetSpotsAreFaceToFaceAndInsideThePark()
        {
            var (left, right) = SocialRules.MeetSpots(new Vector2(3f, -2f), new Vector2(-1f, -3f), 1f, 0.5f, 1f, Park);
            Assert.Less(left.x, right.x);
            Assert.AreEqual(1.5f, right.x - left.x, 1e-4f, "gap = sum of half widths × closeness");
            Assert.AreEqual(1f, (left.x + right.x) * 0.5f, 1e-4f, "around the midpoint");

            Assert.Less(left.y, right.y, "the smaller dog (b, which is on the left) stands in front");

            // near the edge they are pushed back inside
            var (l2, r2) = SocialRules.MeetSpots(new Vector2(8.1f, -1.2f), new Vector2(8.2f, -1.15f), 1.2f, 1.2f, 1f, Park);
            Assert.LessOrEqual(r2.x, Park.xMax + 1e-4f);
            Assert.That(l2.y, Is.InRange(Park.yMin, Park.yMax));
            Assert.That(r2.y, Is.InRange(Park.yMin, Park.yMax));
        }
    }
}
