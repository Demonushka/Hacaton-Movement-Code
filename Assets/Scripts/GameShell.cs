using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class GameShell : MonoBehaviour
{
    public Action OnPlay;
    public Action OnSettings;
    public Action OnExit;
    public Action OnMain;
    public Action OnRetry;
    public Action OnPause;
    public Action OnResume;
    public Action<int, int> OnStart;
    public string CurrentPage { get; private set; }
    private RectTransform canvasRoot;
    private RectTransform page;
    private RectTransform trialRoot;
    private RectTransform pauseRoot;
    private AetherInput input;
    private TMP_Text title;
    private readonly string[] modes = { "Alchemy Rhythm", "Magic Arena", "Agility Trials" };
    private readonly string[] descriptions =
    {
        "Сотворите зелье под музыку: ловите руны, удерживайте ноты и собирайте идеальные комбо.",
        "Овладейте огнём, льдом и арканой. Комбинируйте заклинания, отражайте атаки и побеждайте соперника.",
        "Пройдите парящие острова академии: двойной прыжок, магические кристаллы, ловушки и контрольные точки."
    };

    public void Build(AetherInput controls)
    {
        input = controls;
        var canvasObject = new GameObject("Aetheria UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        canvasRoot = canvasObject.GetComponent<RectTransform>();
        var background = UiKit.Image(canvasRoot, "Night sky", AcademyUi.Ink);
        UiKit.Stretch(background.rectTransform);
        AcademyUi.Background(canvasRoot, "courtyard", 0.52f);
        if (EventSystem.current == null)
        {
            var events = new GameObject("Academy input events", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }

    private RectTransform Page(string name)
    {
        ClearPage();
        CurrentPage = name;
        page = AcademyUi.Rect(canvasRoot, name, Vector2.zero, new Vector2(1600, 900));
        return page;
    }

    private void ClearPage()
    {
        if (page == null) return;
        page.gameObject.SetActive(false);
        Destroy(page.gameObject);
        page = null;
        title = null;
    }

    private void Select(Selectable selectable)
    {
        if (EventSystem.current == null || selectable == null) return;
        if (EventSystem.current.currentSelectedGameObject != selectable.gameObject && AetheriaAudio.Instance != null)
            AetheriaAudio.Instance.PlaySfx("hover", 1f, 0.5f);
        EventSystem.current.SetSelectedGameObject(selectable.gameObject);
    }

    public void ShowMain()
    {
        HidePause();
        var root = Page("Main menu");
        AcademyUi.Image(root, "Academy seal", new Vector2(0, 225), new Vector2(490, 490), new Color(0.27f, 0.16f, 0.5f, 0.55f), UiKit.Circle);
        title = AcademyUi.Text(root, "AETHERIA", new Vector2(0, 275), new Vector2(1200, 100), 94, AcademyUi.Gold);
        AcademyUi.Text(root, "АКАДЕМИЯ ТРЁХ ИСПЫТАНИЙ", new Vector2(0, 178), new Vector2(1100, 55), 28);
        AcademyUi.Text(root, "Ритм. Магия. Ловкость.\nОдна академия — три пути к мастерству.", new Vector2(0, 55), new Vector2(900, 95), 27);
        var play = AcademyUi.Button(root, "Play — Играть", new Vector2(0, -90), new Vector2(390, 75), () => OnPlay?.Invoke());
        AcademyUi.Button(root, "Settings — Настройки", new Vector2(0, -185), new Vector2(390, 75), () => OnSettings?.Invoke());
        AcademyUi.Button(root, "Exit — Выход", new Vector2(0, -280), new Vector2(390, 75), () => OnExit?.Invoke());
        AcademyUi.Text(root, "Клавиатура и мышь  /  Геймпад     ·     Esc — пауза", new Vector2(0, -412), new Vector2(1200, 45), 22);
        Select(play);
    }

    public void ShowTrials()
    {
        var root = Page("Trial selection");
        AcademyUi.Text(root, "ВЫБЕРИТЕ ИСПЫТАНИЕ", new Vector2(0, 350), new Vector2(1300, 70), 49, AcademyUi.Gold);
        string[] art = { "alchemy_workshop", "star_hall", "agility_canyon" };
        Color[] colors = { AcademyUi.Violet, new Color(1, 0.42f, 0.22f), AcademyUi.Cyan };
        Button first = null;
        for (int i = 0; i < 3; i++)
        {
            int mode = i;
            float x = (i - 1) * 490;
            var card = AcademyUi.Rect(root, modes[i], new Vector2(x, -15), new Vector2(450, 600));
            AcademyUi.Image(card, "Card", Vector2.zero, new Vector2(450, 600), AcademyUi.Ink);
            AcademyUi.Image(card, "Illustration", new Vector2(0, 142), new Vector2(420, 260), Color.white, AcademyUi.Sprite(art[i]));
            AcademyUi.Image(card, "Accent", new Vector2(0, 2), new Vector2(418, 3), colors[i]);
            AcademyUi.Text(card, modes[i], new Vector2(0, -47), new Vector2(425, 70), 33, colors[i]);
            AcademyUi.Text(card, descriptions[i], new Vector2(0, -144), new Vector2(390, 135), 24);
            var start = AcademyUi.Button(card, "Выбрать", new Vector2(0, -252), new Vector2(380, 64), () => ShowOptions(mode));
            if (first == null) first = start;
        }
        AcademyUi.Button(root, "В главное меню", new Vector2(0, -380), new Vector2(360, 60), () => OnMain?.Invoke());
        Select(first);
    }

    public void ShowOptions(int mode, int trackPage = 0, int difficultyPage = 0)
    {
        var root = Page(modes[mode] + " options");
        AcademyUi.Text(root, modes[mode], new Vector2(0, 350), new Vector2(1300, 70), 54, AcademyUi.Gold);
        Button first = null;
        if (mode == 0)
        {
            var tracks = Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
            Array.Sort(tracks, (a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.PreferenceId, b.PreferenceId));
            var difficulties = Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
            Array.Sort(difficulties, (a, b) => a.Index.CompareTo(b.Index));
            AcademyUi.Text(root, "ЛКМ / ПКМ, " + input.Binding("RhythmLeft") + " / " + input.Binding("RhythmRight") + " или LB / RB.\nНажимайте при совпадении руны с кругом; длинную ноту удерживайте до конца.", new Vector2(0, 250), new Vector2(1300, 90), 25);
            for (int t = 0; t < 3 && trackPage * 3 + t < tracks.Length; t++)
            {
                int trackIndex = trackPage * 3 + t;
                float x = (t - 1) * 490;
                AcademyUi.Image(root, "Potion", new Vector2(x, 92), new Vector2(100, 140), Color.white, AcademyUi.Sprite("potion_" + (tracks[trackIndex].Order % 10 + 1)));
                AcademyUi.Text(root, tracks[trackIndex].Title, new Vector2(x, -10), new Vector2(440, 55), 30, AcademyUi.Violet);
                for (int d = 0; d < 3 && difficultyPage * 3 + d < difficulties.Length; d++)
                {
                    int difficultyIndex = difficultyPage * 3 + d;
                    int variant = trackIndex * difficulties.Length + difficultyIndex;
                    var button = AcademyUi.Button(root, difficulties[difficultyIndex].DisplayName, new Vector2(x, -95 - d * 85), new Vector2(405, 60), () => OnStart?.Invoke(0, variant));
                    if (first == null) first = button;
                }
            }
            if (trackPage > 0) AcademyUi.Button(root, "Предыдущие треки", new Vector2(-545, -320), new Vector2(380, 45), () => ShowOptions(0, trackPage - 1, difficultyPage));
            if ((trackPage + 1) * 3 < tracks.Length) AcademyUi.Button(root, "Следующие треки", new Vector2(545, -320), new Vector2(380, 45), () => ShowOptions(0, trackPage + 1, difficultyPage));
            if (difficultyPage > 0) AcademyUi.Button(root, "◀ Сложности", new Vector2(-165, -320), new Vector2(295, 45), () => ShowOptions(0, trackPage, difficultyPage - 1));
            if ((difficultyPage + 1) * 3 < difficulties.Length) AcademyUi.Button(root, "Сложности ▶", new Vector2(165, -320), new Vector2(295, 45), () => ShowOptions(0, trackPage, difficultyPage + 1));
        }
        else if (mode == 1)
        {
            AcademyUi.Text(root, "WASD — движение; мышь — прицел; ЛКМ — Fireball; ПКМ — усиленный удар.\n" + input.Binding("RuneFire") + " / " + input.Binding("RuneIce") + " / " + input.Binding("RuneArcane") + " — руны огня / льда / арканы, затем ЛКМ для комбо.\n" + input.Binding("Guard") + " — щит и парирование; " + input.Binding("Dodge") + " — уклонение.", new Vector2(0, 165), new Vector2(1330, 170), 27);
            first = AcademyUi.Button(root, "Дуэль с AI", new Vector2(-325, -15), new Vector2(540, 80), () => OnStart?.Invoke(1, 0));
            AcademyUi.Button(root, "Локальный PvP", new Vector2(325, -15), new Vector2(540, 80), () => OnStart?.Invoke(1, 1));
            AcademyUi.Text(root, "Второй игрок: стрелки; Num0 / Num. — атаки; Num1 / Num2 / Num3 — руны.\nRight Ctrl — щит; Right Shift — уклонение. Прицел направлен на соперника.\nМожно использовать геймпад: стики, триггеры, LB, B, X / Y / RB.", new Vector2(0, -190), new Vector2(1300, 155), 25);
        }
        else
        {
            AcademyUi.Text(root, "A / D или стрелки — движение; " + input.Binding("Jump") + " — прыжок и двойной прыжок.\nУдерживайте прыжок для высоты. Собирайте кристаллы и активируйте контрольные точки.", new Vector2(0, 247), new Vector2(1350, 100), 26);
            for (int i = 0; i < 10; i++)
            {
                int level = i;
                float x = (i % 2 == 0 ? -355 : 355);
                float y = 112 - (i / 2) * 89;
                var button = AcademyUi.Button(root, (i + 1) + ". " + AgilityRun.CourseName(i), new Vector2(x, y), new Vector2(650, 66), () => OnStart?.Invoke(2, level));
                if (first == null) first = button;
            }
        }
        AcademyUi.Button(root, "К выбору испытаний", new Vector2(0, -375), new Vector2(390, 62), ShowTrials);
        Select(first);
    }

    public void ShowSettings()
    {
        var root = Page("Settings");
        AcademyUi.Text(root, "НАСТРОЙКИ", new Vector2(0, 360), new Vector2(1200, 70), 50, AcademyUi.Gold);
        AcademyUi.Text(root, "Музыка", new Vector2(-500, 275), new Vector2(250, 50), 25);
        var volumeText = AcademyUi.Text(root, Mathf.RoundToInt(input.MusicVolume * 100) + "%", new Vector2(590, 275), new Vector2(160, 50), 25);
        var volume = UiKit.HorizontalSlider(root, 0, 100, input.MusicVolume * 100);
        AcademyUi.Place(volume.GetComponent<RectTransform>(), new Vector2(65, 275), new Vector2(780, 44));
        volume.onValueChanged.AddListener(value => { input.SetVolume(value / 100); volumeText.text = Mathf.RoundToInt(value) + "%"; });
        AcademyUi.Text(root, "Эффекты", new Vector2(-500, 226), new Vector2(250, 50), 25);
        var sfxText = AcademyUi.Text(root, Mathf.RoundToInt(input.SfxVolume * 100) + "%", new Vector2(590, 226), new Vector2(160, 50), 25);
        var sfx = UiKit.HorizontalSlider(root, 0, 100, input.SfxVolume * 100);
        AcademyUi.Place(sfx.GetComponent<RectTransform>(), new Vector2(65, 226), new Vector2(780, 44));
        sfx.onValueChanged.AddListener(value => { input.SetSfxVolume(value / 100); sfxText.text = Mathf.RoundToInt(value) + "%"; });
        Button muteButton = null;
        Func<string> muteLabel = () => input.Muted ? "Звук выключен" : "Звук включён";
        muteButton = AcademyUi.Button(root, muteLabel(), new Vector2(-160, 168), new Vector2(300, 52), () =>
        {
            input.SetMuted(!input.Muted);
            muteButton.name = muteLabel();
            muteButton.GetComponentInChildren<TMP_Text>().text = muteLabel();
        });
        AcademyUi.Text(root, "Тест", new Vector2(180, 168), new Vector2(120, 50), 25);
        AcademyUi.Button(root, "Звуковой эффект", new Vector2(470, 168), new Vector2(300, 52),
            () => { if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("crystal"); });
        AcademyUi.Text(root, "Сдвиг ритма", new Vector2(-500, 116), new Vector2(270, 50), 25);
        var offsetText = AcademyUi.Text(root, Mathf.RoundToInt(input.TimingOffset * 1000) + " мс", new Vector2(590, 116), new Vector2(180, 50), 25);
        var offset = UiKit.HorizontalSlider(root, -200, 200, input.TimingOffset * 1000);
        AcademyUi.Place(offset.GetComponent<RectTransform>(), new Vector2(65, 116), new Vector2(780, 44));
        offset.onValueChanged.AddListener(value => { input.SetTimingOffset(value / 1000); offsetText.text = Mathf.RoundToInt(value) + " мс"; });
        string[] actions = { "RhythmLeft", "RhythmRight", "Jump", "Guard", "Dodge", "Primary", "Secondary", "RuneFire", "RuneIce", "RuneArcane" };
        string[] captions = { "Ритм: левая нота", "Ритм: правая нота", "Прыжок", "Защита", "Уклонение", "Основная атака", "Усиленная атака", "Руна огня", "Руна льда", "Руна арканы" };
        for (int i = 0; i < actions.Length; i++)
        {
            string action = actions[i];
            string caption = captions[i];
            Button button = null;
            button = AcademyUi.Button(root, caption + " — " + input.Binding(action), new Vector2(i % 2 == 0 ? -340 : 340, 22 - i / 2 * 70), new Vector2(630, 55), () =>
            {
                if (input.Rebinding) return;
                button.GetComponentInChildren<TMP_Text>().text = "Нажмите клавишу · Esc — отмена";
                input.Rebind(action, () =>
                {
                    if (button != null) button.GetComponentInChildren<TMP_Text>().text = caption + " — " + input.Binding(action);
                });
            });
        }
        AcademyUi.Button(root, "Сбросить клавиши", new Vector2(-320, -340), new Vector2(470, 65), () => { if (!input.Rebinding) { input.ResetBindings(); ShowSettings(); } });
        AcademyUi.Button(root, "В главное меню", new Vector2(320, -340), new Vector2(470, 65), () => { if (!input.Rebinding) OnMain?.Invoke(); });
        AcademyUi.Text(root, "ЛКМ / ПКМ и геймпад остаются доступны. Положительный сдвиг учитывает поздние нажатия.", new Vector2(0, -412), new Vector2(1460, 42), 22);
        Select(volume);
    }

    public RectTransform CreateTrialRoot(string name)
    {
        ClearPage();
        CurrentPage = name;
        trialRoot = AcademyUi.Rect(canvasRoot, name, Vector2.zero, new Vector2(1600, 900));
        trialRoot.gameObject.AddComponent<CanvasGroup>();
        return trialRoot;
    }

    public void AddTrialNavigation()
    {
        AcademyUi.Button(trialRoot, "Пауза", new Vector2(445, 404), new Vector2(180, 53), () => OnPause?.Invoke());
        AcademyUi.Button(trialRoot, "Главное меню", new Vector2(665, 404), new Vector2(220, 53), () => OnMain?.Invoke());
    }

    public void RemoveTrialRoot()
    {
        HidePause();
        if (trialRoot == null) return;
        trialRoot.gameObject.SetActive(false);
        Destroy(trialRoot.gameObject);
        trialRoot = null;
    }

    public void ShowPause()
    {
        if (pauseRoot != null) return;
        if (trialRoot != null) trialRoot.GetComponent<CanvasGroup>().interactable = false;
        pauseRoot = AcademyUi.Rect(canvasRoot, "Paused", Vector2.zero, new Vector2(1600, 900));
        var veil = AcademyUi.Image(pauseRoot, "Pause veil", Vector2.zero, new Vector2(1600, 900), new Color(0.035f, 0.025f, 0.075f, 0.93f));
        veil.raycastTarget = true;
        AcademyUi.Text(pauseRoot, "ПАУЗА", new Vector2(0, 160), new Vector2(700, 90), 60, AcademyUi.Gold);
        var resume = AcademyUi.Button(pauseRoot, "Продолжить", new Vector2(0, 35), new Vector2(430, 70), () => OnResume?.Invoke());
        AcademyUi.Button(pauseRoot, "Начать заново", new Vector2(0, -60), new Vector2(430, 70), () => OnRetry?.Invoke());
        AcademyUi.Button(pauseRoot, "Главное меню", new Vector2(0, -155), new Vector2(430, 70), () => OnMain?.Invoke());
        Select(resume);
    }

    public void HidePause()
    {
        if (trialRoot != null) trialRoot.GetComponent<CanvasGroup>().interactable = true;
        if (pauseRoot == null) return;
        pauseRoot.gameObject.SetActive(false);
        Destroy(pauseRoot.gameObject);
        pauseRoot = null;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void ShowResult(TrialResult result)
    {
        HidePause();
        if (trialRoot != null) trialRoot.gameObject.SetActive(false);
        var root = Page("Results");
        AcademyUi.Image(root, "Result panel", Vector2.zero, new Vector2(1270, 730), AcademyUi.Ink);
        AcademyUi.Text(root, result.Success ? "ИСПЫТАНИЕ ПРОЙДЕНО" : "ИСПЫТАНИЕ ЗАВЕРШЕНО", new Vector2(0, 280), new Vector2(1180, 65), 40, AcademyUi.Gold);
        AcademyUi.Text(root, result.Title, new Vector2(0, 190), new Vector2(1180, 75), 35);
        AcademyUi.Text(root, result.Statistics, new Vector2(0, -5), new Vector2(1100, 280), 28);
        var retry = AcademyUi.Button(root, "Ещё раз", new Vector2(-365, -260), new Vector2(330, 70), () => OnRetry?.Invoke());
        AcademyUi.Button(root, "Другой режим", new Vector2(0, -260), new Vector2(330, 70), () => { OnPlay?.Invoke(); });
        AcademyUi.Button(root, "Главное меню", new Vector2(365, -260), new Vector2(330, 70), () => OnMain?.Invoke());
        Select(retry);
    }

    private void Update()
    {
        if (title == null) return;
        float pulse = 0.94f + Mathf.Sin(Time.unscaledTime * 1.7f) * 0.06f;
        title.color = AcademyUi.Gold * new Color(pulse, pulse, pulse, 1);
    }
}
