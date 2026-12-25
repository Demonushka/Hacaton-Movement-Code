using Emblem = AcademyUi.Emblem;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using UnityEngine.Video;

public sealed partial class AcademyShell : MonoBehaviour
{
    public Action OnPlay;
    public Action OnSettings;
    public Action OnExit;
    public Action OnMain;
    public Action OnRetry;
    public Action<int> OnResultBack;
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
        "Выберите стихию и победите наставника.",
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
        "RhythmLeft", "RhythmRight", "Jump", "Guard", "Dodge", "Primary", "Secondary", "Pause"
    };
    private static readonly string[] RebindCaptions =
    {
        "Ритм: левая нота", "Ритм: правая нота", "Прыжок", "Защита", "Уклонение", "Основная атака", "Усиленная атака",
        "Пауза"
    };

    private AetherInput input;
    private UIDocument document;
    private PanelSettings panelSettings;
    private VisualElement root;
    private VisualElement backdrop;
    private AcademyCourtyard courtyard;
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
        courtyard = new AcademyCourtyard(backdrop);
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
        Wire(root.Q<Button>("help-back"), () => GoBack());
        Wire(root.Q<Button>("settings-back"), () => Show("menu"));
        Wire(root.Q<Button>("brief-start"), () => OnStart?.Invoke(0, briefVariant));
        Wire(root.Q<Button>("brief-back"), () => GoBack());
        Wire(root.Q<Button>("support-back"), () => Show("menu"));
        Wire(root.Q<Button>("result-next"), AdvanceTarget);
        Wire(resultRetry, () => OnRetry?.Invoke());
        Wire(root.Q<Button>("result-back"), () => OnResultBack?.Invoke(resultMode));
        Wire(root.Q<Button>("reward-continue"), BackToResult);
        var mail = root.Q<Label>("support-email");
        if (mail != null) mail.RegisterCallback<ClickEvent>(_ => Open("mailto:" + mail.text));
        var telegram = root.Q<Label>("support-telegram");
        if (telegram != null) telegram.RegisterCallback<ClickEvent>(_ => Open("https://t.me/" + (telegram.text ?? "").TrimStart('@')));
        var form = root.Q<Label>("support-form");
        if (form != null) form.RegisterCallback<ClickEvent>(_ => Open(form.text));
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

    // Только алхимия показывает рецепт перед началом. Арена и ловкость запускаются сразу.
    private void ShowRecipe(int variant, string title, RhythmDifficulty difficulty)
    {
        briefVariant = variant;
        handbookReturn = "alchemy";
        if (briefTitle != null) briefTitle.text = title;
        if (briefSituation != null) briefSituation.style.display = DisplayStyle.None;
        if (briefTask != null)
            briefTask.text = difficulty.DisplayName + "   ·   Точность от " +
                Mathf.RoundToInt(difficulty.PassAccuracy * 100f) + "%";
        if (briefControls != null)
            briefControls.text = AetherTouch.Active
                ? "Касание левой или правой половины экрана — ноты двух дорожек, длинную ноту удерживайте. Пауза — кнопка вверху слева."
                : input.Binding("RhythmLeft") + " / ЛКМ / LB — левая дорожка, " + input.Binding("RhythmRight") +
                  " / ПКМ / RB — правая. " + input.Binding("Pause") + " — пауза.";
        Show("brief");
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
        UiKit.Stretch(trialRoot);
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
        AcademyUi.Button(trialRoot, "Пауза", new Vector2(684, 396), new Vector2(184, 64), () => OnPause?.Invoke());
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
        if (page == "pause" && trialRoot != null)
        {
            page = "trial";
            CurrentPage = trialRoot.name;
        }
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
        if (resultMode == 0 && result.Success && resultTarget >= 0 && resultTarget < Tracks().Count)
            seal.style.backgroundImage = new StyleBackground(AcademyUi.Sprite("potion_" + SlotOf(Tracks()[resultTarget])));
        root.Q<Label>("result-highlight").text = resultMode == 0 ? "" : ModeTitle(resultMode);
        resultBody.text = result.Statistics;
        root.Q<ScrollView>("result-details").scrollOffset = Vector2.zero;
        var next = root.Q<Button>("result-next");
        if (next != null)
        {
            next.text = resultMode == 0 ? "Следующий рецепт" : "Следующий курс";
            next.style.display = resultMode == 2 && result.Success ? DisplayStyle.Flex : DisplayStyle.None;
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
        RefreshVault();
        return true;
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
                ? Purpose(track) + "\nЛучшая точность " + Mathf.FloorToInt(record.Accuracy * 100f + 0.0001f) + "%"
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
        if (key == "alchemy") refreshRecipe?.Invoke();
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
        courtyard.style.display = key == "menu" ? DisplayStyle.Flex : DisplayStyle.None;
        backdrop.EnableInClassList("academy-home", key == "menu");
        if (key == "alchemy" || key == "brief")
        {
            PlayLoop("alchemy");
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
            case "result":
                if (resultMode == 0) SetBackdropArt("moon_lab");
                else backdrop.style.backgroundImage = new StyleBackground(
                    AcademyUi.Illustration("trial_endings", 2, resultMode == 1 ? 3 : 630, 1250, 620));
                break;
            case "arena":
            case "agility":
                // Leave a small gutter between the two panoramas to avoid texture bleed.
                backdrop.style.backgroundImage = new StyleBackground(
                    AcademyUi.Illustration("academy_vistas", 3, key == "arena" ? 631 : 4, 1248, 619));
                break;
            case "court": SetBackdropArt("star_hall"); break;
            case "menu": SetBackdropArt("courtyard"); break;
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
            case "agility":
            case "help": Show("court"); return true;
            case "brief": Show(handbookReturn); return true;
            case "settings":
            case "support": Show("menu"); return true;
            case "handbook": Show(handbookReturn); return true;
            case "vault": Show("alchemy"); return true;
            case "result": OnResultBack?.Invoke(resultMode); return true;
            default: return false;
        }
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
        if (page != "menu" || menuTitle == null || !backdropVisible) return;
        courtyard.Animate(Time.unscaledTime);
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
            if (score <= 0 || (best.Score > 0 && PlayerPrefs.GetFloat(key + "_accuracy", 0f) <= best.Accuracy)) continue;
            best.Score = score;
            best.Difficulty = difficulty.DisplayName;
            best.Accuracy = PlayerPrefs.GetFloat(key + "_accuracy", 0f);
            best.Combo = PlayerPrefs.GetInt(key + "_combo", 0);
        }
        return best;
    }
}
