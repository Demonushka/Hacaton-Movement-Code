using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Three courtyards. Alchemy is the only open door until the potion is brewed.
/// Gestures: A = emg1, B = emg2. 1 impulse, 2 band 40–60%, 3 strong 70–90%.
/// </summary>
public sealed class TrailGame : MonoBehaviour
{
    enum Mode { Menu, Map, Settings, Help, Alchemy, Rope, Jumps, Vine, Spar, Parry, Duel, Victory }
    enum BeatKind { Band, Cue, Ramp, Vine }
    enum Body { Idle, Run, Jump, Reach, Fall, Brew, Cast }

    struct Beat
    {
        public BeatKind Kind;
        public bool ChannelB;
        public bool Strong;
        public float Ramp;
        public float Hold;
        public string Say;

        public static Beat Band(float hold, string say) => new Beat { Kind = BeatKind.Band, Hold = hold, Say = say };
        public static Beat Cue(bool channelB, bool strong, string say) => new Beat { Kind = BeatKind.Cue, ChannelB = channelB, Strong = strong, Say = say };
        public static Beat Rise(float ramp, float hold, string say) => new Beat { Kind = BeatKind.Ramp, Ramp = ramp, Hold = hold, Say = say };
        public static Beat Vine(string say) => new Beat { Kind = BeatKind.Vine, Ramp = 3.2f, Hold = 2.4f, Say = say };
    }

