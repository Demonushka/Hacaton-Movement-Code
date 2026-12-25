using UnityEngine;

public sealed class TrailGame : MonoBehaviour
{
    public AetherInput Controls { get; private set; }
    public AcademyShell Shell { get; private set; }
    public AcademyTrial ActiveTrial { get; private set; }
    public AetheriaAudio Audio { get; private set; }
    public const string MenuContext = "menu";
    public const string ArenaContext = "arena";
    public const string AgilityContext = "agility";
    private int mode;
    private int variant;
    private bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Object.FindAnyObjectByType<TrailGame>() == null)
            new GameObject("Aetheria").AddComponent<TrailGame>();
    }

    private void Start()
    {
        Application.targetFrameRate = 120;
        AetherTouch.Initialize();
        Controls = new AetherInput();
        Audio = AetheriaAudio.Ensure(Controls);
        Audio.PlayContext(MenuContext);
        Shell = gameObject.AddComponent<AcademyShell>();
        Shell.Build(Controls);
        Shell.OnPlay = OpenTrials;
        Shell.OnSettings = Shell.ShowSettings;
        Shell.OnMain = MainMenu;
        Shell.OnExit = Exit;
        Shell.OnStart = StartTrial;
        Shell.OnRetry = Retry;
        Shell.OnResultBack = selectedMode =>
        {
            StopTrial();
            Audio.PlayContext(MenuContext);
            Shell.ShowOptions(selectedMode);
        };
        Shell.OnPause = Pause;
        Shell.OnResume = Resume;
        MainMenu();
    }

    public void StartTrial(int trialMode, int trialVariant)
    {
        StopTrial();
        mode = trialMode;
        variant = trialVariant;
        Shell.SetResultTarget(trialMode, trialVariant);
        Controls.ResetGameplayDevices();
        Controls.SuppressGameplayForFrame();
        string[] names = { "Alchemy Rhythm", "Magic Arena", "Agility Trials" };
        RectTransform root = Shell.CreateTrialRoot(names[mode]);
        var host = new GameObject(names[mode] + " controller");
        host.transform.SetParent(transform, false);
        // Меню передаёт номер режима и варианта. Дальше у всех испытаний общий запуск.
        ActiveTrial = mode switch
        {
            0 => host.AddComponent<AlchemyRhythm>(),
            1 => host.AddComponent<MagicArena>(),
            _ => host.AddComponent<AgilityTrial>()
        };
        ActiveTrial.Initialize(root, Controls);
        ActiveTrial.Completed = result =>
        {
            paused = false;
            if (mode == 0)
            {
                Audio.EndSession();
                Audio.PlayContext(MenuContext);
            }
            Audio.PlaySfx(result.Success ? "complete" : "fail");
            Shell.NotifyTrialResult(mode, variant, result);
        };
        if (ActiveTrial is MagicArena arena) arena.Element = Shell.ArenaElement;
        ActiveTrial.Begin(variant);
        if (mode != 0) Audio.PlayContext(mode == 1 ? ArenaContext : AgilityContext);
        Shell.AddTrialNavigation(mode);
        Shell.AttachTouchControls(mode, 1);
    }

    private void StopTrial()
    {
        // Retry and menu navigation can bypass Resume while the music is paused.
        if (paused) Audio.SetPaused(false);
        paused = false;
        if (ActiveTrial != null)
        {
            ActiveTrial.Completed = null;
            ActiveTrial.End();
            ActiveTrial.gameObject.SetActive(false);
            Destroy(ActiveTrial.gameObject);
            ActiveTrial = null;
        }
        if (Controls != null) Controls.ResetGameplayDevices();
        if (Shell != null) Shell.RemoveTrialRoot();
    }

    public void MainMenu()
    {
        StopTrial();
        Audio.PlayContext(MenuContext);
        Shell.ShowMain();
    }

    public void OpenTrials()
    {
        StopTrial();
        Audio.PlayContext(MenuContext);
        Shell.ShowTrials();
    }

    private void Retry()
    {
        StartTrial(mode, variant);
    }

    public void Pause()
    {
        if (ActiveTrial == null || !ActiveTrial.Running || paused) return;
        paused = true;
        ActiveTrial.SetPaused(true);
        Audio.SetPaused(true);
        Shell.ShowPause();
    }

    public void Resume()
    {
        if (ActiveTrial == null || !paused) return;
        paused = false;
        Controls.SuppressGameplayForFrame();
        ActiveTrial.SetPaused(false);
        Audio.SetPaused(false);
        Shell.HidePause();
    }

    private void Update()
    {
        if (Controls == null || Controls.Rebinding || (!Controls.Pressed("Pause") && !Controls.Pressed("Pause", 1))) return;
        if (ActiveTrial != null && ActiveTrial.Running)
        {
            if (paused) Resume(); else Pause();
        }
        else if (Shell.CurrentPage != "Main menu" && !Shell.GoBack()) MainMenu();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused) return;
        Controls?.CancelRebind();
        Pause();
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) return;
        Controls?.CancelRebind();
        Pause();
    }

    private static void Exit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void OnDestroy()
    {
        if (ActiveTrial != null) ActiveTrial.End();
        if (Audio != null) Destroy(Audio.gameObject);
        Controls?.Dispose();
    }
}
