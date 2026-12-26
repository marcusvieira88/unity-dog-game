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

        void AfterPointsChanged()
        {
            Game.Dirty = true;
            var unlocked = Game.Unlocks.CollectNewUnlocks(Game.Score.Points);
            foreach (var breed in unlocked)
            {
                if (Game.Yard.Count < GameBalance.MaxYardDogs) Game.Yard.Add(breed.Index, true);
                GameEvents.RaiseBreedUnlocked(breed);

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
