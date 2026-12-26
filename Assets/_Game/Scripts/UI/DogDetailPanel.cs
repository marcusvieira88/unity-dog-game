using System;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawfectPark.UI
{
    /// <summary>A dog's card from the collection: what it is like, every skill it is good at, and park in/out.</summary>
    public sealed class DogDetailPanel
    {
        readonly GameObject rootGo;
        readonly Image portrait;
        readonly TextMeshProUGUI nameText, infoText, parkLabel;
        readonly Button parkButton;
        readonly RectTransform skillList;
        BreedDefinition breed;

        public bool IsOpen => rootGo.activeSelf;
        /// <summary>Called after the dog joined or left the park.</summary>
        public Action Changed;

        public DogDetailPanel(RectTransform parent)
        {
            var dim = UiKit.Dimmer(parent, "DogDetail");
            rootGo = dim.gameObject;
            var card = UiKit.Panel(dim.transform, "Card", UiKit.Cream).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180, 860));
            card.gameObject.AddComponent<PopIn>();

            var glow = UiKit.Image(card, "Glow", UiKit.Gold.WithAlpha(0.25f), Art.ProceduralShapes.Circle);
            glow.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(250, -250), new Vector2(380, 380));
            portrait = UiKit.Image(card, "Portrait", Color.white, null);
            portrait.preserveAspect = true;
            portrait.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(250, -250), new Vector2(340, 340));

            nameText = UiKit.Text(card, "Name", "", 44, UiKit.Ink);
            nameText.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(250, -460), new Vector2(440, 56));
            nameText.enableAutoSizing = true; nameText.fontSizeMin = 26; nameText.fontSizeMax = 44;
            infoText = UiKit.Text(card, "Info", "", 25, UiKit.InkSoft, TextAlignmentOptions.Top, FontStyles.Normal);
            infoText.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(250, -522), new Vector2(440, 150));
            infoText.textWrappingMode = TextWrappingModes.Normal;
            infoText.lineSpacing = 8f;

            parkButton = UiKit.Button(card, "Park", "", UiKit.Green, TogglePark, out parkLabel, 30);
            ((RectTransform)parkButton.transform).Place(new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(250, 40), new Vector2(380, 92));

            var title = UiKit.Text(card, "SkillsTitle", "Skills", 36, UiKit.Orange, TextAlignmentOptions.Left);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(520, -34), new Vector2(400, 46));
            var close = UiKit.Button(card, "Close", "Close", UiKit.Orange, Close, 28);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(160, 66));

            var view = UiKit.Image(card, "Viewport", new Color(1, 1, 1, 0.001f)).rectTransform;
            view.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(510, 30), new Vector2(640, 720));
            view.GetComponent<Image>().raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            skillList = UiKit.Rect(view, "Content");
            skillList.anchorMin = new Vector2(0, 1); skillList.anchorMax = new Vector2(1, 1); skillList.pivot = new Vector2(0.5f, 1);
            skillList.sizeDelta = Vector2.zero;
            var l = skillList.gameObject.AddComponent<VerticalLayoutGroup>();
            l.spacing = 6; l.padding = new RectOffset(4, 4, 4, 12);
            l.childControlHeight = true; l.childControlWidth = true; l.childForceExpandHeight = false; l.childForceExpandWidth = true;
            skillList.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = skillList; scroll.viewport = view; scroll.horizontal = false;
            scroll.scrollSensitivity = 40f; scroll.movementType = ScrollRect.MovementType.Clamped;

            rootGo.SetActive(false);
        }

        public void Open(BreedDefinition b)
        {
            breed = b;
            rootGo.SetActive(true);
            portrait.sprite = Game.Portraits.Get(b.Index);
            nameText.text = b.Name;
            int per = GameBalance.TierBasePoints[(int)b.Tier];
            infoText.text = $"{GameBalance.TierLabel(b.Tier)} dog · {GroupLabel(b.Group)}\n" +
                            $"Smarts {Skills.StarText(b.Smarts)}\n" +
                            $"{per} {(per == 1 ? "pt" : "pts")} per pet · Affection Lv {Game.Affection.Level(b.Index)}";

            for (int i = skillList.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(skillList.GetChild(i).gameObject);
            var top = Skills.Top(b, Skills.Count);
            foreach (var s in top) BuildRow(b, s);
            RefreshPark();
        }

        void BuildRow(BreedDefinition b, SkillId s)
        {
            var info = Skills.Get(s);
            var row = UiKit.Panel(skillList, "Skill_" + s, Color.white, 1.2f, false);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 66;
            var name = UiKit.Text(row.transform, "Name", info.Name, 25, UiKit.Ink, TextAlignmentOptions.Left);
            name.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -6), new Vector2(380, 32));
            var desc = UiKit.Text(row.transform, "Desc", info.Description, 19, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            desc.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 6), new Vector2(590, 26));
            var stars = UiKit.Text(row.transform, "Stars", Skills.StarText(b.Stars(s)), 24, UiKit.Gold, TextAlignmentOptions.Right);
            stars.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -6), new Vector2(200, 32));
        }

        void RefreshPark()
        {
            bool inYard = Game.Yard.Contains(breed.Index);
            parkLabel.text = inYard ? "Send home" : "Bring to the park";
            parkButton.GetComponent<Image>().color = inYard ? UiKit.InkSoft : UiKit.Green;
        }

        void TogglePark()
        {
            int i = breed.Index;
            if (Game.Yard.Contains(i))
            {
                if (!Game.Yard.Remove(i)) { Game.Ui.Toast("Keep at least one dog in the park!"); return; }
            }
            else if (Game.Yard.Count >= GameBalance.MaxYardDogs)
            {
                Game.Ui.Toast("The park is full (4 dogs). Send one home first.");
                return;
            }
            else Game.Yard.Add(i, true);
            RefreshPark();
            Changed?.Invoke();
        }

        public void Close() => rootGo.SetActive(false);

        public static string GroupLabel(BreedGroup g)
        {
            switch (g)
            {
                case BreedGroup.ScentHound: return "Scent hound";
                case BreedGroup.Sighthound: return "Sighthound";
                default: return g.ToString();
            }
        }
    }
}
