using System;
using System.Collections.Generic;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Dogs;
using PawfectPark.Integration;
using PawfectPark.Systems;
using PawfectPark.Util;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PawfectPark.UI
{
    /// <summary>Builds the whole UI in code and exposes the ad placement slots.</summary>
    public sealed class UiRoot : MonoBehaviour, IAdPlacementHost
    {
        Canvas canvas;
        RectTransform root;

        // HUD
        TextMeshProUGUI pointsText, comboText, boostText, nextTitle, nextName, nextPoints, collectionLabel, hintText;
        Image nextBar, nextPortrait, pawIcon;
        long shownPoints;
        float pointsPop;

        // trick bar
        RectTransform trickBar;
        TextMeshProUGUI dogName, dogTier, affectionLabel;
        Image affectionBar, dogPortrait;
        readonly List<TrickButton> trickButtons = new List<TrickButton>();

        // toast
        RectTransform toastRoot;
        TextMeshProUGUI toastText;
        CanvasGroup toastGroup;
        float toastUntil;
        readonly Queue<string> toastQueue = new Queue<string>();

        Button boostButton;
        Button offersButton;
        CollectionView collection;
        NewFriendPopup newFriend;
        SettingsPanel settings;
        MissionsPanel missions;
        DogDetailPanel dogDetail;
        bool interstitialPending;

        // missions
        TextMeshProUGUI missionsLabel;
        Image missionsBadge;
        TextMeshProUGUI missionsBadgeText;
        RectTransform captionBar;
        TextMeshProUGUI captionTitle, captionLine;
        float nextMissionRefresh;
        readonly List<GameObject> menuButtons = new List<GameObject>();

        public event Action InterstitialOpportunity;
        public RectTransform BannerSlot => collection.BannerSlot;
        public Button BoostButtonSlot => boostButton;
        public Button OffersButtonSlot => offersButton;
        public bool IsModalOpen => collection.IsOpen || newFriend.IsOpen || settings.IsOpen || missions.IsOpen || dogDetail.IsOpen;

        sealed class TrickButton
        {
            public TrickDefinition Trick;
            public Button Button;
            public Image Background, Cooldown;
            public TextMeshProUGUI Label, Sub;
        }

        public void Build()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            root = (RectTransform)go.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            BuildHud();
            BuildTrickBar();
            BuildBoostSlot();
            BuildToast();

            BuildCaptionBar();
            collection = new CollectionView(root);
            missions = new MissionsPanel(root);
            dogDetail = new DogDetailPanel(root);
            collection.DogClicked = b => dogDetail.Open(b);
            dogDetail.Changed = () => collection.RefreshIfOpen();
            settings = new SettingsPanel(root);
            newFriend = new NewFriendPopup(root);
            toastRoot.SetAsLastSibling(); // toasts float above every panel

            GameEvents.BreedUnlocked += OnBreedUnlocked;
            GameEvents.SelectedDogChanged += _ => RefreshTrickBar();
            GameEvents.AffectionLevelUp += (_, __) => RefreshTrickBar();
            GameEvents.YardChanged += () => collection.RefreshIfOpen();
            // Hold the opportunity until popups (like "New friend!") are dismissed: that is the natural pause.
            GameEvents.InterstitialOpportunity += () => interstitialPending = true;

            shownPoints = Game.Score.Points;
            pointsText.text = Fmt.Points(shownPoints);   // a loaded save shows its points straight away
            RefreshAll();
        }

        // ------------------------------------------------------------------ HUD

        void BuildHud()
        {
            // points card (top-left)
            var card = UiKit.Panel(root, "PointsCard", UiKit.Cream).rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -24), new Vector2(430, 128));
            var pawBg = UiKit.Image(card, "PawBg", UiKit.Orange, Art.ProceduralShapes.Circle);
            pawBg.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(96, 96));
            pawIcon = UiKit.Image(pawBg.transform, "Paw", Color.white, Art.ProceduralShapes.Paw);
            pawIcon.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            pointsText = UiKit.Text(card, "Points", "0", 62, UiKit.Ink, TextAlignmentOptions.Left);
            pointsText.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(130, 14), new Vector2(290, 70));
            var label = UiKit.Text(card, "PointsLabel", "points", 26, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            label.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(132, -34), new Vector2(200, 34));

            comboText = UiKit.Text(root, "Combo", "", 34, UiKit.Pink, TextAlignmentOptions.Left);
            comboText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -160), new Vector2(400, 44));
            boostText = UiKit.Text(root, "Boost", "", 32, UiKit.Purple, TextAlignmentOptions.Left);
            boostText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -204), new Vector2(420, 44));

            // next unlock (top-center)
            var next = UiKit.Panel(root, "NextCard", UiKit.Cream).rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(640, 128));
            var portraitBg = UiKit.Image(next, "PortraitBg", UiKit.CreamDark, UiKit.Rounded, true, 2f);
            portraitBg.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(104, 104));
            nextPortrait = UiKit.Image(portraitBg.transform, "Portrait", Color.black, null);
            nextPortrait.preserveAspect = true;
            nextPortrait.rectTransform.Stretch(4, 4, 4, 4);
            nextTitle = UiKit.Text(next, "NextTitle", "Next friend", 24, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            nextTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(136, -14), new Vector2(480, 30));
            nextName = UiKit.Text(next, "NextName", "???", 34, UiKit.Ink, TextAlignmentOptions.Left);
            nextName.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(136, -42), new Vector2(300, 40));
            nextPoints = UiKit.Text(next, "NextPoints", "", 28, UiKit.Orange, TextAlignmentOptions.Right);
            nextPoints.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -44), new Vector2(220, 36));
            nextBar = UiKit.Bar(next, "NextBar", UiKit.CreamDark, UiKit.Orange);
            ((RectTransform)nextBar.transform.parent).Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(136, 18), new Vector2(482, 28));

            // collection + settings (top-right)
            var colBtn = UiKit.Button(root, "CollectionButton", "Collection", UiKit.Blue, () => collection.Open(), out collectionLabel, 32);
            ((RectTransform)colBtn.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -24), new Vector2(300, 92));
            collectionLabel.enableAutoSizing = true;
            collectionLabel.fontSizeMin = 20;
            collectionLabel.fontSizeMax = 32;
            var setBtn = UiKit.Button(root, "SettingsButton", "Settings", UiKit.InkSoft, () => settings.Open(), 28);
            ((RectTransform)setBtn.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -128), new Vector2(300, 64));

            var misBtn = UiKit.Button(root, "MissionsButton", "Missions", UiKit.Green, () => missions.Open(), out missionsLabel, 32);
            ((RectTransform)misBtn.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-28, -208), new Vector2(300, 92));
            missionsLabel.enableAutoSizing = true;
            missionsLabel.fontSizeMin = 20;
            missionsLabel.fontSizeMax = 32;
            menuButtons.Add(colBtn.gameObject);
            menuButtons.Add(setBtn.gameObject);
            menuButtons.Add(misBtn.gameObject);
            missionsBadge = UiKit.Image(misBtn.transform, "Badge", UiKit.Red, Art.ProceduralShapes.Circle);
            missionsBadge.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(10, -8), new Vector2(46, 46));
            missionsBadgeText = UiKit.Text(missionsBadge.transform, "Count", "", 26, Color.white);
            missionsBadgeText.rectTransform.Stretch();
        }

        /// <summary>While a mission plays, the trick bar makes way for a caption that tells the story.</summary>
        void BuildCaptionBar()
        {
            var bar = UiKit.Panel(root, "MissionCaption", UiKit.Cream).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1560, 168));
            captionBar = bar;
            captionTitle = UiKit.Text(bar, "Title", "", 28, UiKit.Orange);
            captionTitle.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(1400, 36));
            captionLine = UiKit.Text(bar, "Line", "", 46, UiKit.Ink);
            captionLine.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(1460, 70));
            captionLine.enableAutoSizing = true;
            captionLine.fontSizeMin = 26;
            captionLine.fontSizeMax = 46;
            bar.gameObject.SetActive(false);
        }

        public void ShowMissionCaption(string title, string line)
        {
            captionBar.gameObject.SetActive(true);
            trickBar.gameObject.SetActive(false);
            foreach (var b in menuButtons) b.SetActive(false);   // no menus while the team is at work
            captionTitle.text = title;
            captionLine.text = line;
        }

        public void HideMissionCaption()
        {
            if (captionBar == null) return;
            captionBar.gameObject.SetActive(false);
            trickBar.gameObject.SetActive(true);
            foreach (var b in menuButtons) b.SetActive(true);
            RefreshAll();
        }

        void RefreshMissionsButton()
        {
            int n = Game.Missions?.NewCount ?? 0;
            missionsBadge.gameObject.SetActive(n > 0);
            missionsBadgeText.text = n.ToString();
            missionsLabel.text = $"Missions  {Game.Missions?.DoneCount ?? 0}/{Missions.All.Length}";
        }

        void BuildTrickBar()
        {
            var bar = UiKit.Panel(root, "TrickBar", UiKit.Cream).rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1560, 168));
            trickBar = bar;

            var portraitBg = UiKit.Image(bar, "PortraitBg", UiKit.CreamDark, UiKit.Rounded, true, 2f);
            portraitBg.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(132, 132));
            dogPortrait = UiKit.Image(portraitBg.transform, "Portrait", Color.white, null);
            dogPortrait.preserveAspect = true;
            dogPortrait.rectTransform.Stretch(4, 4, 4, 4);

            dogName = UiKit.Text(bar, "DogName", "", 36, UiKit.Ink, TextAlignmentOptions.Left);
            dogName.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(166, -16), new Vector2(330, 44));
            dogTier = UiKit.Text(bar, "DogTier", "", 24, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            dogTier.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(166, -60), new Vector2(330, 30));
            affectionLabel = UiKit.Text(bar, "AffectionLabel", "", 24, UiKit.Pink, TextAlignmentOptions.Left);
            affectionLabel.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(166, 52), new Vector2(330, 30));
            affectionBar = UiKit.Bar(bar, "AffectionBar", UiKit.CreamDark, UiKit.Pink);
            ((RectTransform)affectionBar.transform.parent).Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(166, 20), new Vector2(310, 26));

            hintText = UiKit.Text(bar, "Hint", "Tap a dog to pet it, or tap the grass to throw a ball!", 30, UiKit.InkSoft, TextAlignmentOptions.Center, FontStyles.Normal);
            hintText.rectTransform.Stretch(500, 20, 20, 20);

            float x = 500f;
            foreach (var trick in Tricks.All)
            {
                var tb = new TrickButton { Trick = trick };
                tb.Button = UiKit.Button(bar, "Trick_" + trick.Name, "", UiKit.Orange, () => OnTrickClicked(trick), out _, 30, 1.6f);
                tb.Background = tb.Button.GetComponent<Image>();
                var rt = (RectTransform)tb.Button.transform;
                rt.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(160, 130));
                tb.Label = rt.Find("Label").GetComponent<TextMeshProUGUI>();
                tb.Label.text = trick.Name;
                tb.Label.rectTransform.Stretch(6, 6, 18, 50);
                tb.Label.textWrappingMode = TextWrappingModes.Normal;
                tb.Label.fontSize = 28;
                tb.Sub = UiKit.Text(rt, "Sub", "", 22, new Color(1, 1, 1, 0.9f), TextAlignmentOptions.Center, FontStyles.Normal);
                tb.Sub.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(150, 30));
                tb.Cooldown = UiKit.Image(rt, "Cooldown", new Color(0.2f, 0.1f, 0.05f, 0.35f), UiKit.Rounded, true, 1.6f);
                tb.Cooldown.type = Image.Type.Filled;
                tb.Cooldown.fillMethod = Image.FillMethod.Vertical;
                tb.Cooldown.fillOrigin = 0;
                tb.Cooldown.rectTransform.Stretch();
                trickButtons.Add(tb);
                x += 174f;
            }
        }

        void BuildBoostSlot()
        {
            boostButton = UiKit.Button(root, "BoostSlot", "2x Points", UiKit.Purple, null, 32);
            ((RectTransform)boostButton.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 210), new Vector2(260, 100));
            boostButton.gameObject.SetActive(false); // reserved for an ads integration

            offersButton = UiKit.Button(root, "OffersSlot", "Free points", UiKit.Green, null, 30);
            ((RectTransform)offersButton.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 326), new Vector2(260, 92));
            offersButton.gameObject.SetActive(false); // reserved for an ads integration
        }

        void BuildToast()
        {
            var panel = UiKit.Panel(root, "Toast", UiKit.Ink.WithAlpha(0.92f), 1.6f);
            toastRoot = panel.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(900, 70));
            panel.raycastTarget = false;
            toastGroup = panel.gameObject.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.alpha = 0f;
            toastText = UiKit.Text(toastRoot, "Text", "", 28, Color.white);
            toastText.rectTransform.Stretch(20, 20, 4, 4);
        }

        public void Toast(string message)
        {
            // The "New friend!" card sits where toasts appear, so hold toasts until it is dismissed.
            if (toastUntil > Time.unscaledTime || newFriend.IsOpen) { if (toastQueue.Count < 4) toastQueue.Enqueue(message); return; }
            ShowToast(message);
        }

        void ShowToast(string message)
        {
            toastText.text = message;
            float w = Mathf.Clamp(toastText.GetPreferredValues(message).x + 60f, 300f, 1500f);
            toastRoot.sizeDelta = new Vector2(w, 70);
            toastUntil = Time.unscaledTime + 2.4f;
        }

        // ------------------------------------------------------------------ events

        void OnTrickClicked(TrickDefinition trick)
        {
            var dog = Game.Yard.Selected;
            if (dog == null) return;
            int level = Game.Affection.Level(dog.Breed.Index);
            if (!TrickService.IsUnlocked(trick, level))
            {
                Toast($"{trick.Name} unlocks at affection Lv {trick.UnlockLevel}. Keep petting {dog.Breed.Name}!");
                return;
            }
            Game.Flow.TryTrick(dog, trick);
        }

        void OnBreedUnlocked(BreedDefinition breed)
        {
            newFriend.Enqueue(breed);
            RefreshAll();
        }

        public void RefreshAll()
        {
            RefreshNext();
            RefreshTrickBar();
            collectionLabel.text = $"Collection  {Game.Unlocks.UnlockedCount}/{BreedCatalog.Count}";
            collection.RefreshIfOpen();
            missions.RefreshIfOpen();
            RefreshMissionsButton();
        }

        void RefreshNext()
        {
            var next = Game.Unlocks.NextLocked;
            if (next == null)
            {
                nextTitle.text = "Every level complete";
                nextName.text = "All friends found!";
                nextPoints.text = "";
                nextBar.fillAmount = 1f;
                nextPortrait.color = Color.white;
                nextPortrait.sprite = Game.Portraits.Get(BreedCatalog.Count - 1);
                return;
            }
            int found = 0, inLevel = 0;
            foreach (var b in BreedCatalog.InLevel(next.Level))
            {
                inLevel++;
                if (Game.Unlocks.IsUnlocked(b.Index)) found++;
            }
            nextTitle.text = $"Next friend  ·  Level {next.Level}  ·  {found}/{inLevel} found";
            nextName.text = $"{GameBalance.TierLabel(next.Tier)} dog";
            nextPoints.text = $"{Fmt.Points(next.Threshold)} pts";
            long prev = next.UnlockOrder > 0 ? BreedCatalog.UnlockOrder[next.UnlockOrder - 1].Threshold : 0;
            nextBar.fillAmount = Mathf.InverseLerp(prev, next.Threshold, Game.Score.Points);
            nextPortrait.sprite = Game.Portraits.Get(next.Index);
            nextPortrait.color = new Color(0.25f, 0.18f, 0.14f, 0.85f); // silhouette
        }

        void RefreshTrickBar()
        {
            var dog = Game.Yard?.Selected;
            bool has = dog != null;
            hintText.gameObject.SetActive(!has);
            dogName.gameObject.SetActive(has);
            dogTier.gameObject.SetActive(has);
            affectionLabel.gameObject.SetActive(has);
            affectionBar.transform.parent.gameObject.SetActive(has);
            dogPortrait.transform.parent.gameObject.SetActive(has);
            foreach (var tb in trickButtons) tb.Button.gameObject.SetActive(has);
            if (!has) return;

            var b = dog.Breed;
            int level = Game.Affection.Level(b.Index);
            dogName.text = b.Name;
            int per = GameBalance.TierBasePoints[(int)b.Tier];
            dogTier.text = $"{GameBalance.TierLabel(b.Tier)} · {per} {(per == 1 ? "pt" : "pts")} per pet";
            affectionLabel.text = level >= GameBalance.MaxAffectionLevel ? "Affection MAX" : $"Affection Lv {level}";
            dogPortrait.sprite = Game.Portraits.Get(b.Index);
        }

        void Update()
        {
            if (Game.Score == null) return;
            if (Time.unscaledTime >= nextMissionRefresh)
            {
                nextMissionRefresh = Time.unscaledTime + 0.5f;
                RefreshMissionsButton();
            }

            if (interstitialPending && !IsModalOpen)
            {
                interstitialPending = false;
                InterstitialOpportunity?.Invoke();
            }

            // points counter rolls up
            long target = Game.Score.Points;
            if (shownPoints != target)
            {
                long diff = target - shownPoints;
                long step = Math.Max(1, (long)Math.Ceiling(Math.Abs(diff) * Mathf.Min(1f, Time.unscaledDeltaTime * 12f)));
                shownPoints += Math.Sign(diff) * Math.Min(step, Math.Abs(diff));
                pointsText.text = Fmt.Points(shownPoints);
                pointsPop = 1f;
                RefreshNext();
            }
            pointsPop = Mathf.MoveTowards(pointsPop, 0f, Time.unscaledDeltaTime * 4f);
            pawIcon.transform.parent.localScale = Vector3.one * (1f + Ease.Bump(pointsPop) * 0.12f);
            pointsText.transform.localScale = Vector3.one * (1f + pointsPop * 0.06f);

            float combo = Game.Combo.Current;
            comboText.text = combo > 1.05f ? $"Combo x{combo:0.0}" : "";
            float boost = Game.Score.BoostRemaining;
            boostText.text = boost > 0f ? $"{Game.Score.BoostMultiplier:0}x BOOST  {Fmt.Seconds(boost)}" : "";

            // trick buttons
            var dog = Game.Yard?.Selected;
            if (dog != null)
            {
                int level = Game.Affection.Level(dog.Breed.Index);
                affectionBar.fillAmount = Game.Affection.Progress01(dog.Breed.Index);
                foreach (var tb in trickButtons)
                {
                    bool unlocked = TrickService.IsUnlocked(tb.Trick, level);
                    float cd = Game.Tricks.Cooldown01(dog.Breed.Index, tb.Trick);
                    tb.Background.color = unlocked ? UiKit.Orange : UiKit.Disabled;
                    tb.Cooldown.fillAmount = unlocked ? cd : 0f;
                    long pts = ScoreService.TrickPoints(dog.Breed.Tier, level, tb.Trick, Game.Score.BoostMultiplier);
                    tb.Sub.text = !unlocked ? $"Lv {tb.Trick.UnlockLevel}" :
                        cd > 0f ? $"{Game.Tricks.Remaining(dog.Breed.Index, tb.Trick.Id):0.0}s" : $"+{Fmt.Points(pts)}";
                }
            }

            // toast fade (a toast interrupted by the "New friend!" card is shown again afterwards)
            if (newFriend.IsOpen && Time.unscaledTime < toastUntil)
            {
                var interrupted = new Queue<string>(toastQueue);
                toastQueue.Clear();
                toastQueue.Enqueue(toastText.text);
                foreach (var m in interrupted) toastQueue.Enqueue(m);
                toastUntil = 0f;
            }
            bool showing = Time.unscaledTime < toastUntil;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, showing ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (!showing && !newFriend.IsOpen && toastGroup.alpha <= 0.01f && toastQueue.Count > 0) ShowToast(toastQueue.Dequeue());

            newFriend.Tick();
        }

        void OnDestroy()
        {
            GameEvents.BreedUnlocked -= OnBreedUnlocked;
        }
    }
}
