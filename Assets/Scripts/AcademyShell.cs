using Emblem = AcademyUi.Emblem;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using UnityEngine.Video;

public sealed class AcademyShell : MonoBehaviour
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
    public bool Ready { get; private set; }
    public bool VaultOpen { get; private set; }
    public bool HandbookOpen { get; private set; }
    public VisualElement Root => root;

    private const int HudSortOrder = 40;
    private const int PanelSortOrder = 60;
    private static readonly string[] ModeText =
    {
        "Сотворите зелье под музыку: ловите руны на двух дорожках, удерживайте длинные ноты и держите комбо до конца трека.",
        "Овладейте огнём, льдом и арканой. Комбинируйте заклинания, ставьте щит, парируйте и уклоняйтесь от соперника.",
        "Пройдите парящие острова академии: двойной прыжок, кристаллы, ловушки и контрольные точки."
    };
    private static readonly string[] CourtCaption = { "Начать варку", "Выйти на арену", "Выбрать курс" };
    private static readonly string[] CourtClass = { "mode-card-alchemy", "mode-card-arena", "mode-card-agility" };
    private readonly VisualElement[] sparks = new VisualElement[13];
    private static readonly Dictionary<string, string> PotionLore = new Dictionary<string, string>
    {
        { "potion_healing", "Тёплое золотистое зелье. Ровный темп учит держать обе дорожки без спешки." },
        { "potion_invisibility", "Тёмный отвар сумрачных трав: медленные ноты и длинные удержания." },
        { "potion_strength", "Густой отвар кореньев. Сдвоенные руны требуют короткой и точной игры." },
        { "potion_poison", "Ядовитая зелень в тонком стекле. Рваный ритм проверяет стойкость к пропускам." },
        { "potion_luck", "Сияющая пыльца в спирту. Самый быстрый рецепт — реакция важнее силы." },
        { "moonwell_reverie", "Настой лунного колодца: спокойная арфа для тех, кто входит в алхимию." },
        { "emberglass_garden", "Огненная эссенция стеклянного сада: средний темп и плотные связки." },
        { "starlight_tincture", "Астральный эликсир: быстрый звёздный свет, финальный экзамен ритма." }
    };
    private static readonly Dictionary<string, string> PotionPurpose = new Dictionary<string, string>
    {
        { "potion_healing", "Возвращает ясность после долгой дороги." },
        { "potion_invisibility", "Укрывает варящего в сумраке." },
        { "potion_strength", "Даёт руку для тяжёлого котла." },
        { "potion_poison", "Осторожно: яд для тренировочных мишеней." },
        { "potion_luck", "Меняет выпадение редких ингредиентов." },
        { "moonwell_reverie", "Учит слышать доли и держать паузу." },
        { "emberglass_garden", "Учит связки нот на двух дорожках." },
        { "starlight_tincture", "Проверяет точность на высоком темпе." }
    };
    private static readonly string[] RebindActions =
    {
        "RhythmLeft", "RhythmRight", "Jump", "Guard", "Dodge", "Primary", "Secondary", "RuneFire", "RuneIce", "RuneArcane", "Pause"
    };
    private static readonly string[] RebindCaptions =
    {
        "Ритм: левая нота", "Ритм: правая нота", "Прыжок", "Защита", "Уклонение", "Основная атака", "Усиленная атака",
        "Руна огня", "Руна льда", "Руна арканы", "Пауза"
    };

    private AetherInput input;
    private UIDocument document;
    private PanelSettings panelSettings;
    private VisualElement root;
    private VisualElement backdrop;
    private VisualElement backdropVeil;
    private readonly Dictionary<string, VisualElement> screens = new Dictionary<string, VisualElement>();
    private string page = "";

    private Label menuTitle;
    private Label briefTitle;
    private Label briefSituation;
    private Label briefTask;
    private Label briefControls;
    private Label resultTitle;
    private Label resultBody;
    private Button resultRetry;
    private VisualElement rewardRoot;
    private Label rewardName;
    private Label rewardCheer;
    private Label rewardLore;
    private VisualElement rewardArt;
    private Label vaultCount;
    private Label vaultDetailTitle;
    private Label vaultDetailBody;
    private VisualElement vaultDetailArt;
    private VisualElement vaultShelf;
    private readonly List<Button> vaultCells = new List<Button>();
    private Label handbookTitle;
    private ScrollView handbookScroll;
    private Button[] handbookTabs;
    private VisualElement handbookTabsRow;
    private bool handbookModeOnly;
    private string handbookReturn = "menu";

    private RectTransform hudRoot;
    private RectTransform trialRoot;
    private RectTransform pauseVeil;
    private AetherTouchRig touchRig;
    private int briefMode;
    private int briefVariant;
    private int resultMode;
    private int resultVariant;
    private int resultTarget;
    private bool hasResult;

    private VideoPlayer player;
    private RenderTexture loopTexture;
    private bool backdropVisible;
    private string currentLoop;
    private Rect lastSafeArea;
    private int lastSafeWidth;
    private int lastSafeHeight;

    public void Build(AetherInput controls)
    {
        input = controls;
        AlchemyLab.Load();
        BuildHud();
        BuildEventSystem();
        BuildPanel();
        if (!Ready) return;
        ApplyTouchProfile();
        WireMenu();
        BuildCourts();
        BuildAlchemyBook();
        BuildArenaOptions();
        BuildAgilityTrack();
        BuildSettingsScreen();
        BuildVault();
        BuildHandbook();
        BuildPause();
    }

    private void BuildHud()
    {
        var canvasObject = new GameObject("Aetheria HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = HudSortOrder;
        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
        hudRoot = canvasObject.GetComponent<RectTransform>();
    }

    private void BuildEventSystem()
    {
        if (EventSystem.current != null) return;
        var events = new GameObject("Academy input events", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.transform.SetParent(transform, false);
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void BuildPanel()
    {
        panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
        var theme = Resources.Load<ThemeStyleSheet>("UI/UnityDefaultRuntimeTheme");
        if (theme != null) panelSettings.themeStyleSheet = theme;
        panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panelSettings.referenceResolution = new Vector2Int(1920, 1080);
        panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panelSettings.match = 1f;
        panelSettings.sortingOrder = PanelSortOrder;
        panelSettings.clearColor = false;
        document = gameObject.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        document.sortingOrder = PanelSortOrder;
        root = document.rootVisualElement;
        if (root == null)
        {
            Debug.LogWarning("AcademyShell: панель ещё не готова — проверьте импорт UI-ассетов.");
            return;
        }
        root.pickingMode = PickingMode.Ignore;
        root.style.flexGrow = 1f;
        var sheet = Resources.Load<StyleSheet>("UI/GameShell");
        if (sheet != null) root.styleSheets.Add(sheet);
        var font = Resources.Load<Font>("Fonts/UiCyrillic");
        if (font != null) root.style.unityFontDefinition = FontDefinition.FromFont(font);
        backdrop = new VisualElement();
        backdrop.AddToClassList("screen-bg");
        backdrop.pickingMode = PickingMode.Ignore;
        backdropVeil = new VisualElement();
        backdropVeil.AddToClassList("screen-veil");
        backdropVeil.pickingMode = PickingMode.Ignore;
        root.Add(backdrop);
        root.Add(backdropVeil);
        var menu = Clone("UI/MainMenu", "menu-root", "menu");
        var courts = Clone("UI/CourtMap", "court-root", "court");
        var settings = Clone("UI/Settings", "settings-root", "settings");
        Clone("UI/Help", "help-root", "help");
        Clone("UI/Support", "support-root", "support");
        var brief = Clone("UI/Brief", "brief-root", "brief");
        var result = Clone("UI/AlchemyResult", "result-root", "result");
        Ready = menu != null && courts != null && settings != null && brief != null && result != null;
        if (!Ready)
        {
            Debug.LogWarning("AcademyShell: часть UXML-экранов не импортирована, интерфейс собран не полностью.");
            return;
        }
        menuTitle = root.Q<Label>("menu-title");
        var portrait = menu.Q<VisualElement>("stargazer");
        portrait.style.backgroundImage = new StyleBackground(AcademyUi.Sprite("stargazer"));
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = new VisualElement { pickingMode = PickingMode.Ignore };
            spark.AddToClassList("star-mote");
            spark.style.left = Length.Percent(6 + i * 19 % 30);
            spark.style.width = spark.style.height = 3 + i % 5;
            portrait.Add(spark);
            sparks[i] = spark;
        }
        briefTitle = root.Q<Label>("brief-title");
        briefSituation = root.Q<Label>("brief-situation");
        briefTask = root.Q<Label>("brief-task");
        briefControls = root.Q<Label>("brief-controls");
        resultTitle = root.Q<Label>("result-title");
        resultBody = root.Q<Label>("result-body");
        resultRetry = root.Q<Button>("result-retry");
        rewardRoot = root.Q<VisualElement>("reward-root");
        if (rewardRoot != null)
        {
            rewardName = rewardRoot.Q<Label>("reward-name");
            rewardCheer = rewardRoot.Q<Label>("reward-cheer");
            rewardLore = rewardRoot.Q<Label>("reward-lore");
            rewardArt = rewardRoot.Q<VisualElement>("reward-art");
            rewardRoot.pickingMode = PickingMode.Ignore;
            rewardRoot.style.display = DisplayStyle.None;
        }
        SetBackdropArt("courtyard");
    }

    private VisualElement Clone(string path, string screenName, string key)
    {
        var tree = Resources.Load<VisualTreeAsset>(path);
        if (tree == null) return null;
        tree.CloneTree(root);
        var screen = root.Q<VisualElement>(screenName);
        if (screen != null)
        {
            screen.pickingMode = PickingMode.Ignore;
            screen.style.display = DisplayStyle.None;
            screens[key] = screen;
        }
        return screen;
    }

    private void WireMenu()
    {
        Wire(root.Q<Button>("new-game"), () => OnPlay?.Invoke(), "shell-button-primary");
        Wire(root.Q<Button>("settings"), () => OnSettings?.Invoke());
        Wire(root.Q<Button>("help"), () => OpenHandbook(0, "menu"));
        Wire(root.Q<Button>("support"), () => Show("support"));
        Wire(root.Q<Button>("exit"), () => OnExit?.Invoke());
        Wire(root.Q<Button>("court-back"), () => Show("menu"));
        Wire(root.Q<Button>("court-help"), () => Show("help"));
        Wire(root.Q<Button>("help-back"), () => Show("court"));
        Wire(root.Q<Button>("settings-back"), () => Show("menu"));
        Wire(root.Q<Button>("brief-start"), () => OnStart?.Invoke(briefMode, briefVariant));
        Wire(root.Q<Button>("brief-back"), () => GoBack());
        Wire(root.Q<Button>("support-back"), () => Show("menu"));
        Wire(root.Q<Button>("result-next"), AdvanceTarget);
        Wire(resultRetry, () => OnRetry?.Invoke());
        Wire(root.Q<Button>("result-back"), () => OnMain?.Invoke());
        Wire(root.Q<Button>("reward-continue"), BackToResult);
        var mail = root.Q<Label>("support-email");
        if (mail != null) mail.RegisterCallback<ClickEvent>(_ => Open("mailto:" + mail.text));
        var telegram = root.Q<Label>("support-telegram");
        if (telegram != null) telegram.RegisterCallback<ClickEvent>(_ => Open("https://t.me/" + (telegram.text ?? "").TrimStart('@')));
        var form = root.Q<Label>("support-form");
        if (form != null) form.RegisterCallback<ClickEvent>(_ => Open(form.text));
    }

    private void BuildCourts()
    {
        var holder = root.Q<VisualElement>("court-cards");
        if (holder == null) return;
        holder.Clear();
        Action[] open = { () => Show("alchemy"), () => Show("arena"), () => Show("agility") };
        for (int i = 0; i < 3; i++)
        {
            var card = new VisualElement();
            card.AddToClassList("mode-card");
            card.AddToClassList(CourtClass[i]);
            var art = new VisualElement();
            art.AddToClassList("mode-art");
            art.pickingMode = PickingMode.Ignore;
            var painting = new VisualElement { pickingMode = PickingMode.Ignore };
            painting.AddToClassList("trial-illustration");
            painting.style.backgroundImage = new StyleBackground(
                AcademyUi.Illustration("academy_covers", 512 * i + 5, i == 2 ? 144 : 227, 502, 536));
            art.Add(painting);
            var mist = new VisualElement { pickingMode = PickingMode.Ignore };
            mist.AddToClassList("art-mist");
            art.Add(mist);
            card.Add(art);
            card.Add(Word(ModeTitle(i), "mode-name"));
            card.Add(Word(i == 0 ? "Ловите ноты в такт музыке и сварите волшебное зелье."
                : i == 1 ? "Сплетайте руны в заклинания и отражайте удары соперника."
                : "Прыгайте по парящим островам и собирайте огоньки.", "mode-text"));
            TextButton(card, CourtCaption[i], open[i]);
            holder.Add(card);
        }
    }

    private void BuildAlchemyBook()
    {
        var well = BuildScreen("alchemy", "recipe-stack", "Алхимическая книга",
            "Рецепты академии. «Начать» варит зелье сразу, кнопки сложности выбирают уровень.");
        var plate = new VisualElement();
        plate.AddToClassList("book-plate");
        plate.pickingMode = PickingMode.Ignore;
        var book = AcademyUi.Sprite("book_spread_2");
        if (book != null) plate.style.backgroundImage = new StyleBackground(book);
        well.Add(plate);
        BuildRecipeCards(well);
        var row = Row(well);
        TextButton(row, "Хранилище зелий", () => Show("vault"));
        TextButton(row, "Информация о режиме", () => OpenHandbook(1, "alchemy", true));
        TextButton(row, "Назад", () => Show("court"));
    }

    private void BuildRecipeCards(VisualElement well)
    {
        var list = new VisualElement();
        list.AddToClassList("recipe-list");
        list.pickingMode = PickingMode.Ignore;
        var tracks = Tracks();
        var difficulties = Difficulties();
        for (int t = 0; t < tracks.Count; t++)
        {
            RhythmTrack track = tracks[t];
            int slot = SlotOf(track);
            var card = new VisualElement();
            card.AddToClassList("recipe-card");
            var art = new VisualElement();
            art.AddToClassList("recipe-art");
            art.pickingMode = PickingMode.Ignore;
            var sprite = AcademyUi.Sprite("potion_" + slot);
            if (sprite != null) art.style.backgroundImage = new StyleBackground(sprite);
            card.Add(art);
            var info = new VisualElement();
            info.AddToClassList("recipe-info");
            info.Add(Word(track.Title, "recipe-name"));
            info.Add(Word((int)Mathf.Round(track.Bpm) + " BPM · " + track.Notes.Length + " нот · зелье " + slot + " из " + tracks.Count, "recipe-sub"));
            var record = BestRecord(track);
            info.Add(Word(record.Score > 0
                ? "Рекорд: " + record.Score + " · точность " + Mathf.RoundToInt(record.Accuracy * 100f) + "%" +
                  (string.IsNullOrEmpty(record.Difficulty) ? "" : " · " + record.Difficulty)
                : "Рекорда ещё нет.", "recipe-best"));
            card.Add(info);
            var actions = new VisualElement();
            actions.AddToClassList("recipe-actions");
            int firstPlayable = -1;
            for (int d = 0; d < difficulties.Length; d++)
                if (track.TryGetChart(difficulties[d].Index, out _, out _)) { firstPlayable = t * difficulties.Length + d; break; }
            if (firstPlayable < 0)
            {
                actions.Add(Word("Партитура не найдена — проверьте трек в Resources/Rhythm/Tracks.", "recipe-sub"));
                card.Add(actions);
                list.Add(card);
                continue;
            }
            int quickVariant = firstPlayable;
            TextButton(actions, "Начать", () => Brief(0, quickVariant, track.Title), "recipe-start");
            var chips = new VisualElement();
            chips.AddToClassList("recipe-levels");
            chips.pickingMode = PickingMode.Ignore;
            for (int d = 0; d < difficulties.Length; d++)
            {
                if (!track.TryGetChart(difficulties[d].Index, out _, out _)) continue;
                int variant = t * difficulties.Length + d;
                Chip(chips, difficulties[d].DisplayName, () => Brief(0, variant, track.Title));
            }
            actions.Add(chips);
            card.Add(actions);
            list.Add(card);
        }
        var scroll = new ScrollView(ScrollViewMode.Vertical);
        scroll.AddToClassList("recipe-scroll");
        scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
        scroll.contentContainer.Add(list);
        well.Add(scroll);
    }

    private void BuildArenaOptions()
    {
        var well = BuildScreen("arena", "wide-stack", "Магическая арена", ModeText[1]);
        var panorama = new VisualElement { pickingMode = PickingMode.Ignore };
        panorama.AddToClassList("duel-view");
        panorama.style.backgroundImage = new StyleBackground(
            AcademyUi.Illustration("academy_worlds", 1, 419, 1252, 369));
        well.Add(panorama);
        var row = Row(well);
        row.AddToClassList("duel-options");
        TextButton(row, "Дуэль с наставником", () => Brief(1, 0, "Дуэль с наставником"));
        TextButton(row, "Локальный PvP", () => Brief(1, 1, "Дуэль двух учеников"));
        AddGuide(well, 1, Controls(1) + "\nВторой игрок: стрелки, Num0 и Num., Right Ctrl, Right Shift, Num1 / Num2 / Num3. Можно играть геймпадом.");
        var foot = Row(well);
        TextButton(foot, "Информация о режиме", () => OpenHandbook(2, "arena", true));
        TextButton(foot, "Назад", () => Show("court"));
    }

    private static void AddGuide(VisualElement parent, int mode, string keys)
    {
        var desktop = Note(keys);
        desktop.AddToClassList("desktop-guide");
        parent.Add(desktop);
        var touch = Note(TouchControls(mode));
        touch.AddToClassList("touch-guide");
        parent.Add(touch);
    }

    private void BuildAgilityTrack()
    {
        var well = BuildScreen("agility", "wide-stack", "Испытание ловкости", ModeText[2]);
        var grid = new VisualElement();
        grid.AddToClassList("level-grid");
        grid.pickingMode = PickingMode.Ignore;
        for (int i = 0; i < 10; i++)
            Chip(grid, (i + 1) + ". " + AgilityRun.CourseName(i), () => Brief(2, i, AgilityRun.CourseName(i)));
        well.Add(grid);
        AddGuide(well, 2, Controls(2) + " Удерживайте прыжок для высоты.");
        var foot = Row(well);
        TextButton(foot, "Информация о режиме", () => OpenHandbook(3, "agility", true));
        TextButton(foot, "Назад", () => Show("court"));
    }

    private void BuildSettingsScreen()
    {
        var body = root.Q<ScrollView>("settings-body");
        if (body == null) return;
        body.Clear();
        body.Add(Section("Звук"));
        body.Add(SliderRow("Музыка", 0f, 100f, input.MusicVolume * 100f, value =>
        {
            input.SetVolume(value / 100f);
            return Mathf.RoundToInt(value) + "%";
        }));
        body.Add(SliderRow("Эффекты", 0f, 100f, input.SfxVolume * 100f, value =>
        {
            input.SetSfxVolume(value / 100f);
            return Mathf.RoundToInt(value) + "%";
        }));
        var audio = Row(body);
        TextButton(audio, input.Muted ? "Звук выключен" : "Звук включён", () =>
        {
            input.SetMuted(!input.Muted);
            BuildSettingsScreen();
        });
        TextButton(audio, "Проверить эффект", () =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("crystal");
        });
        body.Add(Section("Ритм"));
        body.Add(SliderRow("Сдвиг ритма", -200f, 200f, input.TimingOffset * 1000f, value =>
        {
            input.SetTimingOffset(value / 1000f);
            return Mathf.RoundToInt(value) + " мс";
        }));
        body.Add(Note("Положительный сдвиг учитывает поздние нажатия, отрицательный — ранние. Значение применяется к окнам оценки сразу."));
        body.Add(Section("Касание"));
        var touchRow = Row(body);
        TextButton(touchRow, "Экранные кнопки: " + AetherTouch.ModeCaption, () =>
        {
            AetherTouch.SetMode(AetherTouch.Mode == -1 ? 0 : AetherTouch.Mode == 0 ? 1 : -1);
            ApplyTouchProfile();
            BuildSettingsScreen();
        });
        body.Add(Note("Авто показывает экранные кнопки на телефоне и планшете. Включены — всегда, выключены — только клавиатура, мышь и геймпад."));
        body.Add(Section("Клавиши"));
        input.CancelRebind();
        bool canRebind = input.RebindAvailable;
        if (canRebind)
        {
            body.Add(Note("Нажмите кнопку, затем новую клавишу. Esc отменяет. Мышь и геймпад остаются доступны."));
            var keys = new VisualElement();
            keys.AddToClassList("parchment-row");
            keys.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < RebindActions.Length; i++)
            {
                string action = RebindActions[i];
                string caption = RebindCaptions[i];
                var chip = new Button();
                chip.AddToClassList("chip");
                chip.text = caption + " — " + input.Binding(action);
                chip.clicked += () =>
                {
                    if (input.Rebinding || !input.RebindAvailable) return;
                    chip.text = "Нажмите клавишу · Esc — отмена";
                    input.Rebind(action, () => chip.text = caption + " — " + input.Binding(action));
                };
                Decorate(chip, Emblem.Keys);
                Hover(chip);
                keys.Add(chip);
            }
            body.Add(keys);
        }
        else body.Add(Note("Пока включены экранные кнопки, переназначение клавиш скрыто: процедура ждёт физическую клавиатуру. Выключите кнопки, чтобы менять клавиши."));
        var foot = Row(body);
        if (canRebind) TextButton(foot, "Сбросить клавиши", () =>
        {
            input.ResetBindings();
            BuildSettingsScreen();
        });
        TextButton(foot, "Справочник", () => OpenHandbook(4, "settings"));
    }

    private void BuildVault()
    {
        var screen = new VisualElement();
        screen.name = "vault-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("vault-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var column = new VisualElement();
        column.AddToClassList("vault-column");
        Heading(column, "Хранилище зелий", "Всё, что уже сварено в Алхимической книге.");
        vaultCount = new Label();
        vaultCount.AddToClassList("subtitle");
        column.Add(vaultCount);
        vaultShelf = new VisualElement();
        vaultShelf.AddToClassList("vault-shelf");
        vaultShelf.pickingMode = PickingMode.Ignore;
        var shelf = AcademyUi.Sprite("potion_shelf");
        if (shelf != null) vaultShelf.style.backgroundImage = new StyleBackground(shelf);
        vaultCells.Clear();
        var tracks = Tracks();
        for (int i = 0; i < tracks.Count; i++)
        {
            RhythmTrack track = tracks[i];
            int slot = SlotOf(track);
            var cell = new Button();
            cell.AddToClassList("vault-slot");
            cell.AddToClassList(i < 5 ? "vault-slot-top" : "vault-slot-bot");
            cell.AddToClassList("vault-col-" + (i % 5));
            var art = new VisualElement();
            art.name = "art";
            art.AddToClassList("vault-slot-art");
            art.pickingMode = PickingMode.Ignore;
            cell.Add(art);
            cell.clicked += () => SelectVault(slot, track);
            Hover(cell);
            vaultCells.Add(cell);
            vaultShelf.Add(cell);
        }
        column.Add(vaultShelf);
        var detail = new VisualElement();
        detail.AddToClassList("vault-detail");
        vaultDetailArt = new VisualElement();
        vaultDetailArt.AddToClassList("vault-detail-art");
        vaultDetailArt.pickingMode = PickingMode.Ignore;
        vaultDetailTitle = new Label("Выберите зелье");
        vaultDetailTitle.AddToClassList("subtitle");
        vaultDetailBody = new Label();
        vaultDetailBody.AddToClassList("reward-lore");
        detail.Add(vaultDetailArt);
        detail.Add(vaultDetailTitle);
        detail.Add(vaultDetailBody);
        column.Add(detail);
        TextButton(column, "Назад", () => Show("alchemy"));
        screen.Add(column);
        screen.RegisterCallback<GeometryChangedEvent>(_ => FitVaultShelf());
        root.Add(screen);
        screens["vault"] = screen;
    }

    private void BuildHandbook()
    {
        var screen = new VisualElement();
        screen.name = "handbook-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("handbook-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var column = new VisualElement();
        column.AddToClassList("handbook-column");
        handbookTitle = new Label("Справочник");
        handbookTitle.AddToClassList("handbook-title");
        var tabs = new VisualElement();
        tabs.AddToClassList("handbook-tabs");
        handbookTabsRow = tabs;
        handbookTabs = new Button[Handbook.Titles.Length];
        for (int i = 0; i < Handbook.Titles.Length; i++)
        {
            int section = i;
            var tab = new Button { text = Handbook.Titles[i] };
            tab.AddToClassList("handbook-tab");
            tab.clicked += () =>
            {
                Click();
                ShowHandbookPage(section);
            };
            Decorate(tab, ActionIcon(tab));
            Hover(tab);
            handbookTabs[i] = tab;
            tabs.Add(tab);
        }
        handbookScroll = new ScrollView(ScrollViewMode.Vertical);
        handbookScroll.AddToClassList("handbook-scroll");
        handbookScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        handbookScroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
        handbookScroll.contentContainer.style.width = Length.Percent(100f);
        handbookScroll.contentContainer.style.minWidth = 0f;
        handbookScroll.contentContainer.style.alignItems = Align.Stretch;
        column.Add(handbookTitle);
        column.Add(tabs);
        column.Add(handbookScroll);
        TextButton(column, "Закрыть", () => Show(handbookReturn));
        screen.Add(column);
        root.Add(screen);
        screens["handbook"] = screen;
    }

    private void BuildPause()
    {
        var screen = new VisualElement();
        screen.name = "pause-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("veil-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var well = Card(screen, "pause-stack");
        Heading(well, "Пауза", "Испытание остановлено, музыка ждёт.");
        TextButton(well, "Продолжить", () => OnResume?.Invoke(), "shell-button-primary");
        TextButton(well, "Начать заново", () => OnRetry?.Invoke());
        TextButton(well, "Главное меню", () => OnMain?.Invoke());
        root.Add(screen);
        screens["pause"] = screen;
    }

    private VisualElement BuildScreen(string key, string stackClass, string title, string note)
    {
        if (screens.TryGetValue(key, out var existing) && existing.childCount > 0)
        {
            existing.Clear();
            return Card(existing, stackClass);
        }
        var screen = new VisualElement();
        screen.name = key + "-root";
        screen.AddToClassList("screen");
        screen.pickingMode = PickingMode.Ignore;
        screen.style.display = DisplayStyle.None;
        var well = Card(screen, stackClass);
        Heading(well, title, note);
        root.Add(screen);
        screens[key] = screen;
        return well;
    }

    private VisualElement Card(VisualElement screen, string stackClass)
    {
        var stack = new VisualElement();
        stack.AddToClassList("card-stack");
        stack.AddToClassList(stackClass);
        var shadow = new VisualElement();
        shadow.AddToClassList("card-shadow");
        shadow.pickingMode = PickingMode.Ignore;
        var card = new VisualElement();
        card.AddToClassList("menu-card");
        string[] corners = { "corner-tl", "corner-tr", "corner-bl", "corner-br" };
        foreach (var corner in corners)
        {
            var mark = new VisualElement();
            mark.AddToClassList("corner");
            mark.AddToClassList(corner);
            mark.pickingMode = PickingMode.Ignore;
            card.Add(mark);
        }
        var well = new VisualElement();
        well.AddToClassList("card-well");
        card.Add(well);
        stack.Add(shadow);
        stack.Add(card);
        screen.Add(stack);
        return well;
    }

    private static void Heading(VisualElement parent, string title, string note)
    {
        var kicker = new Label("—  ·  —");
        kicker.AddToClassList("kicker");
        parent.Add(kicker);
        var label = new Label(title);
        label.AddToClassList("title");
        label.AddToClassList("alchemy-title");
        parent.Add(label);
        if (!string.IsNullOrEmpty(note))
        {
            var subtitle = new Label(note);
            subtitle.AddToClassList("subtitle");
            parent.Add(subtitle);
        }
        var rule = new VisualElement();
        rule.AddToClassList("rule");
        rule.pickingMode = PickingMode.Ignore;
        parent.Add(rule);
    }

    private static Label Word(string text, string style)
    {
        var label = new Label(text);
        label.AddToClassList(style);
        label.style.whiteSpace = WhiteSpace.Normal;
        return label;
    }

    private static Label Note(string text)
    {
        return Word(text, "help-body");
    }

    private static Label Section(string text)
    {
        var label = new Label(text);
        label.AddToClassList("section");
        return label;
    }

    private static VisualElement Row(VisualElement parent)
    {
        var row = new VisualElement();
        row.AddToClassList("parchment-row");
        row.pickingMode = PickingMode.Ignore;
        parent.Add(row);
        return row;
    }

    private Button TextButton(VisualElement parent, string text, Action clicked, string extra = "")
    {
        var button = new Button { text = text };
        button.AddToClassList("shell-button");
        button.AddToClassList("parchment-button");
        if (extra.Length > 0)
            foreach (var part in extra.Split(' '))
                button.AddToClassList(part);
        button.clicked += () =>
        {
            Click();
            clicked?.Invoke();
        };
        Decorate(button, ActionIcon(button));
        Hover(button);
        parent.Add(button);
        return button;
    }

    private void Chip(VisualElement parent, string text, Action clicked)
    {
        var chip = new Button { text = text };
        chip.AddToClassList("chip");
        chip.clicked += () =>
        {
            Click();
            clicked?.Invoke();
        };
        Decorate(chip, parent.ClassListContains("level-grid") ? Emblem.Flag : Emblem.Gem);
        Hover(chip);
        parent.Add(chip);
    }

    private VisualElement SliderRow(string caption, float min, float max, float value, Func<float, string> changed)
    {
        var row = new VisualElement();
        row.AddToClassList("setting-row");
        row.Add(Word(caption, "setting-name"));
        var slider = new Slider(min, max);
        slider.AddToClassList("setting-slider");
        slider.SetValueWithoutNotify(value);
        var read = new Label(changed(value));
        read.AddToClassList("setting-read");
        slider.RegisterValueChangedCallback(evt => read.text = changed(evt.newValue));
        row.Add(slider);
        row.Add(read);
        return row;
    }

    private static void Decorate(Button button, Emblem emblem)
    {
        button.iconImage = Background.FromSprite(AcademyUi.Icon(emblem));
        var icon = button.Q<VisualElement>(className: Button.imageUSSClassName);
        if (icon == null) return;
        icon.pickingMode = PickingMode.Ignore;
        icon.AddToClassList("academy-icon");
    }

    private static Emblem ActionIcon(Button button)
    {
        switch (button.name)
        {
            case "new-game": case "brief-start": return Emblem.Play;
            case "settings": return Emblem.Settings;
            case "help": return Emblem.Book;
            case "support": return Emblem.Letter;
            case "exit": return Emblem.Exit;
            case "court-help": return Emblem.Keys;
            case "result-retry": return Emblem.Retry;
            case "result-next": case "reward-continue": return Emblem.Next;
            case "result-back": return Emblem.Home;
        }
        switch (button.text)
        {
            case "Начать варку": case "Алхимия": return Emblem.Potion;
            case "Выйти на арену": case "Арена": return Emblem.Swords;
            case "Выбрать курс": case "Ловкость": return Emblem.Wing;
            case "Хранилище зелий": return Emblem.Chest;
            case "Дуэль с наставником": return Emblem.Shield;
            case "Локальный PvP": return Emblem.Pair;
            case "Справочник": case "Информация о режиме": case "Как играть": return Emblem.Book;
            case "Звук включён": return Emblem.Sound;
            case "Звук выключен": return Emblem.Muted;
            case "Проверить эффект": return Emblem.Wand;
            case "Начать": case "Продолжить": return Emblem.Play;
            case "Кнопки": return Emblem.Keys;
            case "Не получается": return Emblem.Help;
            case "Закрыть": return Emblem.Close;
            case "Сбросить клавиши": case "Начать заново": return Emblem.Retry;
            case "Главное меню": return Emblem.Home;
        }
        return button.text.StartsWith("Экранные кнопки") ? Emblem.Touch : Emblem.Back;
    }

    private void Hover(VisualElement element)
    {
        element.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("hover", 1f, 0.5f);
        });
    }

    private void Click()
    {
        if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("click");
    }

    private static void Wire(Button button, Action action, string extra = "")
    {
        if (button == null) return;
        Decorate(button, ActionIcon(button));
        if (extra.Length > 0)
            foreach (var part in extra.Split(' '))
                button.AddToClassList(part);
        button.clicked += () =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("click");
            action?.Invoke();
        };
        button.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("hover", 1f, 0.5f);
        });
    }

    private static void Open(string url)
    {
        if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
    }

    public void SetResultTarget(int mode, int variant)
    {
        resultMode = mode;
        resultVariant = variant;
        resultTarget = mode == 0 ? variant / Math.Max(1, Difficulties().Length) : variant;
    }

    private void StartTrialTarget()
    {
        if (resultMode == 0)
        {
            var difficulties = Difficulties();
            var tracks = Tracks();
            int count = Math.Max(1, difficulties.Length);
            int position = Mathf.Clamp(resultTarget, 0, Math.Max(0, tracks.Count - 1));
            int level = Mathf.Clamp(resultVariant % count, 0, Math.Max(0, difficulties.Length - 1));
            for (int step = 0; step < difficulties.Length; step++)
            {
                int candidate = (level + step) % difficulties.Length;
                if (!tracks[position].TryGetChart(difficulties[candidate].Index, out _, out _)) continue;
                OnStart?.Invoke(0, position * count + candidate);
                return;
            }
            Show("alchemy");
            return;
        }
        OnStart?.Invoke(resultMode, resultTarget);
    }

    private void AdvanceTarget()
    {
        if (resultMode == 0)
        {
            var tracks = Tracks();
            int count = Math.Max(1, Difficulties().Length);
            int next = resultTarget + 1;
            if (next >= tracks.Count)
            {
                Show("alchemy");
                return;
            }
            resultTarget = next;
        }
        else if (resultMode == 2)
        {
            if (resultTarget >= 9)
            {
                Show("agility");
                return;
            }
            resultTarget++;
        }
        StartTrialTarget();
    }

    private void Brief(int mode, int variant, string title)
    {
        briefMode = mode;
        briefVariant = variant;
        handbookReturn = mode == 0 ? "alchemy" : mode == 1 ? "arena" : "agility";
        if (briefTitle != null) briefTitle.text = title;
        if (briefSituation != null) briefSituation.text = ModeText[mode];
        if (briefTask != null) briefTask.text = Task(mode, variant);
        if (briefControls != null) briefControls.text = Controls(mode);
        Show("brief");
    }

    private string Task(int mode, int variant)
    {
        if (mode == 0)
        {
            var tracks = Tracks();
            var difficulties = Difficulties();
            int count = Math.Max(1, difficulties.Length);
            int t = variant / count;
            int d = variant % count;
            if (t < 0 || t >= tracks.Count) return "Сварите зелье: держите точность выше порога сложности.";
            string name = d < difficulties.Length ? difficulties[d].DisplayName : "?";
            return "Сварите «" + tracks[t].Title + "» — сложность «" + name + "».\n" +
                "Perfect и Great дают очки, Miss рвёт комбо; длинную ноту удерживайте до конца полосы.\n" +
                "Порог точности: " + Mathf.RoundToInt((d < difficulties.Length ? difficulties[d].PassAccuracy : 0.6f) * 100f) + "%.";
        }
        if (mode == 1)
            return (variant == 1 ? "Дуэль двух учеников на одном устройстве." : "Дуэль с наставником академии.") +
                "\nСведите здоровье соперника к нулю или ведите его к концу раунда. Щит тратит запас, уклонение уходит в откат.";
        return "Пройдите курс «" + AgilityRun.CourseName(variant) + "» до колокола.\n" + AgilityRun.CourseNote(variant) +
            "\nСобирайте кристаллы и активируйте контрольные точки: падение откатывает на последнюю точку.";
    }

    private string Controls(int mode)
    {
        if (AetherTouch.Active) return TouchControls(mode);
        if (mode == 0)
            return input.Binding("RhythmLeft") + " / ЛКМ / LB — левая дорожка, " + input.Binding("RhythmRight") +
                " / ПКМ / RB — правая. " + input.Binding("Pause") + " — пауза.";
        if (mode == 1)
            return "WASD — движение, мышь — прицел. " + input.Binding("Primary") + " — атака, " + input.Binding("Secondary") +
                " — усиленный удар, " + input.Binding("RuneFire") + " / " + input.Binding("RuneIce") + " / " + input.Binding("RuneArcane") +
                " — руны, " + input.Binding("Guard") + " — щит, " + input.Binding("Dodge") + " — уклонение.";
        return "A / D или стрелки — бег, " + input.Binding("Jump") + " — прыжок и двойной прыжок, " +
            input.Binding("Pause") + " — пауза.";
    }

    private static string TouchControls(int mode)
    {
        if (mode == 0)
            return "Касание левой или правой половины экрана — ноты двух дорожек, длинную ноту удерживайте. Пауза — кнопка вверху слева.";
        if (mode == 1)
            return "Левый стик — движение. Коснитесь меча для атаки или потяните и отпустите для прицела. Удерживайте щит для блока. Свайп вверх — огонь, вниз — лёд, в сторону — аркана. После трёх рун нажмите атаку.";
        return "Бег — стрелки в левом углу, прыжок — большая кнопка в правом. Удерживайте для высоты, второе нажатие — двойной прыжок.";
    }

    public void ShowMain()
    {
        Show("menu");
    }

    public void ShowTrials()
    {
        Show("court");
    }

    public void ShowSettings()
    {
        Show("settings");
    }

    public void ShowOptions(int mode)
    {
        Show(mode == 0 ? "alchemy" : mode == 1 ? "arena" : "agility");
    }

    public void ShowHelp()
    {
        Show("help");
    }

    public void OpenVault()
    {
        Show("vault");
    }

    public void OpenHandbook(int section, string returnTo = "menu", bool modeOnly = false)
    {
        handbookReturn = returnTo;
        handbookModeOnly = modeOnly;
        if (handbookTabsRow != null) handbookTabsRow.style.display = modeOnly ? DisplayStyle.None : DisplayStyle.Flex;
        ShowHandbookPage(section);
        HandbookOpen = true;
        Show("handbook");
        if (screens.TryGetValue("handbook", out var screen)) screen.BringToFront();
    }

    private void ShowHandbookPage(int section)
    {
        if (section < 0 || section >= Handbook.Titles.Length) section = 0;
        if (handbookTitle != null) handbookTitle.text = handbookModeOnly ? "Информация о режиме" : "Справочник";
        if (handbookTabs != null)
            for (int i = 0; i < handbookTabs.Length; i++)
                if (handbookTabs[i] != null) handbookTabs[i].EnableInClassList("is-selected", i == section);
        if (handbookScroll == null) return;
        handbookScroll.contentContainer.Clear();
        VisualElement aspect = null;
        foreach (var block in (Handbook.Page(section) ?? "").Split(new[] { "\n\n" }, StringSplitOptions.None))
            HandbookBlock(block, ref aspect);
        handbookScroll.scrollOffset = Vector2.zero;
    }

    private void HandbookBlock(string raw, ref VisualElement aspect)
    {
        string block = (raw ?? "").Trim();
        if (block.Length == 0) return;
        if (block.StartsWith("§ ", StringComparison.Ordinal))
        {
            string rest = block.Substring(2);
            int lineBreak = rest.IndexOf('\n');
            HandbookLine(handbookScroll, lineBreak < 0 ? rest.Trim() : rest.Substring(0, lineBreak).Trim(), "handbook-head");
            aspect = new VisualElement();
            aspect.AddToClassList("handbook-aspect");
            aspect.style.minWidth = 0f;
            aspect.style.width = Length.Percent(100f);
            aspect.style.overflow = Overflow.Hidden;
            handbookScroll.Add(aspect);
            if (lineBreak >= 0) HandbookBlock(rest.Substring(lineBreak + 1), ref aspect);
            return;
        }
        VisualElement parent = aspect != null ? aspect : handbookScroll;
        string[] lines = block.Split('\n');
        bool listed = lines.Length > 0;
        foreach (var rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length == 0) continue;
            if (!line.StartsWith("• ", StringComparison.Ordinal) && !Numbered(line))
            {
                listed = false;
                break;
            }
        }
        if (!listed)
        {
            HandbookLine(parent, block, "handbook-body");
            return;
        }
        foreach (var rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.Length > 0) HandbookLine(parent, line, "handbook-item");
        }
    }

    private static void HandbookLine(VisualElement parent, string text, string style)
    {
        var label = new Label(text);
        label.enableRichText = true;
        label.AddToClassList(style);
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.overflow = Overflow.Hidden;
        label.style.minWidth = 0f;
        label.style.width = Length.Percent(100f);
        parent.Add(label);
    }

    private static bool Numbered(string line)
    {
        if (line.Length < 3 || !char.IsDigit(line[0])) return false;
        int i = 1;
        while (i < line.Length && char.IsDigit(line[i])) i++;
        return i + 1 < line.Length && line[i] == '.' && line[i + 1] == ' ';
    }

    public RectTransform CreateTrialRoot(string name)
    {
        RemoveTrialRoot();
        HideScreens();
        SetBackdropVisible(false);
        hasResult = false;
        CurrentPage = name;
        page = "trial";
        trialRoot = AcademyUi.Rect(hudRoot, name, Vector2.zero, new Vector2(1600, 900));
        trialRoot.gameObject.AddComponent<CanvasGroup>();
        var surround = AcademyUi.Background(trialRoot, "library", 1f);
        surround.color = new Color(0.23f, 0.18f, 0.31f);
        surround.raycastTarget = false;
        surround.rectTransform.sizeDelta = new Vector2(1600, 900);
        return trialRoot;
    }

    public AetherTouchRig TouchRig => touchRig;

    public void ApplyTouchProfile()
    {
        if (root == null) return;
        if (AetherTouch.Active) root.AddToClassList("touch");
        else root.RemoveFromClassList("touch");
    }

    public void AttachTouchControls(int mode, int players)
    {
        DetachTouchControls();
        if (!AetherTouch.Active || hudRoot == null || trialRoot == null || input == null) return;
        var host = new GameObject("Aetheria touch", typeof(RectTransform));
        host.transform.SetParent(hudRoot, false);
        touchRig = host.AddComponent<AetherTouchRig>();
        touchRig.Build(hudRoot.GetComponent<Canvas>(), input, trialRoot, mode, players);
    }

    public void DetachTouchControls()
    {
        if (touchRig == null) return;
        touchRig.SetBlocked(false);
        Destroy(touchRig.gameObject);
        touchRig = null;
        input?.ClearTouch();
    }

    public void SetTouchBlocked(bool blocked)
    {
        touchRig?.SetBlocked(blocked);
    }

    public void AddTrialNavigation(int mode)
    {
        if (trialRoot == null) return;
        if (AetherTouch.Active) return;
        if (mode == 1)
        {
            AcademyUi.Button(trialRoot, "Пауза", new Vector2(60, 424), new Vector2(160, 46), () => OnPause?.Invoke());
            AcademyUi.Button(trialRoot, "Меню", new Vector2(250, 424), new Vector2(200, 46), () => OnMain?.Invoke());
            return;
        }
        AcademyUi.Button(trialRoot, "Пауза", new Vector2(445, 404), new Vector2(180, 53), () => OnPause?.Invoke());
        AcademyUi.Button(trialRoot, "Главное меню", new Vector2(665, 404), new Vector2(220, 53), () => OnMain?.Invoke());
    }

    public void RemoveTrialRoot()
    {
        HidePause();
        DetachTouchControls();
        if (trialRoot == null) return;
        trialRoot.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(trialRoot.gameObject);
        trialRoot = null;
        SetBackdropVisible(true);
    }

    public void ShowPause()
    {
        if (screens.TryGetValue("pause", out var screen) && screen.style.display != DisplayStyle.None) return;
        SetTouchBlocked(true);
        if (trialRoot != null) trialRoot.GetComponent<CanvasGroup>().interactable = false;
        if (pauseVeil == null) pauseVeil = AcademyUi.Rect(hudRoot, "Pause hud veil", Vector2.zero, new Vector2(1600, 900));
        var veil = AcademyUi.Image(pauseVeil, "Pause veil", Vector2.zero, new Vector2(1600, 900), new Color(0.05f, 0.03f, 0.02f, 0.72f));
        veil.raycastTarget = true;
        Show("pause");
        if (screens.TryGetValue("pause", out var panel)) panel.BringToFront();
    }

    public void HidePause()
    {
        SetTouchBlocked(false);
        if (trialRoot != null) trialRoot.GetComponent<CanvasGroup>().interactable = true;
        if (pauseVeil != null)
        {
            pauseVeil.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(pauseVeil.gameObject);
            pauseVeil = null;
        }
        if (screens.TryGetValue("pause", out var screen))
        {
            screen.style.display = DisplayStyle.None;
            screen.AddToClassList("is-hidden");
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void ShowResult(TrialResult result)
    {
        hasResult = true;
        HidePause();
        SetTouchBlocked(true);
        if (trialRoot != null) trialRoot.gameObject.SetActive(false);
        if (resultTitle != null) resultTitle.text = result.Title;
        var seal = root.Q<VisualElement>("result-seal");
        seal.style.backgroundImage = new StyleBackground(AcademyUi.Sprite(
            result.Success ? "orn_victory" : "orn_fracture"));
        seal.parent.EnableInClassList("retry-result", !result.Success);
        root.Q<Label>("result-highlight").text = ModeTitle(resultMode);
        resultBody.text = result.Statistics;
        root.Q<ScrollView>("result-details").scrollOffset = Vector2.zero;
        var next = root.Q<Button>("result-next");
        if (next != null)
        {
            next.text = resultMode == 0 ? "Следующий рецепт" : "Следующий курс";
            next.style.display = resultMode == 1 ? DisplayStyle.None : DisplayStyle.Flex;
        }
        Show("result");
    }

    public bool NotifyTrialResult(int mode, int variant, TrialResult result)
    {
        SetResultTarget(mode, variant);
        ShowResult(result);
        if (mode != 0 || !result.Success) return false;
        var tracks = Tracks();
        var difficulties = Difficulties();
        int index = variant / Math.Max(1, difficulties.Length);
        if (index < 0 || index >= tracks.Count) return false;
        int slot = SlotOf(tracks[index]);
        if (!AlchemyLab.Collect(slot)) return false;
        ShowReward(slot, tracks[index]);
        return true;
    }

    private void ShowReward(int slot, RhythmTrack track)
    {
        if (rewardRoot == null) return;
        if (rewardName != null) rewardName.text = track.Title;
        if (rewardCheer != null) rewardCheer.text = "Зелье «" + track.Title + "» добавлено в хранилище.";
        if (rewardLore != null)
        {
            rewardLore.text = Purpose(track) + "\n" + Lore(track);
            rewardLore.style.whiteSpace = WhiteSpace.Normal;
        }
        var kicker = rewardRoot.Q<Label>("reward-kicker");
        if (kicker != null) kicker.text = "Новое зелье!";
        if (rewardArt != null)
        {
            var sprite = AcademyUi.Sprite("potion_" + slot);
            rewardArt.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
            rewardArt.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
        rewardRoot.style.display = DisplayStyle.Flex;
        rewardRoot.BringToFront();
        Fade(rewardRoot);
    }

    private void BackToResult()
    {
        if (rewardRoot != null) rewardRoot.style.display = DisplayStyle.None;
        if (hasResult) Show("result");
        else Show("alchemy");
    }

    private void SelectVault(int slot, RhythmTrack track)
    {
        bool owned = AlchemyLab.Has(slot);
        if (vaultDetailArt != null)
        {
            var sprite = owned ? AcademyUi.Sprite("potion_" + slot) : null;
            vaultDetailArt.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
            vaultDetailArt.style.unityBackgroundImageTintColor = Color.white;
            vaultDetailArt.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
        }
        var record = BestRecord(track);
        if (vaultDetailTitle != null) vaultDetailTitle.text = owned ? track.Title : "Ещё не сварено";
        if (vaultDetailBody != null)
        {
            vaultDetailBody.text = owned
                ? Purpose(track) + "\n" + Lore(track) + "\nРекорд: " + record.Score + " · точность " +
                  Mathf.RoundToInt(record.Accuracy * 100f) + "% · комбо " + record.Combo
                : "Сварите «" + track.Title + "» на любой сложности — зелье появится на полке.";
        }
    }

    private void RefreshVault()
    {
        var tracks = Tracks();
        int owned = 0;
        for (int i = 0; i < vaultCells.Count && i < tracks.Count; i++)
        {
            int slot = SlotOf(tracks[i]);
            bool has = AlchemyLab.Has(slot);
            if (has) owned++;
            var art = vaultCells[i].Q<VisualElement>("art");
            var sprite = has ? AcademyUi.Sprite("potion_" + slot) : null;
            if (art != null)
            {
                art.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
                art.style.unityBackgroundImageTintColor = has ? Color.white : new Color(0.35f, 0.31f, 0.28f);
                art.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
        if (vaultCount != null) vaultCount.text = "Сварено " + owned + " из " + tracks.Count;
        if (vaultDetailTitle != null) vaultDetailTitle.text = "Выберите зелье";
        if (vaultDetailBody != null) vaultDetailBody.text = "";
        if (vaultDetailArt != null) vaultDetailArt.style.display = DisplayStyle.None;
        VaultOpen = true;
    }

    private void FitVaultShelf()
    {
        if (vaultShelf == null || vaultShelf.parent == null) return;
        float parentWidth = vaultShelf.parent.resolvedStyle.width;
        if (parentWidth < 40f) return;
        float width = Mathf.Min(parentWidth, 980f);
        float height = width * 545f / 819f;
        float limit = vaultShelf.parent.resolvedStyle.height * 0.5f;
        if (limit > 80f && height > limit)
        {
            height = limit;
            width = height * 819f / 545f;
        }
        if (Mathf.Abs(vaultShelf.resolvedStyle.width - width) > 2f) vaultShelf.style.width = width;
        if (Mathf.Abs(vaultShelf.resolvedStyle.height - height) > 2f) vaultShelf.style.height = height;
    }

    private void Show(string key)
    {
        if (!screens.TryGetValue(key, out var screen)) return;
        var outgoing = page != null && page != key && screens.TryGetValue(page, out var previous) ? previous : null;
        HideScreens();
        page = key;
        CurrentPage = Title(key);
        if (key == "vault") RefreshVault();
        else VaultOpen = false;
        if (key == "handbook") HandbookOpen = true;
        else if (key != "pause") HandbookOpen = false;
        if (key != "pause") SetBackdropVisible(true);
        screen.style.display = DisplayStyle.Flex;
        if (key == "settings") BuildSettingsScreen();
        Fade(screen);
        if (outgoing != null && key != "pause" && outgoing.name != "pause-root")
        {
            // A short veil bridges the outgoing screen without keeping its buttons interactive.
            backdropVeil.AddToClassList("changing");
            backdropVeil.schedule.Execute(() => backdropVeil.RemoveFromClassList("changing")).StartingIn(40);
        }
        backdropVeil.EnableInClassList("home-light", key == "menu");
        if (key != "pause") ShowScenery(key);
        FocusFirst(screen);
    }

    private void HideScreens()
    {
        input?.CancelRebind();
        foreach (var pair in screens)
        {
            if (pair.Value == null) continue;
            if (pair.Key == "pause") continue;
            pair.Value.style.display = DisplayStyle.None;
            pair.Value.AddToClassList("is-hidden");
        }
        if (rewardRoot != null) rewardRoot.style.display = DisplayStyle.None;
    }

    private void FocusFirst(VisualElement screen)
    {
        var first = screen.Q<Button>();
        if (first == null || !first.enabledSelf) return;
        screen.schedule.Execute(() =>
        {
            if (first != null && first.panel != null) first.Focus();
        }).StartingIn(40L);
    }

    private static string Title(string key)
    {
        switch (key)
        {
            case "menu": return "Main menu";
            case "court": return "Trial selection";
            case "alchemy": return "Alchemy book";
            case "arena": return "Arena options";
            case "agility": return "Agility track";
            case "settings": return "Settings";
            case "handbook": return "Handbook";
            case "help": return "Help";
            case "support": return "Support";
            case "vault": return "Vault";
            case "brief": return "Brief";
            case "result": return "Results";
            case "pause": return "Paused";
            default: return key;
        }
    }

    private void ShowScenery(string key)
    {
        if (key == "menu" || key == "alchemy" || key == "brief" || key == "result")
        {
            int mode = key == "brief" ? briefMode : resultMode;
            PlayLoop(key == "menu" ? "hearth" : key == "alchemy" || mode == 0 ? "alchemy"
                : mode == 1 ? "bridge" : "ruins");
            return;
        }

        if (currentLoop != null && player != null)
        {
            player.sendFrameReadyEvents = false;
            player.Stop();
        }
        currentLoop = null;
        switch (key)
        {
            case "arena":
            case "agility":
                // Leave a small gutter between the two panoramas to avoid texture bleed.
                backdrop.style.backgroundImage = new StyleBackground(
                    AcademyUi.Illustration("academy_vistas", 3, key == "arena" ? 631 : 4, 1248, 619));
                break;
            case "vault": SetBackdropArt("academy_apothecary"); break;
            case "handbook": SetBackdropArt("library"); break;
            case "help": SetBackdropArt("forest"); break;
            case "settings": SetBackdropArt("academy_observatory"); break;
            case "support": SetBackdropArt("academy_post"); break;
            default: SetBackdropArt("courtyard"); break;
        }
    }

    public bool GoBack()
    {
        switch (page)
        {
            case "court": Show("menu"); return true;
            case "alchemy":
            case "arena":
            case "agility": Show("court"); return true;
            case "brief": Show(handbookReturn); return true;
            case "settings":
            case "support":
            case "help": Show("menu"); return true;
            case "handbook": Show(handbookReturn); return true;
            case "vault": Show("alchemy"); return true;
            case "result": Show(ModeScreen(resultMode)); return true;
            default: return false;
        }
    }

    private static string ModeScreen(int mode)
    {
        if (mode == 1) return "arena";
        return mode == 2 ? "agility" : "alchemy";
    }

    private static void Fade(VisualElement element)
    {
        element.AddToClassList("is-hidden");
        element.schedule.Execute(() => element.RemoveFromClassList("is-hidden")).StartingIn(20L);
    }

    public void FitSafe()
    {
        if (root == null) return;
        int width = Screen.width;
        int height = Screen.height;
        if (width < 2 || height < 2) return;
        var area = Screen.safeArea;
        if (width == lastSafeWidth && height == lastSafeHeight && area == lastSafeArea) return;
        lastSafeArea = area;
        lastSafeWidth = width;
        lastSafeHeight = height;
        float scale = height / 1080f;
        root.style.paddingLeft = Mathf.Max(0f, area.xMin / scale);
        root.style.paddingRight = Mathf.Max(0f, (width - area.xMax) / scale);
        root.style.paddingTop = Mathf.Max(0f, (height - area.yMax) / scale);
        root.style.paddingBottom = Mathf.Max(0f, area.yMin / scale);
    }

    private void SetBackdropVisible(bool visible)
    {
        if (backdrop != null) backdrop.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (backdropVeil != null) backdropVeil.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        backdropVisible = visible;
        if (player == null || !player.isPrepared) return;
        if (visible) player.Play();
        else player.Pause();
    }

    private void SetBackdropArt(string key)
    {
        var still = AcademyUi.Sprite(key);
        if (still != null) backdrop.style.backgroundImage = new StyleBackground(still);
    }

    private void PlayLoop(string name)
    {
        if (currentLoop == name) return;
        currentLoop = name;
        SetBackdropArt(StillKey(name));
        if (player != null) player.Stop();
        var clip = Resources.Load<VideoClip>("Loops/" + name);
        if (clip == null) return;
        if (player == null)
        {
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.frameReady += OnBackdropFrame;
            player.errorReceived += (_, error) => { if (currentLoop != null) SetBackdropArt(StillKey(currentLoop)); };
        }
        // Keep the illustration until the decoder has actually delivered a frame.
        int width = (int)clip.width, height = (int)clip.height;
        if (loopTexture == null || loopTexture.width != width || loopTexture.height != height)
        {
            player.targetTexture = null;
            if (loopTexture != null)
            {
                loopTexture.Release();
                Destroy(loopTexture);
            }
            loopTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            loopTexture.wrapMode = TextureWrapMode.Clamp;
            loopTexture.Create();
        }
        player.clip = clip;
        player.targetTexture = loopTexture;
        player.sendFrameReadyEvents = true;
        player.Play();
    }

    private void OnBackdropFrame(VideoPlayer source, long frame)
    {
        if (currentLoop == null) return;
        source.sendFrameReadyEvents = false;
        backdrop.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(loopTexture));
        if (!backdropVisible) source.Pause();
    }

    private static string StillKey(string loop)
    {
        if (loop == "alchemy") return "alchemy_workshop";
        if (loop == "ruins") return "agility_canyon";
        return loop == "bridge" ? "star_hall" : "courtyard";
    }

    private void Update()
    {
        FitSafe();
        if (page != "menu" || menuTitle == null) return;
        for (int i = 0; i < sparks.Length; i++)
        {
            float t = Mathf.Repeat(Time.unscaledTime * (0.18f + i % 4 * 0.04f) + i * 0.618f, 1f);
            sparks[i].style.translate = new Translate(Mathf.Sin(i + 6f * t) * 18f, -300f * t);
            sparks[i].style.opacity = Mathf.Sin(t * Mathf.PI);
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.1f);
        menuTitle.style.unityTextOutlineWidth = 0.45f + 0.55f * pulse;
        menuTitle.style.unityTextOutlineColor = new Color(1f, 0.9f, 0.58f, 0.4f + 0.45f * pulse);
        menuTitle.style.textShadow = new TextShadow
        {
            offset = Vector2.zero,
            blurRadius = 12f + 16f * pulse,
            color = new Color(0.95f, 0.84f, 0.5f, 0.28f + 0.42f * pulse)
        };
    }

    private void OnDestroy()
    {
        if (player != null) player.Stop();
        if (loopTexture != null)
        {
            loopTexture.Release();
            UnityEngine.Object.Destroy(loopTexture);
        }
        if (panelSettings != null) UnityEngine.Object.Destroy(panelSettings);
    }

    private static string ModeTitle(int index)
    {
        if (index == 0) return "Алхимия";
        return index == 1 ? "Магическая арена" : "Испытание ловкости";
    }

    private static int SlotOf(RhythmTrack track)
    {
        return Mathf.Clamp(track.Order + 1, 1, 10);
    }

    private static List<RhythmTrack> Tracks()
    {
        var list = new List<RhythmTrack>(Resources.LoadAll<RhythmTrack>("Rhythm/Tracks"));
        list.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.PreferenceId, b.PreferenceId));
        return list;
    }

    private static RhythmDifficulty[] Difficulties()
    {
        var list = Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
        Array.Sort(list, (a, b) => a.Index.CompareTo(b.Index));
        return list;
    }

    private static string Lore(RhythmTrack track)
    {
        return PotionLore.TryGetValue(track.PreferenceId, out var text) ? text : track.Title + " — ритмический рецепт академии.";
    }

    private static string Purpose(RhythmTrack track)
    {
        return PotionPurpose.TryGetValue(track.PreferenceId, out var text) ? text : "Учебный рецепт алхимии.";
    }

    private struct Record
    {
        public int Score;
        public float Accuracy;
        public int Combo;
        public string Difficulty;
    }

    private static Record BestRecord(RhythmTrack track)
    {
        Record best = default;
        foreach (var difficulty in Difficulties())
        {
            string key = "aetheria_rhythm_best_" + Uri.EscapeDataString(track.PreferenceId) + "_" + Uri.EscapeDataString(difficulty.PreferenceId);
            int score = PlayerPrefs.GetInt(key, 0);
            if (score <= best.Score) continue;
            best.Score = score;
            best.Difficulty = difficulty.DisplayName;
            best.Accuracy = PlayerPrefs.GetFloat(key + "_accuracy", 0f);
            best.Combo = PlayerPrefs.GetInt(key + "_combo", 0);
        }
        return best;
    }
}