    sealed class Lesson
    {
        public string Title;
        public string Backdrop;
        public string Actor;
        public string Prop;
        public string Fx;
        public bool Mortal;
        public Beat[] Beats;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindAnyObjectByType<TrailGame>() != null) return;
        var go = new GameObject("Trail Game");
        go.AddComponent<TrailGame>();
    }

    const string UnlockKey = "tt_courtyards";

    readonly EmgRig rig = new EmgRig();
    readonly GestureSense sense = new GestureSense();

    CanvasScaler scaler;
    RectTransform safe;
    RectTransform controls;
    RectTransform stage;
    RectTransform picture;
    Image plate;
    RawImage backdrop;
    Image actor;
    Image actorGhost;
    Image prop;
    Image propB;
    Image fx;
    Image fxGhost;
    Image missPlate;
    Image rimTop;
    Image rimBottom;
    Image rimLeft;
    Image rimRight;
    Text title;
    Text prompt;
    Text feedback;
    Text status;
    Text channelReadout;
    Text pauseLabel;
    Slider sliderA;
    Slider sliderB;
    SliderDragRelay dragA;
    SliderDragRelay dragB;
    GameObject menuPage;
    GameObject mapPage;
    GameObject settingsPage;
    GameObject helpPage;
    GameObject victoryPage;
    Text agilityLock;
    Text fightLock;
    Text victoryBody;
    Text playLabel;
    Button leftHand;
    Button rightHand;

    Mode mode = Mode.Menu;
    Lesson lesson;
    int beat;
    int phase;
    float clock;
    float accum;
    float outside;
    float jerkTime;
    bool rampLive;
    bool paused;
    float feedbackLeft;
    float feedbackAge;
    bool feedbackBad;
    float edgeTime;
    float pageBlend;
    float hudBlend = 1f;
    float frameDt;
    float shownX;
    float shownFeet;
    float shownScale;
    bool standWarm;
    Mode standMode;
    float actorBlend = 1f;
    float fxBlend = 1f;
    bool gate;
    int hp = 5;
    int duel;
    int pad;
    float rope;
    float ropeShown;
    float vineSunk;
    bool shotLive;
    bool shotOut;
    float shotTime;
    Vector2 shotFrom;
    Vector2 shotTo;
    bool built;

    VideoPlayer player;
    RenderTexture rt;
    AspectRatioFitter fitter;
    string currentLoop;
    FrameReel brewReel;
    FrameReel jumpReel;
    FrameReel fallReel;
    FrameReel spellReel;
    FrameReel sparkReel;
    FrameReel shadowReel;
    Body body;
    bool tripped;

    bool Unlocked => true;

    void Awake()
    {
        rig.Load();
        rig.AllowKeys = SystemInfo.deviceType == DeviceType.Desktop;
        rig.Listen();
    }

    void OnDestroy() => rig.Dispose();

    void Start()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.05f, 0.04f, 1f);
        }
        Application.targetFrameRate = 60;
        PlayerPrefs.DeleteKey(UnlockKey);
        PlayerPrefs.DeleteKey("tt_clear");
        PlayerPrefs.Save();
        BuildUi();
        LoadReels();
        Show(Mode.Menu);
    }

    void Update()
    {
        if (!built) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        rig.AllowKeys = SystemInfo.deviceType == DeviceType.Desktop;
        if (dragA != null && dragA.Dragging) rig.DragCloseValue = Mathf.RoundToInt(sliderA.value);
        if (dragB != null && dragB.Dragging) rig.DragOpenValue = Mathf.RoundToInt(sliderB.value);
        rig.DragClose = dragA != null && dragA.Dragging;
        rig.DragOpen = dragB != null && dragB.Dragging;
        rig.Tick(dt);
        if (!paused && IsPlay(mode))
        {
            sense.Tick(rig.A, rig.B, dt);
            TickPlay(dt);
        }
        SyncBars();
        TickFeedback(dt);
        TickPages(dt);
        TickHud(dt);
        TickLoop();
        frameDt = dt;
        ApplyPose(dt);
        ApplyLayout();
        TickActorFade();
        TickShot(dt);
    }

    static bool IsPlay(Mode mode)
    {
        return mode == Mode.Alchemy || mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine
            || mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel;
    }

    void TickPlay(float dt)
    {
        if (mode == Mode.Rope) TickRope(dt);
        else if (mode == Mode.Vine) TickVine(dt);
        else TickLesson(dt);
        status.text = StatusLine();
    }

    void TickLesson(float dt)
    {
        if (lesson == null || beat >= lesson.Beats.Length) return;
        Beat step = lesson.Beats[beat];
        if (step.Kind == BeatKind.Cue) TickCue(step, dt);
        else if (step.Kind == BeatKind.Band) TickBand(step, dt, true);
        else if (step.Kind == BeatKind.Ramp) TickRamp(step, dt, false);
        else TickRamp(step, dt, true);
    }

    void TickCue(Beat step, float dt)
    {
        if (!gate)
        {
            if (!sense.Resting)
            {
                sense.Clear();
                prompt.text = "Сначала отпустите оба канала";
                return;
            }
            sense.Clear();
            gate = true;
            phase = 1;
            clock = 0f;
            if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
                LaunchIncoming();
            return;
        }
        if (phase == 1)
        {
            prompt.text = step.Say;
            clock += dt;
            if (SawEarly())
            {
                Miss("Рано");
                return;
            }
            if (clock >= 0.5f)
            {
                phase = 2;
                clock = 0f;
                sense.Clear();
            }
            return;
        }

        prompt.text = step.Say;
        if (phase == 3)
        {
            if (!shotLive) Pass("Чисто");
            return;
        }
        clock += dt;
        GestureKind mine = (step.ChannelB ? sense.B : sense.A).Consume();
        GestureKind other = (step.ChannelB ? sense.A : sense.B).Consume();
        if (other == GestureKind.Impulse || other == GestureKind.Strong || other == GestureKind.Pinned)
        {
            Miss("Не тот жест");
            return;
        }
        if (mine == GestureKind.Pinned)
        {
            Miss("Максимум — провал");
            return;
        }
        if (mine == GestureKind.TooLong)
        {
            Miss("Слишком долго");
            return;
        }
        if (mine == GestureKind.Impulse || mine == GestureKind.Strong)
        {
            bool strong = mine == GestureKind.Strong;
            if (strong != step.Strong) Miss(step.Strong ? "Слабо для этого знака" : "Слишком сильно");
            else if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
            {
                LaunchOutgoing();
                phase = 3;
                clock = 0f;
            }
            else Pass("Чисто");
            return;
        }
        if (clock >= 1.35f) Miss("Поздно");
    }

    bool SawEarly()
    {
        GestureKind a = sense.A.Consume();
        GestureKind b = sense.B.Consume();
        return a != GestureKind.None || b != GestureKind.None;
    }

    void LaunchIncoming()
    {
        if (actor == null || fx == null) return;
        float x, y, dir;
        HandPoint(out x, out y, out dir);
        var from = new Vector2(Mathf.Clamp01(x + dir * 0.52f), Mathf.Clamp01(y + 0.04f));
        var stop = new Vector2(Mathf.Clamp01(x - dir * 0.05f), Mathf.Clamp01(y));
        StartShot(false, from, stop);
    }

    void LaunchOutgoing()
    {
        if (actor == null || fx == null) return;
        float x, y, dir;
        HandPoint(out x, out y, out dir);
        var hand = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y));
        var away = new Vector2(Mathf.Clamp01(x + dir * 0.48f), Mathf.Clamp01(y + 0.035f));
        StartShot(true, hand, away);
    }

    void HandPoint(out float x, out float y, out float dir)
    {
        var a = actor.rectTransform;
        float pictureH = picture != null ? picture.rect.height : 900f;
        float pictureW = picture != null ? picture.rect.width : 500f;
        if (pictureH < 8f) pictureH = 900f;
        if (pictureW < 8f) pictureW = 500f;
        float cx = a.anchorMin.x;
        dir = cx < 0.5f ? 1f : -1f;
        float bodyH = a.sizeDelta.y / pictureH;
        float bodyW = a.sizeDelta.x / pictureW;
        x = cx + dir * bodyW * 0.46f;
        y = a.anchorMin.y + bodyH * 0.78f;
    }

    void StartShot(bool outward, Vector2 from, Vector2 to)
    {
        shotOut = outward;
        shotFrom = from;
        shotTo = to;
        shotTime = 0f;
        shotLive = true;
        fxBlend = 1f;
        FrameReel reel = FightReel();
        if (reel != null) reel.Restart();
        var frame = reel != null ? reel.Tick(0f) : null;
        if (frame != null)
        {
            fx.sprite = frame;
            fx.preserveAspect = true;
        }
        if (fxGhost != null) fxGhost.color = new Color(1f, 1f, 1f, 0f);
        fx.transform.SetAsLastSibling();
        PlaceShot(0f);
    }

    void EndShot()
    {
        shotLive = false;
        if (fx != null) fx.color = new Color(1f, 1f, 1f, 0f);
        if (fxGhost != null) fxGhost.color = new Color(1f, 1f, 1f, 0f);
    }

    void TickShot(float dt)
    {
        if (!shotLive || fx == null || paused) return;
        shotTime += dt;
        float span = shotOut ? 0.64f : 0.58f;
        float u = Mathf.Clamp01(shotTime / span);
        PlaceShot(u);
        FrameReel reel = FightReel();
        var frame = reel != null ? reel.Tick(dt) : null;
        float alpha = ShotAlpha(u);
        PresentFx(frame, alpha);
        if (u >= 1f) EndShot();
    }

    float ShotAlpha(float u)
    {
        if (shotOut)
        {
            float rise = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.16f)));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 1f, u));
            return rise * fade;
        }
        float approach = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.82f, u));
        float arrive = Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.18f)));
        return arrive * approach;
    }

    void PlaceShot(float u)
    {
        float e = shotOut ? 1f - (1f - u) * (1f - u) : Mathf.SmoothStep(0f, 1f, u);
        var p = Vector2.Lerp(shotFrom, shotTo, e);
        var rt = fx.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = p;
        rt.anchoredPosition = Vector2.zero;
        float pictureH = picture != null ? picture.rect.height : 900f;
        if (pictureH < 8f) pictureH = 900f;
        float full = pictureH * (mode == Mode.Spar ? 0.50f : 0.34f);
        float grow = shotOut ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.42f)) : Mathf.SmoothStep(0f, 1f, u);
        float h = Mathf.Lerp(shotOut ? full * 0.36f : full * 0.72f, full, grow);
        rt.sizeDelta = new Vector2(h, h);
        float alpha = ShotAlpha(u);
        fx.color = new Color(1f, 1f, 1f, alpha);
    }

    void PresentFx(Sprite frame, float alpha)
    {
        if (frame != null && fx.sprite != frame)
        {
            if (fxGhost != null && fx.sprite != null)
            {
                fxGhost.sprite = fx.sprite;
                fxGhost.preserveAspect = true;
                fxBlend = 0f;
            }
            fx.sprite = frame;
            fx.preserveAspect = true;
        }
        fxBlend = Mathf.MoveTowards(fxBlend, 1f, frameDt / 0.18f);
        float blend = Mathf.SmoothStep(0f, 1f, fxBlend);
        fx.color = new Color(1f, 1f, 1f, alpha * blend);
        if (fxGhost == null) return;
        CopyRect(fx.rectTransform, fxGhost.rectTransform);
        float ghost = fxGhost.sprite != null ? (1f - blend) : 0f;
        fxGhost.color = new Color(1f, 1f, 1f, alpha * ghost);
    }

    FrameReel FightReel()
    {
        if (mode == Mode.Duel) return shadowReel;
        if (mode == Mode.Parry) return spellReel;
        return sparkReel;
    }

    void TickBand(Beat step, float dt, bool failOnLeave)
    {
        prompt.text = step.Say + "\nПолоса 40–60%. Сейчас A " + Pct(sense.A.Value);
        if (sense.A.Value >= 0.90f)
        {
            Miss("Максимум — провал");
            return;
        }
        if (sense.A.InBand)
        {
            outside = 0f;
            accum += dt;
            if (accum >= step.Hold) Pass("Держите ровно");
            return;
        }
        if (accum > 0.12f && failOnLeave)
        {
            outside += dt;
            if (outside > 0.20f) Miss("Вышли из полосы");
        }
    }

    void TickRamp(Beat step, float dt, bool vine)
    {
        if (phase == 0)
        {
            float value = sense.A.Value;
            if (!rampLive)
            {
                prompt.text = step.Say + "\nНачните около 20%. Сейчас " + Pct(value);
                if (value > 0.34f)
                {
                    Miss("Рывок");
                    return;
                }
                if (value >= 0.14f && value <= 0.30f)
                {
                    rampLive = true;
                    clock = 0f;
                    jerkTime = 0f;
                }
                return;
            }
            if (sense.A.Delta > 0.16f)
            {
                Miss("Рывок");
                return;
            }
            float u = step.Ramp <= 0.01f ? 1f : Mathf.Clamp01(clock / step.Ramp);
            float expect = Mathf.Lerp(0.20f, 0.55f, u);
            prompt.text = step.Say + "\nВедите к " + Pct(expect) + ". Сейчас " + Pct(value);
            if (Mathf.Abs(value - expect) > 0.14f) jerkTime += dt;
            else jerkTime = Mathf.Max(0f, jerkTime - dt * 0.5f);
            if (jerkTime > 0.30f)
            {
                Miss("Рывок");
                return;
            }
            clock += dt;
            if (clock >= step.Ramp)
            {
                phase = 1;
                accum = 0f;
                outside = 0f;
                clock = 0f;
            }
            MoveVine(vine, 0f);
            return;
        }

        if (phase == 1)
        {
            prompt.text = vine
                ? "Лоза опускается. Держите A в 40–60%."
                : "Теперь держите A в 40–60%.";
            if (sense.A.Value >= 0.90f)
            {
                Miss("Максимум — провал");
                return;
            }
            if (!sense.A.InBand)
            {
                outside += dt;
                if (outside > 0.20f) Miss(vine ? "Упали с лозы" : "Вышли из полосы");
                return;
            }
            outside = 0f;
            accum += dt;
            MoveVine(vine, Mathf.Clamp01(accum / Mathf.Max(0.1f, step.Hold)));
            if (accum >= step.Hold)
            {
                if (!vine) Pass("Пламя ровное");
                else
                {
                    phase = 2;
                    clock = 0f;
                }
            }
            return;
        }

        prompt.text = "Отпустите сжатие — лоза бросит вверх";
        clock += dt;
        MoveVine(true, 1f);
        if (sense.A.Value >= 0.70f)
        {
            Miss("Не зажимайте");
            return;
        }
        if (sense.A.Value < 0.18f) Pass("Вверх");
        else if (clock > 1.5f) Miss("Поздно отпустили");
    }

    void MoveVine(bool vine, float sunk)
    {
        if (vine) vineSunk = Mathf.Clamp01(sunk);
    }

    void TickRope(float dt)
    {
        prompt.text = "Канат. Держите A в 40–60%, иначе падение.\nСейчас " + Pct(sense.A.Value);
        title.text = "Двор ловкости";
        if (phase == 1)
        {
            clock -= dt;
            if (clock <= 0f)
            {
                phase = 0;
                rope = 0f;
            }
            PlaceRope(0f);
            return;
        }
        if (sense.A.Value >= 0.90f || (rope > 0.2f && !sense.A.InBand))
        {
            outside += dt;
            if (sense.A.Value >= 0.90f || outside > 0.20f)
            {
                phase = 1;
                clock = 0.85f;
                Flash("Упали", true);
                return;
            }
        }
        else outside = 0f;

        if (sense.A.InBand) rope += dt;
        PlaceRope(Mathf.Clamp01(rope / 8f));
        if (rope >= 8f)
        {
            Flash("Канат пройден", false);
            BeginVine();
        }
    }

    void PlaceRope(float u)
    {
        ropeShown = Mathf.Clamp01(u);
    }

    void TickVine(float dt)
    {
        title.text = "Лоза";
        if (lesson == null)
        {
            lesson = new Lesson
            {
                Title = "Лоза",
                Beats = new[] { Beat.Vine("Схватите лозу. Плавно поднимите A с 20% до 55%.") }
            };
            beat = 0;
            BeginBeat();
        }
        TickLesson(dt);
    }

    void Miss(string why)
    {
        Flash(why, true);
        if (lesson != null && lesson.Mortal)
        {
            hp--;
            if (hp <= 0)
            {
                hp = 5;
                beat = 0;
                Flash(why + ". Удар прошёл, схватка сначала.", true);
            }
        }
        BeginBeat();
    }

    void Pass(string why)
    {
        Flash(why, false);
        beat++;
        if (lesson != null && beat >= lesson.Beats.Length)
        {
            AdvanceLesson();
            return;
        }
        BeginBeat();
    }

    void BeginBeat()
    {
        phase = 0;
        clock = 0f;
        accum = 0f;
        outside = 0f;
        jerkTime = 0f;
        rampLive = false;
        gate = false;
        sense.Clear();
        if (lesson == null) return;
        title.text = lesson.Title + "   " + Mathf.Min(beat + 1, lesson.Beats.Length) + "/" + lesson.Beats.Length;
        if (beat < lesson.Beats.Length) prompt.text = lesson.Beats[beat].Say;
        if (spellReel != null) spellReel.Restart();
        if (sparkReel != null) sparkReel.Restart();
        if (shadowReel != null) shadowReel.Restart();
        SetSprite(prop, lesson.Prop);
        SetSprite(propB, null);
        HideFx();
        ApplyStand();
    }

    void AdvanceLesson()
    {
        if (mode == Mode.Alchemy)
        {
            int index = AlchemyIndex();
            if (index + 1 < Alchemy().Length)
            {
                lesson = Alchemy()[index + 1];
                beat = 0;
                BeginBeat();
                return;
            }
            PlayerPrefs.SetInt(UnlockKey, 1);
            PlayerPrefs.Save();
            victoryBody.text = "Зелье готово.\nДвор ловкости и двор боя открыты.";
            Show(Mode.Victory);
            return;
        }
        if (mode == Mode.Vine)
        {
            victoryBody.text = "Лоза бросила вверх.\nДвор ловкости пройден.";
            Show(Mode.Victory);
            return;
        }
        if (mode == Mode.Spar)
        {
            StartParry();
            return;
        }
        if (mode == Mode.Parry)
        {
            duel = 0;
            StartDuel();
            return;
        }
        if (mode == Mode.Duel)
        {
            duel++;
            if (duel < 3) StartDuel();
            else
            {
                victoryBody.text = "Тень отступила.\nДвор боя пройден.";
                Show(Mode.Victory);
            }
        }
    }

    int AlchemyIndex()
    {
        var all = Alchemy();
        for (int i = 0; i < all.Length; i++)
            if (lesson != null && lesson.Title == all[i].Title) return i;
        return 0;
    }

    void Show(Mode next)
    {
        EndShot();
        standWarm = false;
        pageBlend = 0f;
        hudBlend = 0f;
        mode = next;
        paused = false;
        if (pauseLabel != null) pauseLabel.text = "Пауза";
        menuPage.SetActive(next == Mode.Menu);
        mapPage.SetActive(next == Mode.Map);
        settingsPage.SetActive(next == Mode.Settings);
        helpPage.SetActive(next == Mode.Help);
        victoryPage.SetActive(next == Mode.Victory);
        bool play = IsPlay(next);
        controls.gameObject.SetActive(play);
        if (stage != null) stage.gameObject.SetActive(play);
        title.gameObject.SetActive(play);
        prompt.gameObject.SetActive(play);
        if (next == Mode.Menu) RefreshMenu();
        if (next == Mode.Map) RefreshLocks();
        if (next == Mode.Map)
            HideLoop();
        else if (next == Mode.Alchemy)
            PlayLoop("alchemy");
        else if (next == Mode.Menu || next == Mode.Victory || next == Mode.Settings || next == Mode.Help)
            PlayLoop("hearth");
        else if (next == Mode.Rope || next == Mode.Jumps || next == Mode.Vine)
            PlayLoop("bridge");
        else
            PlayLoop("ruins");
        if (next == Mode.Map || !play)
        {
            PoseKey(next == Mode.Map || next == Mode.Menu ? null : "mage_1", true);
            SetSprite(prop, null);
            SetSprite(propB, null);
            HideFx();
        }
        ApplyStand();
        if (next == Mode.Settings) TintHand();
    }

    void StartAlchemy()
    {
        hp = 5;
        lesson = Alchemy()[0];
        beat = 0;
        Show(Mode.Alchemy);
        BeginBeat();
    }

    void StartAgility()
    {
        rope = 0f;
        outside = 0f;
        phase = 0;
        lesson = null;
        Show(Mode.Rope);
        title.text = "Двор ловкости";
        PoseKey("jump_1", true);
        SetSprite(prop, "rope");
        SetSprite(propB, null);
        HideFx();
        ropeShown = 0f;
        ApplyStand();
    }

    void BeginVine()
    {
        lesson = null;
        Show(Mode.Vine);
        vineSunk = 0f;
        SetSprite(prop, "rope_2");
        SetSprite(propB, null);
        PoseKey("fall_1", true);
        HideFx();
        ApplyStand();
    }

    void StartFight()
    {
        hp = 5;
        lesson = Spar();
        beat = 0;
        Show(Mode.Spar);
        BeginBeat();
    }

    void StartParry()
    {
        hp = 5;
        lesson = Parry();
        beat = 0;
        Show(Mode.Parry);
        BeginBeat();
    }

    void StartDuel()
    {
        hp = 5;
        lesson = Duel(duel);
        beat = 0;
        Show(Mode.Duel);
        BeginBeat();
    }

    string StatusLine()
    {
        string link = rig.Source + "  ·  " + rig.Link;
        if (lesson != null && lesson.Mortal) return "Жизнь " + hp + "/5    " + link;
        if (mode == Mode.Rope) return "Канат " + Mathf.RoundToInt(Mathf.Clamp01(rope / 8f) * 100f) + "%    " + link;
        if (mode == Mode.Jumps) return "Прыжок " + (pad + 1) + " из 4    " + link;
        return link;
    }

    void Flash(string word, bool bad)
    {
        feedbackBad = bad;
        feedback.text = word;
        feedbackAge = 0f;
        feedbackLeft = bad ? 1.5f : 1.35f;
        if (bad) edgeTime = 0.34f;
        if (missPlate != null)
            StretchZone(missPlate.rectTransform, bad ? 0.04f : 0.12f, bad ? 0.36f : 0.82f, bad ? 0.96f : 0.88f, bad ? 0.74f : 0.91f);
    }

    void TickFeedback(float dt)
    {
        if (edgeTime > 0f) edgeTime = Mathf.Max(0f, edgeTime - dt);
        float rim = edgeTime > 0f ? Mathf.SmoothStep(0f, 1f, edgeTime / 0.34f) : 0f;
        Color rimColor = new Color(1f, 0.28f, 0.12f, 0.72f * rim);
        if (rimTop != null) rimTop.color = rimColor;
        if (rimBottom != null) rimBottom.color = rimColor;
        if (rimLeft != null) rimLeft.color = rimColor;
        if (rimRight != null) rimRight.color = rimColor;
        if (feedback == null) return;
        if (feedbackLeft <= 0f)
        {
            feedback.text = "";
            if (missPlate != null) missPlate.color = new Color(0.14f, 0.03f, 0.02f, 0f);
            return;
        }
        feedbackAge += dt;
        feedbackLeft -= dt;
        float show;
        if (feedbackBad)
        {
            float inn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackAge / 0.12f));
            float outt = feedbackLeft < 0.28f ? Mathf.SmoothStep(0f, 1f, feedbackLeft / 0.28f) : 1f;
            show = inn * outt;
            if (missPlate != null) missPlate.color = new Color(0.16f, 0.03f, 0.025f, 0.96f * show);
            feedback.color = new Color(1f, 0.86f, 0.28f, show);
            feedback.rectTransform.localScale = Vector3.one * (104f / 128f);
        }
        else
        {
            float inn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackAge / 0.28f));
            float outt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackLeft / 0.6f));
            show = inn * outt;
            if (missPlate != null) missPlate.color = new Color(0.08f, 0.05f, 0.04f, 0.42f * show);
            feedback.color = new Color(0.93f, 0.78f, 0.45f, 0.88f * show);
            feedback.rectTransform.localScale = Vector3.one * (56f / 128f);
        }
        if (feedbackLeft <= 0f) feedback.text = "";
    }

    void TickPages(float dt)
    {
        pageBlend = Mathf.MoveTowards(pageBlend, 1f, dt / 0.38f);
        float u = Mathf.SmoothStep(0f, 1f, pageBlend);
        EasePage(menuPage, u);
        EasePage(mapPage, u);
        EasePage(settingsPage, u);
        EasePage(helpPage, u);
        EasePage(victoryPage, u);
    }

    static void EasePage(GameObject page, float u)
    {
        if (page == null || !page.activeSelf) return;
        var group = page.GetComponent<CanvasGroup>();
        if (group == null) group = page.AddComponent<CanvasGroup>();
        group.alpha = u;
        group.blocksRaycasts = u > 0.2f;
        if (page.transform.childCount > 0)
            page.transform.GetChild(0).localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, u);
    }

    void TickHud(float dt)
    {
        if (stage == null || !stage.gameObject.activeSelf) return;
        hudBlend = Mathf.MoveTowards(hudBlend, 1f, dt / 0.34f);
        float u = Mathf.SmoothStep(0f, 1f, hudBlend);
        var group = stage.GetComponent<CanvasGroup>();
        if (group == null) group = stage.gameObject.AddComponent<CanvasGroup>();
        group.alpha = u;
    }

    void HideFx()
    {
        shotLive = false;
        if (fx != null) fx.color = new Color(1f, 1f, 1f, 0f);
        if (fxGhost != null) fxGhost.color = new Color(1f, 1f, 1f, 0f);
    }

    static string Pct(float value) => Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";

    void TogglePause()
    {
        if (!IsPlay(mode)) return;
        paused = !paused;
        if (pauseLabel != null) pauseLabel.text = paused ? "Продолжить" : "Пауза";
        if (!paused) sense.Clear();
    }

    void RefreshLocks()
    {
        agilityLock.text = "Двор ловкости";
        fightLock.text = "Двор боя";
    }

    void RefreshMenu()
    {
        if (playLabel != null) playLabel.text = Unlocked ? "Продолжить" : "Играть";
    }

    void PlayOrContinue()
    {
        if (Unlocked) Show(Mode.Map);
        else StartAlchemy();
    }

    void HideLoop()
    {
        currentLoop = "";
        if (player != null) player.Stop();
        if (backdrop != null) backdrop.color = new Color(1f, 1f, 1f, 0f);
        if (plate != null) plate.color = new Color(0.15f, 0.09f, 0.06f, 1f);
    }

    void SetHand(bool right)
    {
        rig.RightHand = right;
        rig.Save();
        TintHand();
        OrderBars();
    }

    void TintHand()
    {
        Tint(leftHand, !rig.RightHand);
        Tint(rightHand, rig.RightHand);
    }

    static void Tint(Button button, bool on)
    {
        if (button == null) return;
        var image = button.GetComponent<Image>();
        var color = on ? new Color(0.55f, 0.34f, 0.16f, 1f) : UiKit.Soil;
        image.color = color;
        var colors = button.colors;
        colors.normalColor = color;
        button.colors = colors;
    }

    void OrderBars()
    {
        if (sliderA == null) return;
        if (rig.RightHand)
        {
            sliderB.transform.SetSiblingIndex(0);
            sliderA.transform.SetSiblingIndex(1);
        }
        else
        {
            sliderA.transform.SetSiblingIndex(0);
            sliderB.transform.SetSiblingIndex(1);
        }
    }

    void SyncBars()
    {
        if (sliderA == null) return;
        if (!dragA.Dragging) sliderA.SetValueWithoutNotify(rig.Close);
        if (!dragB.Dragging) sliderB.SetValueWithoutNotify(rig.Open);
        channelReadout.text = "A " + Pct(rig.A) + "    B " + Pct(rig.B);
        channelReadout.color = (rig.A >= 0.40f && rig.A <= 0.60f) ? UiKit.Gold : UiKit.Cream;
    }

    void ApplyLayout()
    {
        if (safe == null || scaler == null) return;
        float aspect = Screen.height <= 0 ? 1f : (float)Screen.width / Screen.height;
        scaler.matchWidthOrHeight = aspect > (1080f / 1920f) ? 1f : 0f;
        Rect area = Screen.safeArea;
        var canvas = scaler.GetComponent<Canvas>();
        Rect pixel = canvas.pixelRect;
        if (pixel.width < 1f || pixel.height < 1f) return;
        safe.anchorMin = new Vector2(area.xMin / pixel.width, area.yMin / pixel.height);
        safe.anchorMax = new Vector2(area.xMax / pixel.width, area.yMax / pixel.height);
        safe.offsetMin = Vector2.zero;
        safe.offsetMax = Vector2.zero;

        picture.anchorMin = Vector2.zero;
        picture.anchorMax = Vector2.one;
        stage.anchorMin = Vector2.zero;
        stage.anchorMax = Vector2.one;
        bool portrait = Screen.height >= Screen.width;
        if (portrait)
        {
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = new Vector2(1f, 0.30f);
        }
        else if (rig.RightHand)
        {
            controls.anchorMin = new Vector2(0.74f, 0f);
            controls.anchorMax = Vector2.one;
        }
        else
        {
            controls.anchorMin = Vector2.zero;
            controls.anchorMax = new Vector2(0.26f, 1f);
        }
        picture.offsetMin = Vector2.zero;
        picture.offsetMax = Vector2.zero;
        stage.offsetMin = Vector2.zero;
        stage.offsetMax = Vector2.zero;
        controls.offsetMin = Vector2.zero;
        controls.offsetMax = Vector2.zero;
        ApplyStand();
        if (mode == Mode.Map)
        {
            if (backdrop != null) backdrop.color = new Color(1f, 1f, 1f, 0f);
            return;
        }
        if (backdrop != null && player != null && player.clip != null && (player.isPlaying || player.frame > 0))
            backdrop.color = Color.white;
    }

    void ApplyStand()
    {
        if (picture == null || actor == null) return;
        if (mode == Mode.Map)
        {
            PoseKey(null, true);
            SetSprite(prop, null);
            SetSprite(propB, null);
            HideFx();
            return;
        }
        float pictureH = picture.rect.height;
        if (pictureH < 8f) pictureH = 900f;
        bool portrait = Screen.height >= Screen.width;
        float floor = portrait ? 0.33f : 0.08f;
        bool alchemy = mode == Mode.Alchemy;
        bool hearth = mode == Mode.Menu || mode == Mode.Settings || mode == Mode.Help
            || mode == Mode.Victory;
        bool bridge = mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine;
        float x;
        float feet;
        float scale;
        float person = portrait ? 0.504f : 0.588f;
        if (alchemy)
        {
            x = 0.30f;
            feet = floor;
            scale = person;
        }
        else if (hearth)
        {
            x = 0.16f;
            feet = floor;
            scale = person;
        }
        else if (bridge)
        {
            scale = person;
            feet = floor + (portrait ? 0.04f : 0.14f);
            if (mode == Mode.Rope)
            {
                x = Mathf.Lerp(0.18f, 0.70f, ropeShown);
                if (phase == 1) feet = floor;
            }
            else if (mode == Mode.Jumps)
            {
                x = 0.18f + pad * 0.12f;
                if (phase == 2) feet += 0.05f;
            }
            else
            {
                x = 0.62f;
                feet = Mathf.Lerp(feet, floor, vineSunk);
                if (phase >= 2) feet += 0.08f;
            }
        }
        else
        {
            x = 0.26f;
            feet = floor;
            scale = person;
        }
        if (Screen.width > Screen.height && !rig.RightHand) x = 1f - x;
        SmoothStand(ref x, ref feet, ref scale);
        float actorH = pictureH * scale;
        float actorW = alchemy ? actorH * 0.75f
            : (actor.sprite != null && actor.sprite.rect.height > 1f
                ? actorH * (actor.sprite.rect.width / actor.sprite.rect.height)
                : actorH * 0.72f);
        var actorRt = actor.rectTransform;
        actorRt.anchorMin = actorRt.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(feet));
        actorRt.pivot = new Vector2(0.5f, 0f);
        actorRt.anchoredPosition = Vector2.zero;
        actorRt.sizeDelta = new Vector2(actorW, actorH);
        actor.preserveAspect = !alchemy;
        float jumpX = 0.20f;
        float jumpBX = 0.58f;
        if (Screen.width > Screen.height && !rig.RightHand)
        {
            jumpX = 1f - jumpX;
            jumpBX = 1f - jumpBX;
        }
        float propX = mode == Mode.Vine ? x : (mode == Mode.Jumps ? jumpX : x - 0.08f);
        float propBX = mode == Mode.Jumps ? jumpBX : x + 0.16f;
        PlaceSceneProp(prop, propX, feet, pictureH, mode == Mode.Vine);
        PlaceSceneProp(propB, propBX, mode == Mode.Jumps ? feet + 0.06f : feet, pictureH, false);
        if (fx != null)
        {
            if (fx.sprite == null || fx.color.a < 0.01f)
                fx.color = new Color(1f, 1f, 1f, fx.sprite == null ? 0f : fx.color.a);
            if (alchemy)
            {
                var fxRt = fx.rectTransform;
                fxRt.anchorMin = fxRt.anchorMax = actorRt.anchorMin;
                fxRt.pivot = new Vector2(0.5f, 0f);
                fxRt.anchoredPosition = Vector2.zero;
                fxRt.sizeDelta = actorRt.sizeDelta;
                fx.preserveAspect = false;
            }
            else if (shotLive)
            {
            }
            else if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
            {
                if (!shotLive)
                {
                    fx.color = new Color(1f, 1f, 1f, 0f);
                    if (fxGhost != null) fxGhost.color = new Color(1f, 1f, 1f, 0f);
                }
            }
            else
                PlaceFeet(fx.rectTransform, Mathf.Clamp01(x + 0.10f), feet + scale * 0.32f, pictureH * scale * 0.42f);
        }
    }

    static void PlaceFeet(RectTransform rt, float x, float y, float height)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y));
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(height * 0.72f, height);
    }

    static void PlaceSceneProp(Image image, float x, float feet, float pictureH, bool hanging)
    {
        if (image == null) return;
        if (image.sprite == null)
        {
            image.color = new Color(1f, 1f, 1f, 0f);
            return;
        }
        var rt = image.rectTransform;
        float h = pictureH * (hanging ? 0.55f : 0.16f);
        rt.anchorMin = rt.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(hanging ? feet + 0.50f : feet));
        rt.pivot = new Vector2(0.5f, hanging ? 1f : 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(h * (hanging ? 0.45f : 1.6f), h);
    }

    void LoadReels()
    {
        brewReel = FrameReel.Load("brew_", 4, 3.2f, true);
        jumpReel = FrameReel.Load("jump_", 4, 5f, false);
        fallReel = FrameReel.Load("fall_", 2, 5f, true);
        spellReel = FrameReel.Load("spell_", 5, 6f, true);
        sparkReel = FrameReel.Load("fire_", 4, 7f, true);
        shadowReel = FrameReel.Load("shade_", 4, 7f, true);
    }

    void PlayLoop(string name)
    {
        if (plate != null) plate.color = PlateOf(name);
        if (fitter != null) fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        if (player == null || backdrop == null) return;
        if (currentLoop == name && player.isPlaying && player.frame > 0) return;
        var clip = Resources.Load<VideoClip>("Loops/" + name);
        backdrop.color = new Color(1f, 1f, 1f, 0f);
        if (clip == null)
        {
            currentLoop = name;
            return;
        }
        currentLoop = name;
        if (rt != null)
        {
            player.targetTexture = null;
            rt.Release();
            Destroy(rt);
        }
        int rw = Mathf.Max(16, (int)clip.width);
        int rh = Mathf.Max(16, (int)clip.height);
        rt = new RenderTexture(rw, rh, 0, RenderTextureFormat.ARGB32);
        rt.useMipMap = false;
        rt.autoGenerateMips = false;
        rt.filterMode = FilterMode.Bilinear;
        rt.Create();
        fitter.aspectRatio = clip.width / (float)Mathf.Max(1u, clip.height);
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        backdrop.texture = rt;
        player.Stop();
        player.clip = clip;
        player.targetTexture = rt;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.isLooping = true;
        player.playbackSpeed = 1f;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.waitForFirstFrame = false;
        player.prepareCompleted -= OnLoopPrepared;
        player.prepareCompleted += OnLoopPrepared;
        player.loopPointReached -= OnLoopPoint;
        player.loopPointReached += OnLoopPoint;
        player.Prepare();
    }

    void OnLoopPrepared(VideoPlayer source)
    {
        source.isLooping = true;
        source.playbackSpeed = 1f;
        source.Play();
        if (backdrop != null && mode != Mode.Map) backdrop.color = Color.white;
    }

    void OnLoopPoint(VideoPlayer source)
    {
        if (source == null || mode == Mode.Map) return;
        source.isLooping = true;
        source.time = 0d;
        source.Play();
    }

    void TickLoop()
    {
        if (mode == Mode.Map || player == null || player.clip == null || backdrop == null) return;
        player.isLooping = true;
        if (player.isPrepared && !player.isPlaying) player.Play();
        if (player.isPlaying || player.frame > 0) backdrop.color = Color.white;
    }

    static Color PlateOf(string name)
    {
        if (name == "bridge") return new Color(0.62f, 0.32f, 0.16f, 1f);
        if (name == "ruins") return new Color(0.34f, 0.32f, 0.30f, 1f);
        if (name == "alchemy") return new Color(0.55f, 0.40f, 0.26f, 1f);
        return new Color(0.45f, 0.18f, 0.09f, 1f);
    }

    void ApplyPose(float dt)
    {
        if (actor == null || mode == Mode.Map || mode == Mode.Menu)
        {
            if (mode == Mode.Menu) PoseKey(null, true);
            return;
        }
        if (mode == Mode.Alchemy)
        {
            var brew = brewReel != null ? brewReel.Tick(paused ? 0f : dt) : null;
            if (brew != null) PoseActor(brew, false);
            else PoseKey("brew_1", false);
            if (fx != null && !shotLive) fx.color = new Color(1f, 1f, 1f, 0f);
            return;
        }
        if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
        {
            PoseKey("mage_1", true);
            if (fx != null && !shotLive)
            {
                fx.color = new Color(1f, 1f, 1f, 0f);
                if (fxGhost != null) fxGhost.color = new Color(1f, 1f, 1f, 0f);
            }
            return;
        }

        var next = ChooseBody();
        if (next != body)
        {
            if (next == Body.Jump && jumpReel != null) jumpReel.Restart();
            if (next == Body.Fall && fallReel != null) fallReel.Restart();
            body = next;
        }
        if (paused) return;
        Sprite frame = null;
        if (body == Body.Jump && jumpReel != null) frame = jumpReel.Tick(dt);
        else if (body == Body.Fall && fallReel != null) frame = fallReel.Tick(dt);
        if (frame != null)
            PoseActor(frame, true);
        else if (body == Body.Idle)
            PoseKey(IdleKey(), true);
        if (fx != null) fx.color = new Color(1f, 1f, 1f, 0f);
    }

    Body ChooseBody()
    {
        if (mode == Mode.Rope) return phase == 1 ? Body.Fall : Body.Idle;
        if (mode == Mode.Jumps)
        {
            if (tripped) return Body.Fall;
            if (phase == 2 || phase == 3) return Body.Jump;
            return Body.Idle;
        }
        if (mode == Mode.Vine) return phase >= 2 ? Body.Jump : Body.Fall;
        if (mode == Mode.Alchemy) return Body.Brew;
        if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel) return Body.Cast;
        return Body.Idle;
    }

    string IdleKey()
    {
        if (mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine) return "jump_1";
        if (mode == Mode.Alchemy) return "brew_1";
        if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel) return "mage_1";
        return "mage_1";
    }

    void BuildUi()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent;
        scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0f;

        safe = UiKit.Stretch(canvasGo.transform, "Safe");
        plate = UiKit.Image(safe, "Plate", PlateOf("hearth"), false);
        UiKit.Stretch(plate.rectTransform);

        picture = UiKit.Stretch(safe, "Picture");
        picture.gameObject.AddComponent<RectMask2D>();
        backdrop = MakeRaw(picture, "Backdrop");
        UiKit.Stretch(backdrop.rectTransform);
        backdrop.color = new Color(1f, 1f, 1f, 0f);
        fitter = backdrop.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 1792f / 576f;
        player = backdrop.gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = true;
        player.playbackSpeed = 1f;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.waitForFirstFrame = false;

        propB = MakeSprite(picture, "PropB");
        prop = MakeSprite(picture, "Prop");
        actor = MakeSprite(picture, "Actor");
        actorGhost = MakeSprite(picture, "ActorGhost");
        fx = MakeSprite(picture, "Fx");
        fxGhost = MakeSprite(picture, "FxGhost");

        stage = UiKit.Stretch(safe, "Stage");
        var banner = UiKit.Image(stage, "Banner", new Color(0.08f, 0.05f, 0.04f, 0.78f));
        StretchZone(banner.rectTransform, 0.08f, 0.78f, 0.92f, 0.98f);
        title = UiKit.Label(banner.transform, "Три двора", 72, TextAnchor.UpperCenter, UiKit.Gold);
        StretchZone(title.rectTransform, 0.04f, 0.58f, 0.96f, 0.96f);
        prompt = UiKit.Label(banner.transform, "", 48, TextAnchor.UpperLeft, UiKit.Cream);
        StretchZone(prompt.rectTransform, 0.05f, 0.06f, 0.95f, 0.64f);
        missPlate = UiKit.Image(stage, "MissPlate", new Color(0.16f, 0.03f, 0.025f, 0f));
        StretchZone(missPlate.rectTransform, 0.04f, 0.38f, 0.96f, 0.76f);
        feedback = UiKit.Label(missPlate.transform, "", 72, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.28f, 0f));
        StretchZone(feedback.rectTransform, 0.04f, 0.1f, 0.96f, 0.9f);
        rimTop = EdgeRim(stage, 0f, 0.955f, 1f, 1f);
        rimBottom = EdgeRim(stage, 0f, 0f, 1f, 0.045f);
        rimLeft = EdgeRim(stage, 0f, 0f, 0.028f, 1f);
        rimRight = EdgeRim(stage, 0.972f, 0f, 1f, 1f);

        controls = UiKit.Stretch(safe, "Controls");
        var ink = UiKit.Image(controls, "Ink", new Color(0.08f, 0.05f, 0.04f, 0.88f), true);
        UiKit.Stretch(ink.rectTransform);
        var row = UiKit.Stretch(controls, "Bars");
        StretchZone(row, 0f, 0.34f, 1f, 1f);
        var bars = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        bars.spacing = 16;
        bars.padding = new RectOffset(16, 16, 12, 12);
        bars.childAlignment = TextAnchor.MiddleCenter;
        bars.childControlWidth = true;
        bars.childControlHeight = true;
        bars.childForceExpandWidth = true;
        bars.childForceExpandHeight = true;
        var barA = UiKit.VerticalBar(row, "A", UiKit.Gold);
        var barB = UiKit.VerticalBar(row, "B", UiKit.Blue);
        sliderA = barA.Slider;
        sliderB = barB.Slider;
        dragA = barA.Drag;
        dragB = barB.Drag;
        UiKit.Label(sliderA.transform, "A сжатие", 48, TextAnchor.UpperCenter, UiKit.Cream);
        UiKit.Label(sliderB.transform, "B раскрытие", 48, TextAnchor.UpperCenter, UiKit.Cream);
        SetMark(barA.Mark, 0.50f);
        SetMark(barB.Mark, 0.50f);

        channelReadout = UiKit.Label(controls, "", 48, TextAnchor.LowerCenter, UiKit.Cream);
        StretchZone(channelReadout.rectTransform, 0.05f, 0.24f, 0.95f, 0.34f);
        status = UiKit.Label(controls, "", 48, TextAnchor.LowerLeft, UiKit.Cream);
        StretchZone(status.rectTransform, 0.04f, 0.16f, 0.96f, 0.24f);

        var buttons = UiKit.Stretch(controls, "Buttons");
        var buttonRow = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
        buttonRow.spacing = 12;
        buttonRow.padding = new RectOffset(16, 16, 8, 16);
        buttonRow.childControlWidth = true;
        buttonRow.childControlHeight = true;
        buttonRow.childForceExpandWidth = true;
        buttonRow.childForceExpandHeight = true;
        StretchZone(buttons, 0f, 0f, 1f, 0.16f);
        var pause = UiKit.Button(buttons, "Пауза", TogglePause);
        pauseLabel = pause.GetComponentInChildren<Text>();
        UiKit.Button(buttons, "К дворам", () => Show(Mode.Map));

        menuPage = Page("Menu");
        DressMenu(menuPage);
        var menuGold = new Color(0.95f, 0.84f, 0.58f, 1f);
        var menuCream = new Color(0.97f, 0.92f, 0.82f, 0.94f);
        UiKit.Label(menuPage.transform, "—  ·  —", 48, TextAnchor.MiddleCenter, menuGold);
        UiKit.Label(menuPage.transform, "Три тропы", 80, TextAnchor.MiddleCenter, menuGold);
        UiKit.Label(menuPage.transform, "Одна здоровая рука и два канала протеза", 48, TextAnchor.MiddleCenter, menuCream);
        MenuRule(menuPage.transform);
        var play = UiKit.Button(menuPage.transform, "Играть", PlayOrContinue);
        playLabel = play.GetComponentInChildren<Text>();
        UiKit.Button(menuPage.transform, "Выбор двора", () => Show(Mode.Map));
        UiKit.Button(menuPage.transform, "Настройки", () => Show(Mode.Settings));
        UiKit.Button(menuPage.transform, "Как управлять", () => Show(Mode.Help));
        var menuButtons = menuPage.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < menuButtons.Length; i++) WarmMenuButton(menuButtons[i]);

        mapPage = Page("Map");
        var mapImage = mapPage.GetComponent<Image>();
        if (mapImage != null) mapImage.color = new Color(0.18f, 0.10f, 0.07f, 1f);
        UiKit.Label(mapPage.transform, "Выбор двора", 72, TextAnchor.MiddleCenter, UiKit.Gold);
        UiKit.Button(mapPage.transform, "Алхимический зал", StartAlchemy);
        var agility = UiKit.Button(mapPage.transform, "Двор ловкости", StartAgility);
        agilityLock = agility.GetComponentInChildren<Text>();
        var fight = UiKit.Button(mapPage.transform, "Двор боя", StartFight);
        fightLock = fight.GetComponentInChildren<Text>();
        UiKit.Button(mapPage.transform, "Назад", () => Show(Mode.Menu));

        settingsPage = Page("Settings");
        UiKit.Label(settingsPage.transform, "Здоровая рука", 72, TextAnchor.MiddleCenter, UiKit.Gold);
        UiKit.Label(settingsPage.transform, "Меню и ползунки переезжают к рабочей руке. Игрой по-прежнему командуют каналы A и B.", 48, TextAnchor.UpperLeft, UiKit.Cream);
        leftHand = UiKit.Button(settingsPage.transform, "Левая рука", () => SetHand(false));
        rightHand = UiKit.Button(settingsPage.transform, "Правая рука", () => SetHand(true));
        UiKit.Button(settingsPage.transform, "Назад", () => Show(Mode.Menu));

        helpPage = Page("Help");
        UiKit.Button(helpPage.transform, "Назад", () => Show(Mode.Menu));
        UiKit.Label(helpPage.transform, HelpCopy(), 48, TextAnchor.UpperLeft, UiKit.Cream);

        victoryPage = Page("Victory");
        victoryBody = UiKit.Label(victoryPage.transform, "", 52, TextAnchor.MiddleCenter, UiKit.Cream);
        victoryBody.GetComponent<LayoutElement>().minHeight = 160f;
        UiKit.Button(victoryPage.transform, "К дворам", () => Show(Mode.Map));

        OrderBars();
        built = true;
    }

    static string HelpCopy()
    {
        return "A — сжатие, канал emg1. B — раскрытие, канал emg2.\n\n" +
               "1 — короткий импульс: переступите порог и сразу отпустите. Долго держать нельзя.\n" +
               "2 — держите ровно 40–60%. Вышли из полосы или упёрлись в максимум — провал.\n" +
               "3 — сильно, примерно 70–90%. Максимум ломает жест.\n\n" +
               "Знаки: A1, A2, A3, B1, B3.\n\n" +
               "Сначала открыт алхимический зал. Зелье проходит все эти жесты и открывает два других двора.\n\n" +
               "На телефоне тяните ползунки. Рядом с игрой на компьютере EmgEmulator шлёт UDP на 127.0.0.1:5005.";
    }

    static void DressMenu(GameObject column)
    {
        var image = column.GetComponent<Image>();
        if (image != null) image.color = new Color(0.16f, 0.08f, 0.04f, 0.62f);
        var layout = column.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.spacing = 22f;
            layout.padding = new RectOffset(56, 56, 40, 48);
        }
        var outline = column.AddComponent<Outline>();
        outline.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.55f);
        outline.effectDistance = new Vector2(2.5f, -2.5f);
        var shadow = column.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.04f, 0.015f, 0.01f, 0.7f);
        shadow.effectDistance = new Vector2(0f, -8f);
    }

    static void MenuRule(Transform parent)
    {
        var rule = UiKit.Image(parent, "Rule", new Color(0.90f, 0.76f, 0.46f, 0.9f));
        var slot = rule.gameObject.AddComponent<LayoutElement>();
        slot.minHeight = 4f;
        slot.preferredHeight = 4f;
        slot.flexibleWidth = 1f;
    }

    static void WarmMenuButton(Button button)
    {
        var colors = button.colors;
        colors.normalColor = new Color(0.34f, 0.16f, 0.07f, 0.68f);
        colors.highlightedColor = new Color(0.56f, 0.32f, 0.13f, 0.78f);
        colors.pressedColor = new Color(0.22f, 0.10f, 0.04f, 0.84f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        var label = button.GetComponentInChildren<Text>();
        if (label != null) label.color = new Color(0.98f, 0.92f, 0.78f, 1f);
    }

    GameObject Page(string name)
    {
        var root = UiKit.Stretch(safe, name);
        var column = new GameObject("Column", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        column.transform.SetParent(root, false);
        var rt = column.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.56f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(760f, 0f);
        var image = column.GetComponent<Image>();
        image.sprite = UiKit.Panel;
        image.type = Image.Type.Simple;
        image.color = new Color(0.10f, 0.06f, 0.04f, 0.90f);
        image.raycastTarget = true;
        var layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 28f;
        layout.padding = new RectOffset(48, 48, 44, 44);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fit = column.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return column;
    }

    static RawImage MakeRaw(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        var raw = go.GetComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = new Color(1f, 1f, 1f, 0f);
        return raw;
    }

    static Image MakeSprite(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.color = new Color(1f, 1f, 1f, 0f);
        return image;
    }

    void SmoothStand(ref float x, ref float feet, ref float scale)
    {
        if (!standWarm || standMode != mode)
        {
            shownX = x;
            shownFeet = feet;
            shownScale = scale;
            standWarm = true;
            standMode = mode;
        }
        else
        {
            float k = 1f - Mathf.Exp(-Mathf.Max(frameDt, 0.0001f) * 7f);
            shownX = Mathf.Lerp(shownX, x, k);
            shownFeet = Mathf.Lerp(shownFeet, feet, k);
            shownScale = Mathf.Lerp(shownScale, scale, k);
        }
        x = shownX;
        feet = shownFeet;
        scale = shownScale;
    }

    void PoseKey(string key, bool aspect)
    {
        PoseActor(string.IsNullOrEmpty(key) ? null : Biggest(key), aspect);
    }

    void PoseActor(Sprite sprite, bool aspect)
    {
        if (actor == null) return;
        if (sprite == null)
        {
            actor.sprite = null;
            actor.color = new Color(1f, 1f, 1f, 0f);
            if (actorGhost != null) actorGhost.color = new Color(1f, 1f, 1f, 0f);
            return;
        }
        if (actor.sprite == sprite)
        {
            actor.preserveAspect = aspect;
            return;
        }
        if (actorGhost != null && actor.sprite != null)
        {
            actorGhost.sprite = actor.sprite;
            actorGhost.preserveAspect = actor.preserveAspect;
            actorBlend = 0f;
        }
        else
            actorBlend = 0f;
        actor.sprite = sprite;
        actor.preserveAspect = aspect;
    }

    void TickActorFade()
    {
        if (actor == null) return;
        actorBlend = Mathf.MoveTowards(actorBlend, 1f, frameDt / 0.26f);
        float u = Mathf.SmoothStep(0f, 1f, actorBlend);
        bool cover = actorGhost != null && actorGhost.sprite != null && actorGhost.sprite != actor.sprite && actor.sprite != null;
        if (actor.sprite != null)
            actor.color = new Color(1f, 1f, 1f, cover ? 1f : u);
        if (actorGhost == null) return;
        CopyRect(actor.rectTransform, actorGhost.rectTransform);
        actorGhost.color = new Color(1f, 1f, 1f, cover ? 1f - u : 0f);
    }

    static void CopyRect(RectTransform from, RectTransform to)
    {
        if (from == null || to == null) return;
        to.anchorMin = from.anchorMin;
        to.anchorMax = from.anchorMax;
        to.pivot = from.pivot;
        to.sizeDelta = from.sizeDelta;
        to.anchoredPosition = from.anchoredPosition;
    }

    static Image EdgeRim(Transform parent, float x0, float y0, float x1, float y1)
    {
        var image = UiKit.Image(parent, "Rim", new Color(1f, 0.28f, 0.12f, 0f));
        StretchZone(image.rectTransform, x0, y0, x1, y1);
        return image;
    }

    static void SetSprite(Image image, string key)
    {
        if (image == null) return;
        if (string.IsNullOrEmpty(key))
        {
            image.sprite = null;
            image.color = new Color(1f, 1f, 1f, 0f);
            return;
        }
        var sprite = Biggest(key);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = sprite == null ? new Color(1f, 1f, 1f, 0f) : Color.white;
    }

    static Sprite Biggest(string key)
    {
        var all = Resources.LoadAll<Sprite>("Art/" + key);
        Sprite best = null;
        float area = 0f;
        if (all != null)
        {
            for (int i = 0; i < all.Length; i++)
            {
                var sprite = all[i];
                if (sprite == null) continue;
                float next = sprite.rect.width * sprite.rect.height;
                if (next <= area) continue;
                area = next;
                best = sprite;
            }
        }
        if (best == null) best = Resources.Load<Sprite>("Art/" + key);
        if (best != null && best.texture != null)
        {
            best.texture.filterMode = FilterMode.Bilinear;
            best.texture.anisoLevel = 2;
        }
        return best;
    }

    static void StretchZone(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static void SetMark(RectTransform mark, float t)
    {
        mark.anchorMin = new Vector2(0f, t);
        mark.anchorMax = new Vector2(1f, t);
        mark.sizeDelta = new Vector2(8f, 6f);
        mark.anchoredPosition = Vector2.zero;
    }

    static Lesson[] Alchemy()
    {
        return new[]
        {
            new Lesson
            {
                Title = "Алхимия · помешать",
                Backdrop = "alchemy_workshop",
                Fx = "bubbles",
                Beats = new[] { Beat.Band(2f, "У стола помешивайте зелье. Держите сжатие A в полосе 40–60%.") }
            },
            new Lesson
            {
                Title = "Алхимия · влить",
                Backdrop = "alchemy_workshop",
                Fx = "sparks",
                Beats = new[] { Beat.Cue(false, false, "Короткий плеск A в окне знака. Долго держать нельзя — прольёте.") }
            },
            new Lesson
            {
                Title = "Алхимия · пламя",
                Backdrop = "alchemy_workshop",
                Fx = "dust",
                Beats = new[] { Beat.Rise(3.2f, 1.6f, "Поднимите огонь плавно: A с 20% до 55%, затем держите 40–60%. Рывок гасит пламя.") }
            },
            new Lesson
            {
                Title = "Алхимия · капля",
                Backdrop = "alchemy_workshop",
                Fx = "fire",
                Beats = new[] { Beat.Cue(false, false, "Капля в сосуд. Короткий импульс A1.") }
            },
            new Lesson
            {
                Title = "Алхимия · раскрыть",
                Backdrop = "alchemy_workshop",
                Fx = "frost",
                Beats = new[] { Beat.Cue(true, true, "Раскройте ладонь сильно, B3, около 70–90%. Максимум проливает зелье.") }
            },
            new Lesson
            {
                Title = "Алхимия · рецепт",
                Backdrop = "alchemy_workshop",
                Fx = "spell_1",
                Beats = new[]
                {
                    Beat.Cue(false, false, "Рецепт. Короткий A1 — щепотка."),
                    Beat.Cue(false, true, "Рецепт. Сильнее, A3 — жар."),
                    Beat.Cue(true, false, "Рецепт. Раскрытие B1."),
                    Beat.Cue(true, true, "Рецепт. Сильное B3. Максимум — провал.")
                }
            },
            new Lesson
            {
                Title = "Алхимия · варка",
                Backdrop = "alchemy_workshop",
                Fx = "cloud",
                Beats = new[]
                {
                    Beat.Cue(false, false, "Варка. Короткий A1."),
                    Beat.Cue(false, true, "Варка. Сильнее, A3."),
                    Beat.Band(2.5f, "Варка. Держите помешивание A2 две-три секунды."),
                    Beat.Cue(false, true, "Варка. Завершающий A3.")
                }
            }
        };
    }

    static Lesson Spar()
    {
        var beats = new Beat[8];
        for (int i = 0; i < beats.Length; i++)
        {
            bool block = i % 2 == 1;
            beats[i] = block
                ? Beat.Cue(true, true, "Искра. Блок B3.")
                : Beat.Cue(false, false, "Искра. Удар A1.");
        }
        return new Lesson
        {
            Title = "Искры",
            Backdrop = "corridor",
            Actor = "mage_2",
            Fx = "fire",
            Mortal = true,
            Beats = beats
        };
    }

    static Lesson Parry()
    {
        var pattern = new[]
        {
            Beat.Cue(false, false, "Оттолкни! A1."),
            Beat.Cue(false, true, "Оттолкни! A3."),
            Beat.Cue(true, false, "Оттолкни! B1."),
            Beat.Cue(true, true, "Оттолкни! B3. Не в максимум.")
        };
        var beats = new Beat[8];
        for (int i = 0; i < beats.Length; i++) beats[i] = pattern[i % 4];
        return new Lesson
        {
            Title = "Оттолкни",
            Backdrop = "star_hall",
            Actor = "mage_3",
            Fx = "spell_2",
            Mortal = true,
            Beats = beats
        };
    }

    static Lesson Duel(int index)
    {
        Beat[] beats;
        if (index == 0)
        {
            beats = new[]
            {
                Beat.Cue(false, false, "Тень 1. A1."),
                Beat.Cue(false, true, "Тень 1. A3."),
                Beat.Band(2.6f, "Тень 1. Защита A2."),
                Beat.Cue(false, true, "Тень 1. A3."),
                Beat.Cue(true, false, "Тень 1. B1."),
                Beat.Band(2.4f, "Тень 1. Снова A2."),
                Beat.Cue(true, true, "Тень 1. B3.")
            };
        }
        else if (index == 1)
        {
            beats = new[]
            {
                Beat.Cue(true, true, "Тень 2. B3."),
                Beat.Cue(false, false, "Тень 2. A1."),
                Beat.Cue(false, true, "Тень 2. A3."),
                Beat.Band(3f, "Тень 2. Держите A2."),
                Beat.Cue(false, false, "Тень 2. A1."),
                Beat.Cue(true, false, "Тень 2. B1."),
                Beat.Band(2.5f, "Тень 2. A2."),
                Beat.Cue(false, true, "Тень 2. A3.")
            };
        }
        else
        {
            beats = new[]
            {
                Beat.Cue(false, false, "Тень 3. A1."),
                Beat.Cue(true, false, "Тень 3. B1."),
                Beat.Cue(false, true, "Тень 3. A3."),
                Beat.Band(3f, "Тень 3. Защита A2."),
                Beat.Cue(true, true, "Тень 3. B3."),
                Beat.Cue(false, true, "Тень 3. A3."),
                Beat.Band(3f, "Тень 3. Ещё A2."),
                Beat.Cue(false, false, "Тень 3. A1."),
                Beat.Cue(true, true, "Тень 3. Последний B3.")
            };
        }
        return new Lesson
        {
            Title = "Теневая схватка " + (index + 1),
            Backdrop = index == 2 ? "library" : "star_hall",
            Actor = "mage_4",
            Prop = null,
            Fx = "shadow",
            Mortal = true,
            Beats = beats
        };
    }

    sealed class FrameReel
    {
        public Sprite[] Frames;
        public float Fps = 10f;
        public bool Loop = true;
        float time;

        public static FrameReel Load(string prefix, int count, float fps, bool loop)
        {
            var frames = new Sprite[count];
            int kept = 0;
            for (int i = 1; i <= count; i++)
            {
                var sprite = Biggest(prefix + i);
                if (sprite == null) continue;
                frames[kept++] = sprite;
            }
            if (kept != count) System.Array.Resize(ref frames, kept);
            return new FrameReel { Frames = frames, Fps = fps, Loop = loop };
        }

        public void Restart() => time = 0f;

        public Sprite Tick(float dt)
        {
            if (Frames == null || Frames.Length == 0) return null;
            time += dt;
            int index = (int)(time * Fps);
            if (Loop) index %= Frames.Length;
            else index = Mathf.Min(index, Frames.Length - 1);
            return Frames[index];
        }
    }
}
