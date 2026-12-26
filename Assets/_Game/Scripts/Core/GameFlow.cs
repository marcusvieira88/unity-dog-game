using PawfectPark.Data;
using PawfectPark.Dogs;
using PawfectPark.Systems;
using PawfectPark.Util;
using UnityEngine;

namespace PawfectPark.Core
{
    /// <summary>Glue between player actions and the systems: points, affection, unlocks.</summary>
    public sealed class GameFlow
    {
        public void Pet(DogController dog)
        {
            var breed = dog.Breed;
            int level = Game.Affection.Level(breed.Index);
            float combo = Game.Combo.Register();
            long pts = ScoreService.PetPoints(breed.Tier, level, combo, Game.Score.BoostMultiplier);
            Game.Score.Add(pts);

            dog.ReactToPet();
            Game.Fx.Hearts(dog.HeadWorldPosition, 3);
            Game.Fx.FloatingPoints(dog.HeadWorldPosition + Vector3.up * 0.4f, pts, false);
            Game.Audio.Play(Audio.Sfx.Pet, 0.9f + (combo - 1f) * 0.2f);

            AddAffection(dog, GameBalance.PetXp);
            AfterPointsChanged();
        }

        public bool TryTrick(DogController dog, TrickDefinition trick)
        {
            if (dog == null || dog.IsBusy) return false;
            var breed = dog.Breed;
            int level = Game.Affection.Level(breed.Index);
            if (!Game.Tricks.TryStart(breed.Index, trick, level)) return false;

            Game.Audio.Play(Audio.Sfx.Trick);
            dog.PerformTrick(trick.Id, () =>
            {
                long pts = ScoreService.TrickPoints(breed.Tier, Game.Affection.Level(breed.Index), trick, Game.Score.BoostMultiplier);
                Game.Score.Add(pts);
                Game.Fx.Sparkles(dog.HeadWorldPosition, 10, UI.UiKit.Gold);
                Game.Fx.FloatingPoints(dog.HeadWorldPosition + Vector3.up * 0.5f, pts, true);
                Game.Fx.Punch(0.08f);
                Game.Audio.Play(Audio.Sfx.Reward);
                AddAffection(dog, GameBalance.TrickXp);
                AfterPointsChanged();
            });
            GameEvents.RaiseTrickPerformed(dog, trick.Id);
            return true;
        }

        /// <summary>Flat points from outside the core loop (e.g. an ad reward).</summary>
        public void GrantPoints(long amount, string reason)
        {
            if (amount <= 0) return;
            Game.Score.Add(amount);
            var cam = Camera.main;
            var at = cam != null ? cam.transform.position + new Vector3(0, 1f, 10f) : Vector3.zero;
            Game.Fx.FloatingText(at, $"+{Fmt.Points(amount)}", UI.UiKit.Gold, 1.6f);
            Game.Ui?.Toast($"{reason}: +{Fmt.Points(amount)} points!");
            Game.Audio.Play(Audio.Sfx.Reward);
            AfterPointsChanged();
        }

        /// <summary>Two dogs finished playing together: both get a little affection and points.</summary>
        public void Playtime(DogController a, DogController b, string label)
        {
            if (a == null || b == null) return;
            long total = 0;
            foreach (var dog in new[] { a, b })
            {
                int level = Game.Affection.Level(dog.Breed.Index);
                total += ScoreService.PetPoints(dog.Breed.Tier, level, 1f, Game.Score.BoostMultiplier) * GameBalance.SocialPointsInPets;
            }
            Game.Score.Add(total);
            var mid = (a.HeadWorldPosition + b.HeadWorldPosition) * 0.5f;
            Game.Fx.Hearts(mid, 6);
            Game.Fx.FloatingText(mid + Vector3.up * 0.9f, label, UI.UiKit.Pink, 1.15f);
            Game.Fx.FloatingPoints(mid + Vector3.up * 0.3f, total, false);
            Game.Audio.Play(Audio.Sfx.Reward, 1.15f);
            AddAffection(a, GameBalance.SocialXp);
            AddAffection(b, GameBalance.SocialXp);
            AfterPointsChanged();
        }

        /// <summary>A dog brought the thrown ball back. Better fetchers earn more; a mid-air catch earns a bonus.</summary>
        public long Fetched(DogController dog, bool caught)
        {
            if (dog == null) return 0;
            var breed = dog.Breed;
            int stars = breed.Stars(SkillId.Fetching);
            long pts = ScoreService.PetPoints(breed.Tier, Game.Affection.Level(breed.Index), 1f, Game.Score.BoostMultiplier)
                       * (GameBalance.FetchPointsInPets + stars) * (caught ? 2 : 1);
            Game.Score.Add(pts);
            Game.Fx.FloatingText(dog.HeadWorldPosition + Vector3.up * 0.9f, caught ? "Great catch!" : $"Fetch! {Skills.StarText(stars)}", UI.UiKit.Gold, 1.05f);
            Game.Fx.FloatingPoints(dog.HeadWorldPosition + Vector3.up * 0.35f, pts, caught);
            Game.Fx.Hearts(dog.HeadWorldPosition, 3);
            Game.Audio.Play(Audio.Sfx.Reward, 1.1f);
            AddAffection(dog, GameBalance.FetchXp);
            AfterPointsChanged();
            return pts;
        }

