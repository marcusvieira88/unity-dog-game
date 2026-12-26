using PawfectPark.Art;
using PawfectPark.Audio;
using PawfectPark.Data;
using PawfectPark.Dogs;
using PawfectPark.Fx;
using PawfectPark.Integration;
using PawfectPark.Systems;
using PawfectPark.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace PawfectPark.Core
{
    /// <summary>
    /// Entry point. The Park scene only contains this component: everything else
    /// (camera, scenery, dogs, UI) is created here in code.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Tests set this to keep the player's real save untouched.</summary>
        public static string SavePathOverride;

        const float AutosaveInterval = 5f;
        float nextAutosave;
        Camera cam;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Game.Reset();
            GameEvents.Clear();
            GameIntegration.Clear();

            // ---- data + systems
            Game.SaveService = new SaveService(SavePathOverride ?? SaveService.DefaultPath);
            Game.Save = Game.SaveService.Load();
            Game.Score = new ScoreService(Game.Save, () => Time.time);
            Game.Combo = new ComboTracker(() => Time.time);
            Game.Affection = new AffectionService(Game.Save);
            Game.Unlocks = new UnlockService(Game.Save, BreedCatalog.UnlockOrder);
            Game.Tricks = new TrickService(() => Time.time);
            Game.Flow = new GameFlow();
            Game.Unlocks.CollectNewUnlocks(Game.Save.points); // catch up silently (e.g. after a balance change)
            Game.Missions = new MissionService(Game.Save, Game.Unlocks, BreedCatalog.All);

            // ---- world
            cam = SetupCamera();
            var light = new GameObject("GlobalLight2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = new Color(1f, 0.98f, 0.94f);
            light.intensity = 1f;
            light.transform.SetParent(transform, false);

            new GameObject("Park").AddComponent<ParkBackground>().Build();

            Game.Audio = gameObject.AddComponent<AudioService>();
            Game.Audio.Init();
            Game.Audio.Enabled = Game.Save.soundOn;

            Game.Fx = new GameObject("Fx").AddComponent<FxManager>();
            Game.Fx.Init(cam);

            Game.Portraits = new GameObject("Portraits").AddComponent<PortraitCache>();
            Game.Portraits.RenderAll();

            Game.Yard = new GameObject("Yard").AddComponent<YardManager>();
            Game.Yard.SpawnFromSave();

            Game.Ui = new GameObject("UI").AddComponent<UiRoot>();
            Game.Ui.Build();

            // ---- integration hooks for external SDKs
            GameIntegration.SetReady(new GameRewardSink(), Game.Ui);
            nextAutosave = Time.unscaledTime + AutosaveInterval;
        }

        Camera SetupCamera()
        {
            var c = Camera.main;
            if (c == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                c = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            c.orthographic = true;
            c.orthographicSize = 5.4f;
            c.transform.position = new Vector3(0, 0, -10);
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.55f, 0.8f, 0.95f);
            return c;
        }

        void Update()
        {
            Game.Score.Tick();
            HandlePointer();

            if (Game.Dirty && Time.unscaledTime >= nextAutosave)
            {
                SaveNow();
                nextAutosave = Time.unscaledTime + AutosaveInterval;
            }
        }

        void HandlePointer()
        {
            if (Game.Ui.IsModalOpen || MissionRunner.IsRunning) return;

            Vector2 screen;
            bool pressed = false;
            int pointerId = PointerInputModule.kMouseLeftId;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                screen = Touchscreen.current.primaryTouch.position.ReadValue();
                pointerId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                pressed = true;
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                screen = Mouse.current.position.ReadValue();
                pressed = true;
            }
            else return;

            if (!pressed) return;
            var es = EventSystem.current;
            if (es != null && (es.IsPointerOverGameObject() || es.IsPointerOverGameObject(pointerId))) return;

            Vector2 world = cam.ScreenToWorldPoint(screen);
            var dog = Game.Yard.DogAt(world);
            if (dog == null)
            {
                // a tap on the grass throws the ball
                if (world.y > YardManager.Bounds.yMin - 1.2f && world.y < YardManager.Bounds.yMax + 1.2f)
                    Game.Yard.Ball.Throw(world);
                return;
            }
            Game.Yard.Select(dog);
            Game.Flow.Pet(dog);
        }

        public void SaveNow()
        {
            Game.SaveService?.Save(Game.Save);
            Game.Dirty = false;
        }

        public void ResetProgress()
        {
            Game.SaveService.Delete();
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();

        // The hooks point at this scene's objects; withdraw them when the scene goes away.
        void OnDestroy() => GameIntegration.Clear();
    }
}
