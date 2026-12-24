using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AgilityTrial : AcademyTrial
{
    private static readonly Vector2[] JumpSoles =
    {
        new Vector2(0.4469f, 0.2578f),
        new Vector2(0.3975f, 0.2316f),
        new Vector2(0.4505f, 0.1858f),
        new Vector2(0.4753f, 0.2288f),
        new Vector2(0.4303f, 0.2706f),
        new Vector2(0.3825f, 0.2232f),
        new Vector2(0.3968f, 0.2333f),
        new Vector2(0.3581f, 0.2807f)
    };

    private static readonly Vector2[] FallSoles =
    {
        new Vector2(0.5576f, 0.255f),
        new Vector2(0.5407f, 0.2623f),
        new Vector2(0.641f, 0.2612f),
        new Vector2(0.6491f, 0.2768f),
        new Vector2(0.6504f, 0.2734f),
        new Vector2(0.6488f, 0.2751f)
    };

    private static readonly Vector2[] RunSoles =
    {
        new Vector2(0.3413f, 0.027f),
        new Vector2(0.16f, 0.0737f),
        new Vector2(0.4824f, 0.0647f),
        new Vector2(0.4809f, 0.0207f),
        new Vector2(0.388f, 0.056f),
        new Vector2(0.2563f, 0.0737f),
        new Vector2(0.5429f, 0.0629f),
        new Vector2(0.5088f, 0.0258f)
    };

    private static readonly Vector2[] IdleSoles =
    {
        new Vector2(0.4781f, 0.0373f),
        new Vector2(0.4547f, 0.0058f),
        new Vector2(0.4074f, 0.1116f),
        new Vector2(0.4865f, 0.0322f)
    };

    private static readonly float[] JumpHeights = { 0.5586f, 0.6205f, 0.7617f, 0.5843f, 0.5748f, 0.6122f, 0.5938f, 0.5502f };
    private static readonly float[] FallHeights = { 0.572f, 0.5586f, 0.5006f, 0.4587f, 0.4609f, 0.4576f };
    private static readonly float[] RunHeights = { 0.9473f, 0.8944f, 0.9056f, 0.9237f, 0.9058f, 0.8689f, 0.9207f, 0.9714f };
    private static readonly float[] IdleHeights = { 0.9234f, 0.9839f, 0.7735f, 0.9123f };

    public AgilityRun Run { get; private set; }
    private RectTransform view;
    private RectTransform picture;
    private Image actor;
    private Image progress;
    private TMP_Text statistics;
    private TMP_Text checkpoint;
    internal const string IntroKey = "aetheria_agility_intro_seen";
    private TMP_Text hint;
    private Button retry;
    private Sprite[] idleFrames;
    private Sprite[] runFrames;
    private float landing;
    private bool doubleLift;
    private Sprite[] jumpFrames;
    private Sprite[] fallFrames;

    public override void Initialize(RectTransform root, AetherInput input)
    {
        End();
        base.Initialize(root, input);
        idleFrames = LoadFrames("mage_", 4);
        runFrames = LoadFrames("run_", 8);
        jumpFrames = LoadFrames("jump_", 8);
        fallFrames = LoadFrames("fall_", 6);
    }

    public override void Begin(int variant)
    {
        End();
        if (Root == null || Input == null) return;
        base.SetPaused(false);
        int level = Mathf.Clamp(variant, 0, 9);
        BuildView(level);
        landing = 0;
        Run = new AgilityRun();
        bool showIntro = PlayerPrefs.GetInt(IntroKey, 0) == 0;
        string intro = "";
        if (showIntro)
            intro = AetherTouch.Active
                ? "Стрелки — бег. Нажмите прыжок дважды, чтобы прыгнуть в воздухе."
                : "Бег — " + Input.Binding("Move") + "   ·   Прыжок — " + Input.Binding("Jump") +
                  "   ·   Нажмите ещё раз в воздухе для двойного прыжка.";
        Run.Begin(picture, level, intro);
        Running = true;
        if (showIntro)
        {
            PlayerPrefs.SetInt(IntroKey, 1);
            PlayerPrefs.Save();
        }
        Draw();
    }

    private void BuildView(int level)
    {
        bool touch = AetherTouch.Active;
        view = AcademyUi.Rect(Root, "Agility trial", Vector2.zero, new Vector2(1600f, 900f));
        AcademyUi.Image(view, "Course header", new Vector2(0, 366), new Vector2(1600, 168), AcademyUi.Ink);
        AcademyUi.Image(view, "Course footer", new Vector2(0, -385), new Vector2(1600, 130), AcademyUi.Ink);
        AcademyUi.Text(view, (level + 1) + ". " + AgilityRun.CourseName(level), touch ? new Vector2(60f, 382f) : new Vector2(-260f, 382f), new Vector2(940f, 54f), 34, AcademyUi.Gold);
        progress = AcademyUi.Bar(view, new Vector2(0f, 332f), new Vector2(1480f, 12f), AcademyUi.Gold);
        statistics = AcademyUi.Text(view, "", new Vector2(-360f, 307f), new Vector2(760f, 40f), 23);
        checkpoint = AcademyUi.Text(view, "", new Vector2(400f, 307f), new Vector2(680f, 40f), 23, AcademyUi.Cyan);
        Image world = AcademyUi.Image(view, "Agility picture", new Vector2(0f, -20f), new Vector2(1480f, 600f), Color.white, AcademyUi.Illustration("academy_worlds", 1, 794, 1252, 459));
        picture = world.rectTransform;
        picture.gameObject.AddComponent<RectMask2D>();
        var border = picture.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(0.94f, 0.77f, 0.43f, 0.65f);
        border.effectDistance = new Vector2(2f, -2f);
        actor = AcademyUi.Image(picture, "Agility mage", Vector2.zero, new Vector2(100f, 150f), Color.white);
        actor.raycastTarget = false;
        var contour = actor.gameObject.AddComponent<Outline>();
        contour.effectColor = new Color(0.14f, 0.06f, 0.16f, 0.78f);
        contour.effectDistance = new Vector2(2, -2);
        actor.preserveAspect = false;
        retry = touch
            ? AcademyUi.Button(view, "К маяку", new Vector2(660f, 376f), new Vector2(250f, 84f), Retry)
            : AcademyUi.Button(view, "К маяку", new Vector2(630f, -359f), new Vector2(210f, 48f), Retry);
        hint = AcademyUi.Text(view, "", touch ? new Vector2(85, -382) : new Vector2(-130, -382),
            touch ? new Vector2(640, 104) : new Vector2(1200, 84), touch ? 25 : 26, AcademyUi.Gold);
    }

    private void Update()
    {
        if (!Running || Paused || Input == null || Input.Rebinding || Run == null) return;
        int jumps = Run.Jumps, collected = Run.Collected, beacons = Run.CheckpointsReached, falls = Run.Restarts;
        int previousDoubles = Run.DoubleJumps;
        bool airborne = !Run.Grounded;
        Run.Tick(Time.unscaledDeltaTime, Input.Vector("Move").x, Input.Pressed("Jump"), Input.Held("Jump"));
        bool landed = airborne && Run.Grounded && Run.Restarts == falls;
        if (Run.Grounded || Run.Restarts != falls) doubleLift = false;
        else if (Run.Jumps > jumps) doubleLift = Run.DoubleJumps > previousDoubles;
        landing = landed ? 1f : Mathf.Max(0f, landing - Time.unscaledDeltaTime * 7f);
        var audio = AetheriaAudio.Instance;
        if (audio != null)
        {
            if (landed) audio.PlaySfx("bump", 0.78f, 0.24f);
            if (Run.Jumps > jumps) audio.PlaySfx("jump", airborne ? 1.15f : 1f);
            if (Run.Collected > collected) audio.PlaySfx("crystal", 1f + (Run.Collected % 5) * 0.06f);
            if (Run.CheckpointsReached > beacons) audio.PlaySfx("checkpoint");
            if (Run.Restarts > falls) audio.PlaySfx("miss", 0.9f);
        }
        Draw();
        if (!Run.Cleared) return;
        retry.interactable = false;
        Finish(true, Run.Title, Run.Stats);
    }

    private void LateUpdate()
    {
        if (Run != null && picture != null) DrawWorld();
    }

    private void Draw()
    {
        AcademyUi.Fill(progress, Run.Progress);
        statistics.text = "Путь: " + Mathf.RoundToInt(Run.Progress * 100f) + "% · " + Run.Elapsed.ToString("0.0")
            + " с · прыжки: " + Run.Jumps + " · кристаллы: " + Run.Collected + "/" + Run.Total + " · возвраты: " + Run.Restarts;
        checkpoint.text = "Маяки: " + Run.CheckpointsReached + "/" + Run.CheckpointTotal
            + " · сохранён остров " + (Run.CheckpointPlatform + 1) + "/" + Run.PlatformCount;
        hint.text = Run.Hint;
    }

    private void DrawWorld()
    {
        Run.Layout(picture);
        Sprite[] frames;
        Vector2[] soles;
        float[] heights;
        switch (Run.Pose)
        {
            case 1: frames = jumpFrames; soles = JumpSoles; heights = JumpHeights; break;
            case 2: frames = fallFrames; soles = FallSoles; heights = FallHeights; break;
            case 3: frames = runFrames; soles = RunSoles; heights = RunHeights; break;
            default: frames = idleFrames; soles = IdleSoles; heights = IdleHeights; break;
        }
        if (frames == null || frames.Length == 0) return;
        int index = Mathf.Clamp(Mathf.FloorToInt(Run.PoseU * frames.Length), 0, frames.Length - 1);
        Sprite sprite = frames[index];
        actor.enabled = sprite != null;
        if (sprite == null) return;
        actor.sprite = sprite;
        RectTransform rect = actor.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(Run.ScreenX, Run.ScreenY);
        rect.pivot = soles[index];
        rect.anchoredPosition = Vector2.zero;
        float height = picture.rect.width / 16f * 1.65f / heights[index];
        rect.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
        // Animate around the soles so the contact point never drifts.
        float lift = Run.Rising ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(Run.AirTime / 0.24f)) : 0f;
        float apex = Run.Grounded ? 0f : Mathf.Clamp01(1f - Mathf.Abs(Run.VelocityY) / 2.4f);
        float stretch = lift * (doubleLift ? 0.12f : 0.065f) - apex * 0.04f - landing * 0.12f;
        float lean = Run.Grounded ? 0f : -Mathf.Clamp(Run.VelocityX, -6f, 6f) * (1f - apex);
        rect.localRotation = Quaternion.Euler(0, 0, lean + (doubleLift ? Run.Facing * lift * 12f : 0f));
        rect.localScale = new Vector3(Run.Facing * (1f - stretch * 0.72f), 1f + stretch, 1f);
        actor.transform.SetAsLastSibling();
    }

    private void Retry()
    {
        if (!Running || Paused || Run == null) return;
        Run.RestartAtCheckpoint();
        Draw();
    }

    public override void SetPaused(bool paused)
    {
        base.SetPaused(paused);
        if (retry != null) retry.interactable = Running && !paused;
    }

    public override void End()
    {
        base.End();
        base.SetPaused(false);
        Run?.Hide();
        Run = null;
        if (view != null)
        {
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
        }
        view = picture = null;
        actor = progress = null;
        statistics = checkpoint = hint = null;
        retry = null;
    }

    private void OnDestroy()
    {
        End();
    }

    private static Sprite[] LoadFrames(string prefix, int count)
    {
        Sprite[] result = new Sprite[count];
        for (int i = 0; i < count; i++) result[i] = AcademyUi.Sprite(prefix + (i + 1));
        return result;
    }
}