        /// <summary>A mission finished: pay the team's reward (unlocking new friends) and give each dog affection.</summary>
        public long CompleteMission(MissionDefinition mission, System.Collections.Generic.IReadOnlyList<BreedDefinition> team)
        {
            bool firstTime = !Game.Missions.IsDone(mission.Id);
            long reward = Game.Missions.Complete(mission, team);
            foreach (var b in team) Game.Affection.AddXp(b.Index, GameBalance.MissionXp);
            Game.Score.Add(reward);
            Game.Fx.Confetti(90);
            Game.Audio.Play(Audio.Sfx.Unlock);
            Game.Ui?.Toast(firstTime
                ? $"Mission complete: {mission.Title}! +{Fmt.Points(reward)} points"
                : $"{mission.Title} again! +{Fmt.Points(reward)} points");
            Game.Dirty = true;
            AfterPointsChanged();
            return reward;
        }

        /// <summary>A dog copied a trick it saw another dog do.</summary>
        public void Copycat(DogController dog, TrickId trickId)
        {
            if (dog == null) return;
            var breed = dog.Breed;
            var trick = Tricks.Get(trickId);
            long pts = (long)System.Math.Max(1, System.Math.Round(
                ScoreService.TrickPoints(breed.Tier, Game.Affection.Level(breed.Index), trick, Game.Score.BoostMultiplier) * GameBalance.CopycatPointsShare));
            Game.Score.Add(pts);
            Game.Fx.FloatingText(dog.HeadWorldPosition + Vector3.up * 0.9f, "Copycat!", UI.UiKit.Pink, 1.1f);
            Game.Fx.FloatingPoints(dog.HeadWorldPosition + Vector3.up * 0.4f, pts, false);
            Game.Fx.Sparkles(dog.HeadWorldPosition, 6, UI.UiKit.Pink);
            AddAffection(dog, GameBalance.SocialXp);
            AfterPointsChanged();
        }

        public void GrantTreat(int xp)
        {
            var dog = Game.Yard.Selected;
            if (dog == null) return;
            AddAffection(dog, xp);
            Game.Fx.Hearts(dog.HeadWorldPosition, 8);
            Game.Ui?.Toast($"{dog.Breed.Name} loved the treat!");
            Game.Dirty = true;
        }

        void AddAffection(DogController dog, int xp)
        {
            int newLevel = Game.Affection.AddXp(dog.Breed.Index, xp);
            Game.Dirty = true;
            if (newLevel <= 0) return;

            GameEvents.RaiseAffectionLevelUp(dog.Breed, newLevel);
            Game.Fx.Sparkles(dog.HeadWorldPosition, 16, UI.UiKit.Pink);
            string msg = $"{dog.Breed.Name} reached affection Lv {newLevel}!";
            foreach (var t in Tricks.All)
                if (t.UnlockLevel == newLevel) msg += $" New trick: {t.Name}";
            Game.Ui?.Toast(msg);
            Game.Audio.Play(Audio.Sfx.LevelUp);
        }

        static bool IsLevelComplete(int level)
        {
            foreach (var b in BreedCatalog.InLevel(level))
                if (!Game.Unlocks.IsUnlocked(b.Index)) return false;
            return true;
        }

        void AfterPointsChanged()
        {
            Game.Dirty = true;
            var unlocked = Game.Unlocks.CollectNewUnlocks(Game.Score.Points);
            foreach (var breed in unlocked)
            {
                if (Game.Yard.Count < GameBalance.MaxYardDogs) Game.Yard.Add(breed.Index, true);
                GameEvents.RaiseBreedUnlocked(breed);
                if (IsLevelComplete(breed.Level))
                    Game.Ui?.Toast(breed.Level < GameBalance.LevelCount
                        ? $"Level {breed.Level} complete! Level {breed.Level + 1} friends are on their way."
                        : "Every level complete! All 50 friends are here.");

                Game.Save.unlocksSinceInterstitial++;
                if (Game.Save.unlocksSinceInterstitial >= GameBalance.InterstitialEveryNUnlocks)
                {
                    Game.Save.unlocksSinceInterstitial = 0;
                    GameEvents.RaiseInterstitialOpportunity();
                }
            }
        }
    }
}
