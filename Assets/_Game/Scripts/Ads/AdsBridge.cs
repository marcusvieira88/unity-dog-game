using Marcusvieira88.GameAds;
using PawfectPark.Core;
using PawfectPark.Integration;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawfectPark.Ads
{
    /// <summary>
    /// Connects the Game SDK to Pawfect Park using only the game's integration hooks (<see cref="GameIntegration"/>):
    /// <list type="bullet">
    /// <item>Rewarded: the "watch ad" button on the park screen appears whenever a rewarded ad is ready.</item>
    /// <item>Interstitial: shown at the game's natural pause (every 3rd unlock, after its popup).</item>
    /// <item>Banner: rendered at the bottom of the Collection screen.</item>
    /// <item>Offer wall: the "Free points" button opens a full-page list of games to try; reaching a goal earns points.</item>
    /// <item>Rewards: credited through <see cref="IRewardSink"/>, which de-duplicates and saves, then acknowledged.</item>
    /// </list>
    /// This folder is its own assembly: delete it (and the package) and the game still builds and plays without ads.
    /// </summary>
    public sealed class AdsBridge : MonoBehaviour
    {
        /// <summary>Demo app seeded by the local API. A settings asset (Tools > Game SDK > Settings) overrides it.</summary>
        public const string DevelopmentAppKey = "app_dogpark_dev";

        private IAdPlacementHost host;
        private Button watchButton;
        private Button offersButton;
        private TMP_Text watchLabel;
        private RewardInfo readyReward;
        private bool fullscreenAdOpen;
        private float timeScaleBeforeAd = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttach();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryAttach();

        private static void TryAttach()
        {
            if (!GameIntegration.IsReady || FindAnyObjectByType<AdsBridge>() != null) return;
            if (GameIntegration.PlacementHost is Object hostObject && hostObject == null) return; // destroyed scene
            // Automated tests run with an isolated save; keep them deterministic and off the network.
            if (GameBootstrap.SavePathOverride != null) return;
            new GameObject("AdsBridge").AddComponent<AdsBridge>();
        }

        private void Start()
        {
            host = GameIntegration.PlacementHost;
            watchButton = host.BoostButtonSlot;
            watchLabel = watchButton.GetComponentInChildren<TMP_Text>(true);
            watchButton.onClick.AddListener(OnWatchClicked);
            offersButton = host.OffersButtonSlot;
            if (offersButton != null) offersButton.onClick.AddListener(OnOffersClicked);
            host.InterstitialOpportunity += OnInterstitialOpportunity;

            GameSdk.OnStatusChanged += OnStatusChanged;
            GameSdk.OnAdLoaded += OnAdLoaded;
            GameSdk.OnAdShown += OnAdShown;
            GameSdk.OnAdClosed += OnAdClosed;
            GameSdk.OnRewardGrantRequested += OnRewardGrantRequested;
            GameSdk.OnOfferwallOpened += OnOfferwallOpened;
            GameSdk.OnOfferwallClosed += OnOfferwallClosed;

            if (GameSdk.IsInitialized)
            {
                OnStatusChanged(GameSdk.Status); // scene reloaded; the SDK keeps running
                return;
            }

            var config = GameSdkConfig.FromSettings();
            if (string.IsNullOrEmpty(config.AppKey)) config.AppKey = DevelopmentAppKey;
            // The game has no consent screen yet, so it reports "no consent" and the server must not personalise.
            config.ConsentGiven = false;
            config.PauseAudioDuringAds = true;
            GameSdk.Initialize(config);
        }

        private void OnDestroy()
        {
            GameSdk.OnStatusChanged -= OnStatusChanged;
            GameSdk.OnAdLoaded -= OnAdLoaded;
            GameSdk.OnAdShown -= OnAdShown;
            GameSdk.OnAdClosed -= OnAdClosed;
            GameSdk.OnRewardGrantRequested -= OnRewardGrantRequested;
            GameSdk.OnOfferwallOpened -= OnOfferwallOpened;
            GameSdk.OnOfferwallClosed -= OnOfferwallClosed;
            if (host != null) host.InterstitialOpportunity -= OnInterstitialOpportunity;
            if (fullscreenAdOpen) Time.timeScale = timeScaleBeforeAd;
        }

        private void Update()
        {
            if (watchButton == null) // the game's UI was destroyed (scene unloaded): detach
            {
                Destroy(gameObject);
                return;
            }
            var show = !fullscreenAdOpen && GameSdk.IsAdReady(AdPlacement.Rewarded);
            if (watchButton.gameObject.activeSelf != show) watchButton.gameObject.SetActive(show);
            if (show && watchLabel != null) watchLabel.text = "<size=60%>WATCH AD</size>\n" + Describe(readyReward);
            if (offersButton != null)
            {
                var offers = !fullscreenAdOpen && GameSdk.IsOfferwallAvailable;
                if (offersButton.gameObject.activeSelf != offers) offersButton.gameObject.SetActive(offers);
            }
        }

        private void OnStatusChanged(SdkStatus status)
        {
            var slot = host.BannerSlot;
            if (slot == null) return;
            if (status.IsReady)
            {
                slot.gameObject.SetActive(true);
                GameSdk.ShowBanner(slot);
            }
            else if (status.State == SdkState.Disabled || status.State == SdkState.Error)
            {
                GameSdk.HideBanner();
                slot.gameObject.SetActive(false);
            }
        }

        // The SDK caches one rewarded ad and preloads the next while the current one plays,
        // so the most recently loaded rewarded ad is always the one the button will show.
        private void OnAdLoaded(AdInfo ad)
        {
            if (ad.Placement == AdPlacement.Rewarded) readyReward = ad.Reward;
        }

        private void OnWatchClicked() => GameSdk.ShowRewarded("park_watch_button");

        private void OnOffersClicked() => GameSdk.ShowOfferwall("park_offers_button");

        // The offer wall covers the park like a full-screen ad, so the game pauses the same way.
        private void OnOfferwallOpened() => Pause();
        private void OnOfferwallClosed() => Resume();

        private void OnInterstitialOpportunity()
        {
            // Never force a wait: if nothing is loaded the player just keeps playing.
            if (GameSdk.IsAdReady(AdPlacement.Interstitial)) GameSdk.ShowInterstitial();
        }

        private void OnAdShown(AdInfo ad)
        {
            if (ad.Placement != AdPlacement.Banner) Pause();
        }

        private void OnAdClosed(AdInfo ad) => Resume();

        private void Pause()
        {
            if (fullscreenAdOpen) return;
            fullscreenAdOpen = true;
            timeScaleBeforeAd = Time.timeScale;
            Time.timeScale = 0f; // freezes combo and boost timers while the ad or offer wall is on screen
        }

        private void Resume()
        {
            if (!fullscreenAdOpen) return;
            fullscreenAdOpen = false;
            Time.timeScale = timeScaleBeforeAd;
        }

        private void OnRewardGrantRequested(RewardGrant grant)
        {
            var sink = GameIntegration.RewardSink;
            if (sink == null) return; // not acknowledged, so it is delivered again once the game is ready
            var credited = sink.GrantReward(grant.Id, grant.RewardType, grant.Amount);
            if (!credited) Debug.Log($"[Ads] Grant {grant.Id} was already credited or is unknown; acknowledging");
            // The sink has saved the credit, so acknowledging can no longer lose the reward.
            GameSdk.AcknowledgeGrant(grant.Id);
        }

        private static string Describe(RewardInfo reward)
        {
            if (reward == null) return "Free reward";
            switch (reward.Type)
            {
                case GameRewardSink.Boost2x: return "2x points";
                case GameRewardSink.Points: return $"+{reward.Amount} pts";
                case GameRewardSink.Treat: return "Dog treat";
                default: return "Free reward";
            }
        }
    }
}
