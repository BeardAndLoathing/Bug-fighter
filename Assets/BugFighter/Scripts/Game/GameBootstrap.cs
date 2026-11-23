using TMPro;
using UnityEngine;

namespace BugFighter
{
    /// <summary>
    /// Drop this on one empty GameObject. It builds the arena, camera, UI and fight manager at
    /// runtime from the roster asset, so there is no scene wiring to maintain.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>Fraction of the screen height used by the controls at the bottom.</summary>
        const float ControlSplit = 0.42f;

        RosterData roster;
        FightManager manager;
        HudView hud;
        ControlPad controls;
        MenuView menu;
        BugData playerBug;
        BugData cpuBug;

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Time.fixedDeltaTime = Fighter.SimDelta;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            UIFactory.EnsureEventSystem();
            Canvas canvas = UIFactory.CreateCanvas("GameCanvas", 0);

            roster = Resources.Load<RosterData>(RosterData.ResourcePath);
            if (roster == null || roster.bugs == null || roster.bugs.Length == 0)
            {
                UIFactory.Panel("ErrorBackdrop", canvas.transform, Color.black, 0f, 0f, 1f, 1f, false);
                UIFactory.Label("Error", canvas.transform,
                    "No roster found.\nIn the Unity menu bar choose\nBug Fighter > Setup Project\nthen press Play again.",
                    60f, Color.white, 0.08f, 0.3f, 0.92f, 0.7f, TextAlignmentOptions.Center);
                enabled = false;
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cam = cameraObject.AddComponent<Camera>();
            }
            FightCamera fightCamera = cam.GetComponent<FightCamera>();
            if (fightCamera == null) fightCamera = cam.gameObject.AddComponent<FightCamera>();
            fightCamera.Configure(ControlSplit, StageBuilder.SkyColor);

            StageBuilder.Build(transform);

            hud = new GameObject("Hud", typeof(RectTransform)).AddComponent<HudView>();
            hud.Build(canvas.transform);

            controls = new GameObject("ControlPad", typeof(RectTransform)).AddComponent<ControlPad>();
            controls.Build(canvas.transform, ControlSplit);

            menu = new GameObject("Menu", typeof(RectTransform)).AddComponent<MenuView>();
            menu.Build(canvas.transform, roster);
            menu.FightRequested = OnFightRequested;
            menu.RematchRequested = OnRematchRequested;
            menu.ChangeBugRequested = OnChangeBugRequested;

            manager = new GameObject("FightManager").AddComponent<FightManager>();
            manager.transform.SetParent(transform, false);
            manager.Initialize(hud, fightCamera);
            manager.MatchEnded += OnMatchEnded;

            menu.ShowSelect();
        }

        void OnFightRequested(BugData bug)
        {
            playerBug = bug;
            cpuBug = roster.bugs[Random.Range(0, roster.bugs.Length)];
            BeginMatch();
        }

        void OnRematchRequested()
        {
            BeginMatch();
        }

        void OnChangeBugRequested()
        {
            manager.StopMatch();
            menu.ShowSelect();
        }

        void BeginMatch()
        {
            menu.HideAll();
            manager.StartMatch(playerBug, cpuBug);
            controls.Bind(manager.Player);
        }

        void OnMatchEnded(bool playerWon)
        {
            menu.ShowResult(playerWon);
        }

        void OnDestroy()
        {
            if (manager != null) manager.MatchEnded -= OnMatchEnded;
        }
    }
}
