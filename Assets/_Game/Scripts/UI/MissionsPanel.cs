using System.Collections.Generic;
using PawfectPark.Core;
using PawfectPark.Data;
using PawfectPark.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawfectPark.UI
{
    /// <summary>
    /// The missions board: 12 missions in 4 levels on the left, and on the right the chosen mission with one slot per
    /// job. Tap a slot, pick a dog with the right skill (best first), or let "Best team" choose, then start it.
    /// </summary>
    public sealed class MissionsPanel
    {
        readonly GameObject rootGo;
        readonly RectTransform listContent, slotsRow, pickerContent;
        readonly TextMeshProUGUI titleText, storyText, rewardText, pickerLabel, startLabel, lockText;
        readonly Button startButton, bestButton;
        readonly GameObject detailGo;

        MissionDefinition selected;
        readonly BreedDefinition[] team = new BreedDefinition[3];
        int activeSlot;

        public bool IsOpen => rootGo.activeSelf;

        public MissionsPanel(RectTransform parent)
        {
            var dim = UiKit.Dimmer(parent, "Missions");
            rootGo = dim.gameObject;
            var panel = UiKit.Panel(dim.transform, "Panel", UiKit.Cream).rectTransform
                .Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640, 980));
            panel.gameObject.AddComponent<PopIn>();

            var title = UiKit.Text(panel, "Title", "Park missions", 52, UiKit.Ink, TextAlignmentOptions.Left);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -28), new Vector2(700, 64));
            var sub = UiKit.Text(panel, "Subtitle", "Pick a dog for every job. Dogs with more stars than needed earn bonus points.", 26, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
            sub.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -94), new Vector2(1200, 34));
            var close = UiKit.Button(panel, "Close", "Close", UiKit.Orange, Close, 30);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(180, 76));

            // ---- mission list (left)
            listContent = ScrollList(panel, "List", new Vector2(36, 36), new Vector2(600, 794), vertical: true);

            // ---- detail (right)
            var detail = UiKit.Panel(panel, "Detail", Color.white, 1.6f, false).rectTransform
                .Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(660, 36), new Vector2(944, 794));
            detailGo = detail.gameObject;
            titleText = UiKit.Text(detail, "MissionTitle", "", 42, UiKit.Ink, TextAlignmentOptions.Left);
            titleText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -22), new Vector2(600, 54));
            rewardText = UiKit.Text(detail, "Reward", "", 30, UiKit.Orange, TextAlignmentOptions.Right);
            rewardText.rectTransform.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(300, 40));
            storyText = UiKit.Text(detail, "Story", "", 25, UiKit.InkSoft, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            storyText.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -82), new Vector2(884, 70));
            storyText.textWrappingMode = TextWrappingModes.Normal;

            slotsRow = UiKit.Rect(detail, "Slots").Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -160), new Vector2(884, 270));

            pickerLabel = UiKit.Text(detail, "PickerLabel", "", 26, UiKit.Ink, TextAlignmentOptions.Left);
            pickerLabel.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -444), new Vector2(884, 34));
            pickerContent = ScrollList(detail, "Picker", new Vector2(20, 130), new Vector2(904, 196), vertical: false);

            bestButton = UiKit.Button(detail, "BestTeam", "Best team", UiKit.Blue, OnBestTeam, 30);
            ((RectTransform)bestButton.transform).Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 24), new Vector2(280, 88));
            startButton = UiKit.Button(detail, "Start", "Start mission", UiKit.Green, OnStart, out startLabel, 32);
            ((RectTransform)startButton.transform).Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 24), new Vector2(420, 88));

            lockText = UiKit.Text(detail, "Locked", "", 32, UiKit.InkSoft);
            lockText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(860, 200));
            lockText.textWrappingMode = TextWrappingModes.Normal;

            rootGo.SetActive(false);
        }

        static RectTransform ScrollList(Transform parent, string name, Vector2 pos, Vector2 size, bool vertical)
        {
            var view = UiKit.Image(parent, name, new Color(1, 1, 1, 0.001f)).rectTransform
                .Place(new Vector2(0, 0), new Vector2(0, 0), pos, size);
            view.GetComponent<Image>().raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Rect(view, "Content");
            if (vertical)
            {
                content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
                var l = content.gameObject.AddComponent<VerticalLayoutGroup>();
                l.spacing = 10; l.padding = new RectOffset(4, 4, 4, 16);
                l.childControlHeight = true; l.childControlWidth = true; l.childForceExpandHeight = false; l.childForceExpandWidth = true;
                content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            else
            {
                content.anchorMin = new Vector2(0, 0); content.anchorMax = new Vector2(0, 1); content.pivot = new Vector2(0, 0.5f);
                var l = content.gameObject.AddComponent<HorizontalLayoutGroup>();
                l.spacing = 12; l.padding = new RectOffset(10, 10, 6, 6);
                l.childControlHeight = true; l.childControlWidth = true; l.childForceExpandHeight = true; l.childForceExpandWidth = false;
                content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            content.sizeDelta = Vector2.zero;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = !vertical;
            scroll.vertical = vertical;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            rootGo.SetActive(true);
            // start on the first open mission that isn't done yet
            MissionDefinition first = null;
            foreach (var m in Missions.All)
                if (Game.Missions.IsOpen(m.Id) && !Game.Missions.IsDone(m.Id)) { first = m; break; }
            Select(first ?? Missions.All[0]);
        }

        public void Close() => rootGo.SetActive(false);

        public void RefreshIfOpen()
        {
            if (IsOpen) { RefreshList(); RefreshDetail(); }
        }

        void Select(MissionDefinition m)
        {
            selected = m;
            activeSlot = 0;
            var best = Game.Missions.IsOpen(m.Id) ? Game.Missions.BestTeam(m) : null;
            for (int i = 0; i < team.Length; i++) team[i] = best != null ? best[i] : null;
            RefreshList();
            RefreshDetail();
        }

        // ------------------------------------------------------------------ list

        void RefreshList()
        {
            Clear(listContent);
            for (int level = 1; level <= Missions.LevelCount; level++)
            {
                string reason = Game.Missions.LockReason(level);
                var header = UiKit.Text(listContent, "Level", reason == null ? $"Level {level}" : $"Level {level}  ·  {reason}", 28,
                    reason == null ? UiKit.Orange : UiKit.InkSoft, TextAlignmentOptions.Left, reason == null ? FontStyles.Bold : FontStyles.Normal);
                header.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

                foreach (var m in Missions.InLevel(level))
                {
                    bool open = reason == null, done = Game.Missions.IsDone(m.Id);
                    var row = UiKit.Panel(listContent, "Mission_" + m.Id, m == selected ? ColorUtil.Hex("#FFE7CF") : (open ? Color.white : UiKit.CreamDark), 1.4f, false);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 92;
                    var btn = row.gameObject.AddComponent<Button>();
                    var mission = m;
                    btn.onClick.AddListener(() => { Game.Audio?.Play(Audio.Sfx.Click); Select(mission); });
                    row.gameObject.AddComponent<PressScale>();

                    var name = UiKit.Text(row.transform, "Name", m.Title, 30, open ? UiKit.Ink : UiKit.InkSoft, TextAlignmentOptions.Left);
                    name.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -12), new Vector2(400, 38));
                    var skills = new List<string>();
                    foreach (var r in m.Roles) skills.Add(Skills.Name(r.Skill));
                    var line = UiKit.Text(row.transform, "Skills", string.Join(" · ", skills), 21, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
                    line.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(22, 10), new Vector2(400, 30));
                    string state = done ? "Done ✓" : open ? $"+{Fmt.Points(m.Reward)}" : "Locked";
                    var st = UiKit.Text(row.transform, "State", state, 26, done ? UiKit.Green : open ? UiKit.Orange : UiKit.InkSoft, TextAlignmentOptions.Right);
                    st.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(150, 40));
                }
            }
        }

        // ------------------------------------------------------------------ detail

        void RefreshDetail()
        {
            var m = selected;
            if (m == null) return;
            bool open = Game.Missions.IsOpen(m.Id), done = Game.Missions.IsDone(m.Id);
            titleText.text = m.Title;
            storyText.text = m.Story;
            Clear(slotsRow);
            Clear(pickerContent);

            lockText.gameObject.SetActive(!open);
            pickerLabel.gameObject.SetActive(open);
            pickerContent.parent.gameObject.SetActive(open);
            bestButton.gameObject.SetActive(open);
            startButton.gameObject.SetActive(open);

            for (int i = 0; i < m.Roles.Length; i++) BuildSlot(i, open);

            if (!open)
            {
                rewardText.text = $"+{Fmt.Points(m.Reward)} pts";
                lockText.text = $"Locked: {Game.Missions.LockReason(m.Level)}.\nKeep playing in the park to find new dogs!";
                return;
            }

            bool ready = Missions.TeamReady(m, team);
            long reward = ready ? Missions.RewardFor(m, team, done) : (done ? (long)(m.Reward * Missions.ReplayShare) : m.Reward);
            rewardText.text = (done ? "Replay " : "") + $"+{Fmt.Points(reward)} pts";
            startButton.interactable = ready;
            startLabel.text = ready ? $"Start  ·  +{Fmt.Points(reward)}" : "Pick a dog for every job";

            var role = m.Roles[activeSlot];
            pickerLabel.text = $"Choose a {role.Name.ToLowerInvariant()}: needs {Skills.Name(role.Skill)} {Skills.StarText(role.MinStars)}";
            var dogs = Game.Missions.UnlockedDogs();
            dogs.Sort((a, b) => b.Stars(role.Skill) != a.Stars(role.Skill) ? b.Stars(role.Skill).CompareTo(a.Stars(role.Skill)) : a.Index.CompareTo(b.Index));
            int shown = 0;
            foreach (var d in dogs)
            {
                if (shown >= 40) break;
                BuildChip(d, role);
                shown++;
            }
            if (dogs.Count == 0 || !Missions.Fits(dogs[0], role))
            {
                var none = UiKit.Text(pickerContent, "None", "No dog in your pack is good enough yet: keep playing to find one!", 24, UiKit.InkSoft, TextAlignmentOptions.Left, FontStyles.Normal);
                none.gameObject.AddComponent<LayoutElement>().preferredWidth = 700;
                none.transform.SetAsFirstSibling();
            }
        }

        void BuildSlot(int i, bool open)
        {
            var role = selected.Roles[i];
            var dog = team[i];
            bool active = open && i == activeSlot;
            var slot = UiKit.Panel(slotsRow, "Slot" + i, active ? ColorUtil.Hex("#FFE7CF") : UiKit.Cream, 1.4f, false).rectTransform
                .Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 300, 0), new Vector2(284, 270));
            if (open)
            {
                var btn = slot.gameObject.AddComponent<Button>();
                int idx = i;
                btn.onClick.AddListener(() => { Game.Audio?.Play(Audio.Sfx.Click); activeSlot = idx; RefreshDetail(); });
                slot.gameObject.AddComponent<PressScale>();
            }
            var name = UiKit.Text(slot, "Role", role.Name, 28, UiKit.Ink);
            name.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(270, 34));
            var need = UiKit.Text(slot, "Need", $"{Skills.Name(role.Skill)} {Skills.StarText(role.MinStars)}", 21, UiKit.Orange, TextAlignmentOptions.Center, FontStyles.Normal);
            need.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(270, 28));

            var portrait = UiKit.Image(slot, "Portrait", Color.white, null);
            portrait.preserveAspect = true;
            portrait.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(130, 120));
            var dogName = UiKit.Text(slot, "Dog", "", 22, UiKit.Ink);
            dogName.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(270, 30));
            dogName.enableAutoSizing = true; dogName.fontSizeMin = 15; dogName.fontSizeMax = 22;
            var stars = UiKit.Text(slot, "Stars", "", 22, UiKit.Gold);
            stars.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(270, 30));
            if (dog != null)
            {
                portrait.sprite = Game.Portraits.Get(dog.Index);
                dogName.text = dog.Name;
                stars.text = Skills.StarText(dog.Stars(role.Skill));
            }
            else
            {
                portrait.color = new Color(0.3f, 0.22f, 0.17f, 0.15f);
                portrait.sprite = Art.ProceduralShapes.Paw;
                dogName.text = open ? "Tap to choose" : "";
                dogName.color = UiKit.InkSoft;
            }
        }

        void BuildChip(BreedDefinition d, MissionRole role)
        {
            bool fits = Missions.Fits(d, role);
            int inTeam = System.Array.IndexOf(team, d);
            var chip = UiKit.Panel(pickerContent, "Dog_" + d.Name, inTeam == activeSlot ? ColorUtil.Hex("#E9F8EC") : fits ? Color.white : UiKit.CreamDark, 1.4f, false);
            chip.gameObject.AddComponent<LayoutElement>().preferredWidth = 160;
            var btn = chip.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => OnPick(d, role));
            chip.gameObject.AddComponent<PressScale>();
            var portrait = UiKit.Image(chip.transform, "Portrait", fits ? Color.white : new Color(1, 1, 1, 0.45f), Game.Portraits.Get(d.Index));
            portrait.preserveAspect = true;
            portrait.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(110, 100));
            var name = UiKit.Text(chip.transform, "Name", d.Name, 19, fits ? UiKit.Ink : UiKit.InkSoft);
            name.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(150, 28));
            name.enableAutoSizing = true; name.fontSizeMin = 13; name.fontSizeMax = 19;
            var stars = UiKit.Text(chip.transform, "Stars", Skills.StarText(d.Stars(role.Skill)), 20, fits ? UiKit.Gold : UiKit.Disabled);
            stars.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(150, 28));
            if (inTeam >= 0 && inTeam != activeSlot)
            {
                var tag = UiKit.Text(chip.transform, "Tag", selected.Roles[inTeam].Name, 17, Color.white);
                var bg = UiKit.Image(chip.transform, "TagBg", UiKit.Blue, UiKit.Rounded, true, 3f);
                bg.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(120, 26));
                tag.transform.SetParent(bg.transform, false);
                tag.rectTransform.Stretch();
            }
        }

        // ------------------------------------------------------------------ actions

        void OnPick(BreedDefinition d, MissionRole role)
        {
            if (!Missions.Fits(d, role))
            {
                Game.Ui.Toast($"{d.Name} has {Skills.Name(role.Skill)} {Skills.StarText(d.Stars(role.Skill))}: this job needs {Skills.StarText(role.MinStars)}.");
                return;
            }
            Game.Audio?.Play(Audio.Sfx.Click);
            int already = System.Array.IndexOf(team, d);
            if (already >= 0) team[already] = null;   // a dog can only do one job: it moves over
            team[activeSlot] = d;
            // jump to the next empty job
            for (int k = 1; k <= team.Length; k++)
            {
                int next = (activeSlot + k) % team.Length;
                if (team[next] == null) { activeSlot = next; break; }
            }
            RefreshDetail();
        }

        void OnBestTeam()
        {
            var best = Game.Missions.BestTeam(selected);
            if (best == null)
            {
                Game.Ui.Toast("Your pack can't do this one yet. Keep playing to find dogs with the right skills!");
                return;
            }
            for (int i = 0; i < team.Length; i++) team[i] = best[i];
            RefreshDetail();
        }

        void OnStart()
        {
            if (!Missions.TeamReady(selected, team)) return;
            var m = selected;
            var chosen = new List<BreedDefinition>(team);
            Close();
            Game.Yard.Missions.Play(m, chosen);
        }
    }
}
