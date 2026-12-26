using System;
using PawfectPark.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PawfectPark.Integration
{
    /// <summary>
    /// Credits rewards granted by an external system (for example an ads SDK).
    /// Implementations must be idempotent per <c>grantId</c> and persist the credit before returning,
    /// so the caller can safely acknowledge the grant afterwards.
    /// </summary>
    public interface IRewardSink
    {
        /// <returns>true if the reward was credited now, false if it was a duplicate or unknown.</returns>
        bool GrantReward(string grantId, string rewardType, long amount);
    }

    /// <summary>Places in the game UI where an ads SDK may render.</summary>
    public interface IAdPlacementHost
    {
        /// <summary>Banner area at the bottom of the Collection screen (hidden until used).</summary>
        RectTransform BannerSlot { get; }

        /// <summary>"2x points" button on the Park screen (hidden until used).</summary>
        Button BoostButtonSlot { get; }

        /// <summary>"Free points" button on the Park screen, above the boost slot (hidden until used).</summary>
        Button OffersButtonSlot { get; }

        /// <summary>Raised at a natural pause (after every 3rd unlock, once its popup is closed) where an interstitial fits.</summary>
        event Action InterstitialOpportunity;
    }

    /// <summary>Where integrations find the game's hooks. Set by the bootstrap.</summary>
    public static class GameIntegration
    {
        public static IRewardSink RewardSink { get; internal set; }
        public static IAdPlacementHost PlacementHost { get; internal set; }

        /// <summary>Raised once the game has finished booting and the hooks above are ready.</summary>
        public static event Action Ready;

        internal static void SetReady(IRewardSink sink, IAdPlacementHost host)
        {
            RewardSink = sink;
            PlacementHost = host;
            Ready?.Invoke();
        }

        internal static void Clear()
        {
            RewardSink = null;
            PlacementHost = null;
            Ready = null;
        }

        public static bool IsReady => RewardSink != null && PlacementHost != null;
    }

    /// <summary>Reward types: points (flat), boost_2x (amount = seconds), treat (amount = affection xp).</summary>
    public sealed class GameRewardSink : IRewardSink
    {
        public const string Points = "points";
        public const string Boost2x = "boost_2x";
        public const string Treat = "treat";
        const int RememberedGrants = 128;

        public bool GrantReward(string grantId, string rewardType, long amount)
        {
            if (string.IsNullOrEmpty(grantId) || Game.Save == null) return false;
            var seen = Game.Save.grantedRewardIds;
            if (seen.Contains(grantId)) return false;

            switch (rewardType)
            {
                case Points:
                    Game.Flow.GrantPoints(amount, "Reward");
                    break;
                case Boost2x:
                    Game.Score.SetBoost(2f, Mathf.Clamp(amount, 5, 600));
                    Game.Ui?.Toast($"2x points for {amount} seconds!");
                    Game.Audio.Play(Audio.Sfx.Reward);
                    break;
                case Treat:
                    Game.Flow.GrantTreat((int)Mathf.Clamp(amount, 1, 500));
                    break;
                default:
                    Debug.LogWarning($"[Rewards] Unknown reward type '{rewardType}' ({grantId})");
                    return false;
            }

            seen.Add(grantId);
            if (seen.Count > RememberedGrants) seen.RemoveRange(0, seen.Count - RememberedGrants);
            // Persist now: once we return, the grant gets acknowledged and won't be delivered again.
            Game.SaveService?.Save(Game.Save);
            Game.Dirty = false;
            return true;
        }
    }
}
