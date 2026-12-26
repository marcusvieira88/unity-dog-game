using System;
using PawfectPark.Audio;
using PawfectPark.Data;
using PawfectPark.Dogs;
using PawfectPark.Fx;
using PawfectPark.Art;
using PawfectPark.Systems;
using PawfectPark.UI;

namespace PawfectPark.Core
{
    /// <summary>Very small service locator, filled in by <see cref="GameBootstrap"/>.</summary>
    public static class Game
    {
        public static SaveData Save;
        public static SaveService SaveService;
        public static ScoreService Score;
        public static ComboTracker Combo;
        public static AffectionService Affection;
        public static UnlockService Unlocks;
        public static MissionService Missions;
        public static TrickService Tricks;
        public static GameFlow Flow;
        public static YardManager Yard;
        public static FxManager Fx;
        public static AudioService Audio;
        public static PortraitCache Portraits;
        public static UiRoot Ui;
        public static bool Dirty;

        public static void Reset()
        {
            Save = null; SaveService = null; Score = null; Combo = null; Affection = null; Unlocks = null; Missions = null;
            Tricks = null; Flow = null; Yard = null; Fx = null; Audio = null; Portraits = null; Ui = null;
            Dirty = false;
        }
    }

    /// <summary>Game-wide events. Views and integrations listen; systems raise.</summary>
    public static class GameEvents
    {
        public static event Action<BreedDefinition> BreedUnlocked;
        public static event Action<BreedDefinition, int> AffectionLevelUp;
        public static event Action<DogController> SelectedDogChanged;
        public static event Action YardChanged;
        public static event Action<DogController, TrickId> TrickPerformed;
        public static event Action InterstitialOpportunity;

        public static void RaiseBreedUnlocked(BreedDefinition b) => BreedUnlocked?.Invoke(b);
        public static void RaiseAffectionLevelUp(BreedDefinition b, int level) => AffectionLevelUp?.Invoke(b, level);
        public static void RaiseSelectedDogChanged(DogController d) => SelectedDogChanged?.Invoke(d);
        public static void RaiseYardChanged() => YardChanged?.Invoke();
        public static void RaiseTrickPerformed(DogController d, TrickId t) => TrickPerformed?.Invoke(d, t);
        public static void RaiseInterstitialOpportunity() => InterstitialOpportunity?.Invoke();

        public static void Clear()
        {
            BreedUnlocked = null; AffectionLevelUp = null; SelectedDogChanged = null;
            YardChanged = null; TrickPerformed = null; InterstitialOpportunity = null;
        }
    }
}
