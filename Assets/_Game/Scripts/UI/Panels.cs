using System.Collections.Generic;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawfectPark.UI
{
    /// <summary>Grid of all 50 breeds, grouped by size. Tap an unlocked breed to add/remove it from the park.</summary>
    public sealed class CollectionView
    {
        readonly GameObject rootGo;
        readonly TextMeshProUGUI title;
        readonly List<Card> cards = new List<Card>();
        public RectTransform BannerSlot { get; }
        public bool IsOpen => rootGo.activeSelf;

        sealed class Card
        {
            public BreedDefinition Breed;
            public Image Background, Portrait;
            public TextMeshProUGUI Name, Sub;
        }

        public CollectionView(RectTransform parent)
        {
            var dim = UiKit.Dimmer(parent, "Collection");
            rootGo = dim.gameObject;

            var panel = UiKit.Panel(dim.transform, "Panel", UiKit.Cream).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640, 980));
            panel.gameObject.AddComponent<PopIn>();

            title = UiKit.Text(panel, "Title", "Your pack", 52, UiKit.Ink, TextAlignmentOptions.Left);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -28), new Vector2(900, 64));
            var subtitle = UiKit.Text(panel, "Subtitle", "Tap a dog to bring it to the park (up to 4 at a time).", 26, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            subtitle.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -94), new Vector2(1000, 34));

            var close = UiKit.Button(panel, "Close", "Close", UiKit.Orange, Close, 30);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(180, 76));

            // reserved banner slot at the bottom (an ads integration may use it)
            BannerSlot = UiKit.Rect(panel, "BannerSlot").Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(1000, 110));
            BannerSlot.gameObject.SetActive(false);

            // scroll view
            var view = UiKit.Image(panel, "Viewport", Color.white).rectTransform;
            view.Stretch(36, 36, 150, 36);
            // When an integration shows the banner slot, lift the grid so the banner never covers dogs.
            BannerSlot.gameObject.AddComponent<ReserveSpaceWhileActive>().Init(view, 142f);
            view.gameObject.AddComponent<RectMask2D>();
            view.GetComponent<Image>().raycastTarget = true;
            view.GetComponent<Image>().color = new Color(1, 1, 1, 0.001f);

            var content = UiKit.Rect(view, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12;
            vlg.padding = new RectOffset(12, 12, 4, 24);
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = true;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            foreach (SizeTier tier in System.Enum.GetValues(typeof(SizeTier)))
            {
                var header = UiKit.Text(content, "Header", $"{GameBalance.TierLabel(tier)} dogs", 34, UiKit.Orange, TextAlignmentOptions.Left);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;

                var grid = UiKit.Rect(content, "Grid");
                var g = grid.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = new Vector2(240, 270);
                g.spacing = new Vector2(16, 16);
                g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                g.constraintCount = 6;

                foreach (var b in BreedCatalog.All)
                    if (b.Tier == tier) cards.Add(BuildCard(grid, b));
            }

            rootGo.SetActive(false);
        }

        Card BuildCard(Transform parent, BreedDefinition b)
        {
            var c = new Card { Breed = b };
            c.Background = UiKit.Panel(parent, "Card_" + b.Name, Color.white, 1.6f);
            var btn = c.Background.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => OnCardClicked(c));
            c.Background.gameObject.AddComponent<PressScale>();

            c.Portrait = UiKit.Image(c.Background.transform, "Portrait", Color.white, null);
            c.Portrait.preserveAspect = true;
            c.Portrait.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(190, 180));
            c.Name = UiKit.Text(c.Background.transform, "Name", "", 24, UiKit.Ink);
            c.Name.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 42), new Vector2(228, 32));
            c.Name.enableAutoSizing = true;
            c.Name.fontSizeMin = 16;
            c.Name.fontSizeMax = 24;
            c.Sub = UiKit.Text(c.Background.transform, "Sub", "", 21, UiKit.InkSoft, TextAlignmentOptions.Center, FontStyles.Normal);
            c.Sub.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(228, 28));
            return c;
        }

        void OnCardClicked(Card c)
        {
            int i = c.Breed.Index;
            if (!Game.Unlocks.IsUnlocked(i))
            {
                Game.Ui.Toast($"Reach {Fmt.Points(c.Breed.Threshold)} points to meet this friend.");
                return;
            }
            if (Game.Yard.Contains(i))
            {
                if (!Game.Yard.Remove(i)) Game.Ui.Toast("Keep at least one dog in the park!");
            }
            else if (Game.Yard.Count >= GameBalance.MaxYardDogs)
            {
                Game.Ui.Toast("The park is full (4 dogs). Tap a dog marked \"In the park\" to send it home first.");
            }
            else
            {
                Game.Yard.Add(i, true);
            }
            Refresh();
        }

        public void Open()
        {
            rootGo.SetActive(true);
            Refresh();
        }

        public void Close() => rootGo.SetActive(false);

        public void RefreshIfOpen()
        {
            if (IsOpen) Refresh();
        }

        void Refresh()
        {
            title.text = $"Your pack  {Game.Unlocks.UnlockedCount}/{BreedCatalog.Count}";
            foreach (var c in cards)
            {
                int i = c.Breed.Index;
                bool unlocked = Game.Unlocks.IsUnlocked(i);
                bool inYard = unlocked && Game.Yard.Contains(i);
                c.Portrait.sprite = Game.Portraits.Get(i);
                c.Portrait.color = unlocked ? Color.white : new Color(0.3f, 0.22f, 0.17f, 0.35f);
                c.Name.text = unlocked ? c.Breed.Name : "???";
                c.Sub.text = !unlocked ? $"{Fmt.Points(c.Breed.Threshold)} pts" : inYard ? "In the park" : "Tap to bring";
                c.Sub.color = inYard ? UiKit.Green : UiKit.InkSoft;
                c.Background.color = inYard ? ColorUtil.Hex("#E9F8EC") : (unlocked ? Color.white : UiKit.CreamDark);
            }
        }
    }

    /// <summary>"New friend!" celebration shown when a breed unlocks (queued).</summary>
    public sealed class NewFriendPopup
    {
        readonly GameObject rootGo;
        readonly Image portrait;
        readonly TextMeshProUGUI nameText, tierText;
        readonly Queue<BreedDefinition> queue = new Queue<BreedDefinition>();
        readonly RectTransform portraitRt;
        public bool IsOpen => rootGo.activeSelf;

        public NewFriendPopup(RectTransform parent)
        {
            var dim = UiKit.Dimmer(parent, "NewFriend");
            rootGo = dim.gameObject;
            var card = UiKit.Panel(dim.transform, "Card", UiKit.Cream).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 800));
            card.gameObject.AddComponent<PopIn>();

            var title = UiKit.Text(card, "Title", "New friend!", 64, UiKit.Orange);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(640, 80));

            var glow = UiKit.Image(card, "Glow", UiKit.Gold.WithAlpha(0.35f), Art.ProceduralShapes.Circle);
            glow.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -320), new Vector2(420, 420));
            portrait = UiKit.Image(card, "Portrait", Color.white, null);
            portrait.preserveAspect = true;
            portraitRt = portrait.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -320), new Vector2(380, 380));

            nameText = UiKit.Text(card, "Name", "", 50, UiKit.Ink);
            nameText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 236), new Vector2(660, 64));
            nameText.enableAutoSizing = true;
            nameText.fontSizeMin = 28;
            nameText.fontSizeMax = 50;
            tierText = UiKit.Text(card, "Tier", "", 28, UiKit.InkSoft, TextAlignmentOptions.Center, FontStyles.Normal);
            tierText.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 160), new Vector2(660, 70));
            tierText.textWrappingMode = TextWrappingModes.Normal;
            tierText.overflowMode = TextOverflowModes.Overflow;

            var ok = UiKit.Button(card, "Ok", "Hooray!", UiKit.Green, Next, 40);
            ((RectTransform)ok.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(340, 104));

            rootGo.SetActive(false);
        }

        public void Enqueue(BreedDefinition breed)
        {
            queue.Enqueue(breed);
            if (!IsOpen) Next();
        }

        void Next()
        {
            if (queue.Count == 0)
            {
                rootGo.SetActive(false);
                return;
            }
            var b = queue.Dequeue();
            rootGo.SetActive(false);
            rootGo.SetActive(true); // restart the pop-in animation
            portrait.sprite = Game.Portraits.Get(b.Index);
            nameText.text = b.Name;
            bool inYard = Game.Yard.Contains(b.Index);
            int per = GameBalance.TierBasePoints[(int)b.Tier];
            tierText.text = $"{GameBalance.TierLabel(b.Tier)} dog · {per} {(per == 1 ? "pt" : "pts")} per pet" +
                            (inYard ? "" : "\nThe park is full: add it from the Collection");
            Game.Fx.Confetti(70);
            Game.Audio.Play(Audio.Sfx.Unlock);
        }

        public void Tick()
        {
            if (!IsOpen) return;
            float t = Time.unscaledTime;
            portraitRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.4f) * 4f);
            portraitRt.localScale = Vector3.one * (1f + Mathf.Sin(t * 4.8f) * 0.02f);
        }
    }

    /// <summary>Sound toggle and progress reset.</summary>
    public sealed class SettingsPanel
    {
        readonly GameObject rootGo;
        readonly TextMeshProUGUI soundLabel, resetLabel;
        bool confirmReset;
        public bool IsOpen => rootGo.activeSelf;

        public SettingsPanel(RectTransform parent)
        {
            var dim = UiKit.Dimmer(parent, "Settings");
            rootGo = dim.gameObject;
            var card = UiKit.Panel(dim.transform, "Card", UiKit.Cream).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640, 560));
            card.gameObject.AddComponent<PopIn>();

            var title = UiKit.Text(card, "Title", "Settings", 56, UiKit.Ink);
            title.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(560, 70));

            var sound = UiKit.Button(card, "Sound", "", UiKit.Blue, ToggleSound, out soundLabel, 34);
            ((RectTransform)sound.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(440, 96));
            var reset = UiKit.Button(card, "Reset", "Reset progress", UiKit.Red, OnReset, out resetLabel, 32);
            ((RectTransform)reset.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(440, 96));
            var close = UiKit.Button(card, "Close", "Close", UiKit.Green, Close, 34);
            ((RectTransform)close.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 96));

            rootGo.SetActive(false);
        }

        public void Open()
        {
            confirmReset = false;
            resetLabel.text = "Reset progress";
            soundLabel.text = Game.Save.soundOn ? "Sound: On" : "Sound: Off";
            rootGo.SetActive(true);
        }

        public void Close() => rootGo.SetActive(false);

        void ToggleSound()
        {
            Game.Save.soundOn = !Game.Save.soundOn;
            Game.Audio.Enabled = Game.Save.soundOn;
            soundLabel.text = Game.Save.soundOn ? "Sound: On" : "Sound: Off";
            Game.Dirty = true;
        }

        void OnReset()
        {
            if (!confirmReset)
            {
                confirmReset = true;
                resetLabel.text = "Tap again to confirm";
                return;
            }
            Close();
            Object.FindAnyObjectByType<GameBootstrap>()?.ResetProgress();
        }
    }

    /// <summary>Raises a sibling's bottom edge while this object is active, and restores it when hidden.</summary>
    public sealed class ReserveSpaceWhileActive : MonoBehaviour
    {
        RectTransform target;
        float reserved, originalBottom;

        public void Init(RectTransform target, float reservedBottom)
        {
            this.target = target;
            reserved = reservedBottom;
            originalBottom = target.offsetMin.y;
            if (isActiveAndEnabled) OnEnable();
        }

        void OnEnable()
        {
            if (target != null) target.offsetMin = new Vector2(target.offsetMin.x, Mathf.Max(originalBottom, reserved));
        }

        void OnDisable()
        {
            if (target != null) target.offsetMin = new Vector2(target.offsetMin.x, originalBottom);
        }
    }
}
