using System;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class GameShell : MonoBehaviour
{
	public bool Ready { get; private set; }

	public Action OnContinue;

	public Action OnNewGame;

	public Action OnCourts;

	public Action OnSettings;

	public Action OnHelp;

	public Action OnSupport;

	public Action<int> OnLevel;

	public Action OnLeave;

	public Action OnRetry;

	public Action OnNext;

	public Action OnResultBack;

	public Action OnReward;

	public Action OnAlchemy;

	public Action OnAgility;

	public Action OnFight;

	public Action OnCourtBack;

	public Action OnLeftHand;

	public Action OnRightHand;

	public Action OnSettingsBack;

	public Action OnHelpBack;

	public Action OnSupportBack;

	public Action OnBriefStart;

	public Action OnBriefBack;

	public Action<int> OnTrackPick;

	public Action OnTrackBack;

	public bool TrackAgility { get; private set; }

	public bool CourtsReady => courtRoot != null;

	public bool SettingsReady => settingsRoot != null;

	public bool HelpReady => helpRoot != null;

	public bool SupportReady => supportRoot != null;

	public bool BriefReady => briefRoot != null;

	private UIDocument document;

	private VisualElement menuRoot;

	private Label menuTitle;

	private VisualElement alchemyRoot;

	private Button continueButton;

	private Button newGameButton;

	private Label blurb;

	private Label readA;

	private Label readB;

	private Label status;

	private VisualElement fillA;

	private VisualElement fillB;

	private readonly Button[] levels = new Button[10];

	private bool menuShown;

	private bool alchemyShown;

	private bool resultShown;

	private bool rewardShown;

	private VisualElement vaultRoot;

	private VisualElement vaultShelf;

	private bool vaultOpen;

	public bool VaultOpen => vaultOpen;

	private VisualElement handbookRoot;

	private Label handbookTitle;

	private ScrollView handbookScroll;

	private Button[] handbookTabs;

	private VisualElement handbookTabsRow;

	private int handbookSection;

	private bool handbookOpen;

	private bool modeInfoOnly;

	public bool HandbookOpen => handbookOpen;

	public void FitSafe()
	{
		if (document == null)
		{
			return;
		}
		VisualElement root = document.rootVisualElement;
		if (root == null)
		{
			return;
		}
		float width = Screen.width;
		float height = Screen.height;
		if (width < 2f || height < 2f)
		{
			return;
		}
		Rect area = Screen.safeArea;
		float scale = height / 1080f;
		root.style.paddingLeft = Mathf.Max(0f, area.xMin / scale);
		root.style.paddingRight = Mathf.Max(0f, (width - area.xMax) / scale);
		root.style.paddingTop = Mathf.Max(0f, (height - area.yMax) / scale);
		root.style.paddingBottom = Mathf.Max(0f, area.yMin / scale);
	}

	private Label vaultCount;

	private Label vaultDetailTitle;

	private Label vaultDetailBody;

	private VisualElement vaultDetailArt;

	private readonly Button[] vaultCells = new Button[10];

	private VisualElement courtRoot;

	private bool courtsShown;

	private VisualElement settingsRoot;

	private VisualElement helpRoot;

	private VisualElement supportRoot;

	private VisualElement briefRoot;

	private Label briefTitle;

	private Label briefSituation;

	private Label briefTask;

	private bool briefShown;

	private Button handLeft;

	private Button handRight;

	private bool settingsShown;

	private bool helpShown;

	private bool supportShown;

	private Label supportForm;

	private Label supportTelegram;

	private VisualElement trackRoot;

	private Label trackTitle;

	private Label trackNote;

	private readonly Button[] trackButtons = new Button[10];

	private bool trackShown;

	private ChannelAccess access;

	private VisualElement accessRoot;

	private Label accessLine;

	private Label accessLive;

	private Slider sensA;

	private Slider sensB;

	private Slider floor;

	private Slider smooth;

	private Slider release;

	private Button guideToggle;

	private Button hintToggle;

	private Button errorToggle;

	private Button confirmCalibration;

	private bool accessShown;

	private VisualElement resultRoot;

	private Label resultTitle;

	private Label resultBody;

	private Button resultNext;

	private Button resultRetry;

	private VisualElement rewardRoot;

	private Label rewardName;

	private Label rewardCheer;

	private Label rewardLore;

	private VisualElement rewardArt;

	public void Build()
	{
		PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
		ThemeStyleSheet themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/UnityDefaultRuntimeTheme");
		if (themeStyleSheet != null)
		{
			panelSettings.themeStyleSheet = themeStyleSheet;
		}
		panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
		panelSettings.referenceResolution = new Vector2Int(1920, 1080);
		panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
		panelSettings.match = 1f;
		panelSettings.sortingOrder = 40f;
		panelSettings.clearColor = false;
		document = base.gameObject.AddComponent<UIDocument>();
		document.panelSettings = panelSettings;
		document.sortingOrder = 40f;
		VisualElement rootVisualElement = document.rootVisualElement;
		rootVisualElement.pickingMode = PickingMode.Ignore;
		rootVisualElement.style.flexGrow = 1f;
		Font font = Resources.Load<Font>("Fonts/UiCyrillic");
		if (font != null)
		{
			rootVisualElement.style.unityFontDefinition = FontDefinition.FromFont(font);
		}
		VisualTreeAsset visualTreeAsset = Resources.Load<VisualTreeAsset>("UI/MainMenu");
		VisualTreeAsset visualTreeAsset2 = Resources.Load<VisualTreeAsset>("UI/AlchemyMap");
		if (visualTreeAsset == null || visualTreeAsset2 == null)
		{
			Ready = false;
			document.enabled = false;
			Debug.LogWarning("GameShell: UXML ещё не импортирован, на экране остаётся прежнее меню.");
			return;
		}
		visualTreeAsset.CloneTree(rootVisualElement);
		visualTreeAsset2.CloneTree(rootVisualElement);
		VisualTreeAsset courtTree = Resources.Load<VisualTreeAsset>("UI/CourtMap");
		if (courtTree != null)
		{
			courtTree.CloneTree(rootVisualElement);
		}
		VisualTreeAsset settingsTree = Resources.Load<VisualTreeAsset>("UI/Settings");
		if (settingsTree != null)
		{
			settingsTree.CloneTree(rootVisualElement);
		}
		VisualTreeAsset helpTree = Resources.Load<VisualTreeAsset>("UI/Help");
		if (helpTree != null)
		{
			helpTree.CloneTree(rootVisualElement);
		}
		VisualTreeAsset supportTree = Resources.Load<VisualTreeAsset>("UI/Support");
		if (supportTree != null)
		{
			supportTree.CloneTree(rootVisualElement);
		}
		VisualTreeAsset briefTree = Resources.Load<VisualTreeAsset>("UI/Brief");
		if (briefTree != null)
		{
			briefTree.CloneTree(rootVisualElement);
		}
		VisualTreeAsset visualTreeAsset3 = Resources.Load<VisualTreeAsset>("UI/AlchemyResult");
		if (visualTreeAsset3 != null)
		{
			visualTreeAsset3.CloneTree(rootVisualElement);
		}
		else
		{
			BuildResultFallback(rootVisualElement);
		}
		menuRoot = rootVisualElement.Q<VisualElement>("menu-root");
		menuTitle = rootVisualElement.Q<Label>("menu-title");
		alchemyRoot = rootVisualElement.Q<VisualElement>("alchemy-root");
		if (menuRoot != null)
		{
			menuRoot.pickingMode = PickingMode.Ignore;
		}
		if (alchemyRoot != null)
		{
			alchemyRoot.pickingMode = PickingMode.Ignore;
		}
		continueButton = rootVisualElement.Q<Button>("continue");
		if (continueButton != null)
		{
			continueButton.style.display = DisplayStyle.None;
		}
		newGameButton = rootVisualElement.Q<Button>("new-game");
		Wire(newGameButton, () => OnNewGame?.Invoke());
		Button courts = rootVisualElement.Q<Button>("courts");
		if (courts != null)
		{
			courts.style.display = DisplayStyle.None;
		}
		Wire(rootVisualElement.Q<Button>("settings"), () => OnSettings?.Invoke());
		Wire(rootVisualElement.Q<Button>("help"), () => OpenHandbook(0));
		Wire(rootVisualElement.Q<Button>("support"), () => OnSupport?.Invoke());
		Wire(rootVisualElement.Q<Button>("alchemy-help"), () => OpenModeInfo(1));
		Wire(rootVisualElement.Q<Button>("leave"), () => OnLeave?.Invoke());
		Wire(rootVisualElement.Q<Button>("vault"), OpenVault);
		BuildVault(rootVisualElement);
		BuildHandbook(rootVisualElement);
		courtRoot = rootVisualElement.Q<VisualElement>("court-root");
		if (courtRoot != null)
		{
			courtRoot.pickingMode = PickingMode.Ignore;
			courtRoot.style.display = DisplayStyle.None;
		}
		Wire(rootVisualElement.Q<Button>("court-alchemy"), () => OnAlchemy?.Invoke());
		Wire(rootVisualElement.Q<Button>("court-agility"), () => OnAgility?.Invoke());
		Wire(rootVisualElement.Q<Button>("court-fight"), () => OnFight?.Invoke());
		Wire(rootVisualElement.Q<Button>("court-back"), () => OnCourtBack?.Invoke());
		settingsRoot = rootVisualElement.Q<VisualElement>("settings-root");
		helpRoot = rootVisualElement.Q<VisualElement>("help-root");
		supportRoot = rootVisualElement.Q<VisualElement>("support-root");
		if (settingsRoot != null)
		{
			settingsRoot.pickingMode = PickingMode.Ignore;
			settingsRoot.style.display = DisplayStyle.None;
		}
		if (helpRoot != null)
		{
			helpRoot.pickingMode = PickingMode.Ignore;
			helpRoot.style.display = DisplayStyle.None;
		}
		if (supportRoot != null)
		{
			supportRoot.pickingMode = PickingMode.Ignore;
			supportRoot.style.display = DisplayStyle.None;
		}
		handLeft = rootVisualElement.Q<Button>("hand-left");
		handRight = rootVisualElement.Q<Button>("hand-right");
		Wire(handLeft, () => OnLeftHand?.Invoke());
		Wire(handRight, () => OnRightHand?.Invoke());
		Wire(rootVisualElement.Q<Button>("settings-back"), () => OnSettingsBack?.Invoke());
		Wire(rootVisualElement.Q<Button>("access-open"), () => ShowAccess(true));
		Wire(rootVisualElement.Q<Button>("help-back"), () => OnHelpBack?.Invoke());
		Wire(rootVisualElement.Q<Button>("support-back"), () => OnSupportBack?.Invoke());
		supportForm = rootVisualElement.Q<Label>("support-form");
		supportTelegram = rootVisualElement.Q<Label>("support-telegram");
		if (supportForm != null)
		{
			supportForm.RegisterCallback<ClickEvent>(delegate
			{
				if (!string.IsNullOrEmpty(supportForm.text))
				{
					Application.OpenURL(supportForm.text);
				}
			});
		}
		if (supportTelegram != null)
		{
			supportTelegram.RegisterCallback<ClickEvent>(delegate
			{
				string handle = supportTelegram.text?.TrimStart('@');
				if (!string.IsNullOrEmpty(handle))
				{
					Application.OpenURL("https://t.me/" + handle);
				}
			});
		}
		briefRoot = rootVisualElement.Q<VisualElement>("brief-root");
		briefTitle = rootVisualElement.Q<Label>("brief-title");
		briefSituation = rootVisualElement.Q<Label>("brief-situation");
		briefTask = rootVisualElement.Q<Label>("brief-task");
		if (briefRoot != null)
		{
			briefRoot.pickingMode = PickingMode.Ignore;
			briefRoot.style.display = DisplayStyle.None;
		}
		Wire(rootVisualElement.Q<Button>("brief-start"), () => OnBriefStart?.Invoke());
		Wire(rootVisualElement.Q<Button>("brief-back"), () => OnBriefBack?.Invoke());
		blurb = rootVisualElement.Q<Label>("alchemy-blurb");
		readA = rootVisualElement.Q<Label>("read-a");
		readB = rootVisualElement.Q<Label>("read-b");
		status = rootVisualElement.Q<Label>("channel-status");
		fillA = rootVisualElement.Q<VisualElement>("fill-a");
		fillB = rootVisualElement.Q<VisualElement>("fill-b");
		VisualElement channels = rootVisualElement.Q<VisualElement>("channels");
		if (channels != null)
		{
			channels.style.display = DisplayStyle.None;
		}
		resultRoot = rootVisualElement.Q<VisualElement>("result-root");
		resultTitle = rootVisualElement.Q<Label>("result-title");
		resultBody = rootVisualElement.Q<Label>("result-body");
		resultNext = rootVisualElement.Q<Button>("result-next");
		resultRetry = rootVisualElement.Q<Button>("result-retry");
		Wire(resultNext, () => OnNext?.Invoke());
		Wire(resultRetry, () => OnRetry?.Invoke());
		Wire(rootVisualElement.Q<Button>("result-back"), () => OnResultBack?.Invoke());
		if (resultRoot != null)
		{
			resultRoot.pickingMode = PickingMode.Ignore;
			resultRoot.style.display = DisplayStyle.None;
		}
		BindReward(rootVisualElement);
		for (int i = 1; i <= 10; i++)
		{
			int index = i;
			Button button = rootVisualElement.Q<Button>("level-" + i);
			levels[i - 1] = button;
			if (button == null)
			{
				continue;
			}
			button.clicked += () =>
			{
				if (AlchemyLab.LevelOpen(index))
				{
					OnLevel?.Invoke(index);
				}
			};
			button.RegisterCallback<PointerEnterEvent>(delegate
			{
				if (button.enabledSelf)
				{
					MarkCurrent(button);
				}
			});
		}
		if (menuRoot != null)
		{
			menuRoot.style.display = DisplayStyle.None;
		}
		if (alchemyRoot != null)
		{
			alchemyRoot.style.display = DisplayStyle.None;
		}
		BuildTrack(rootVisualElement);
		BuildAccess(rootVisualElement);
		Ready = menuRoot != null && alchemyRoot != null;
	}

	public void ShowMenu(bool show, bool canContinue)
	{
		if (!Ready || menuRoot == null)
		{
			return;
		}
		if (continueButton != null)
		{
			continueButton.style.display = DisplayStyle.None;
		}
		if (newGameButton != null)
		{
			newGameButton.text = "Играть";
			newGameButton.EnableInClassList("shell-button-primary", true);
		}
		menuRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (show && !menuShown)
		{
			Fade(menuRoot);
		}
		menuShown = show;
	}

	public void ShowCourts(bool show)
	{
		if (!Ready || courtRoot == null)
		{
			return;
		}
		courtRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (show && !courtsShown)
		{
			Fade(courtRoot);
		}
		courtsShown = show;
	}

	public void ShowSettings(bool show)
	{
		if (!Ready || settingsRoot == null)
		{
			return;
		}
		settingsRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (show && !settingsShown)
		{
			Fade(settingsRoot);
		}
		settingsShown = show;
	}

	public void ShowHelp(bool show)
	{
		if (!Ready || helpRoot == null)
		{
			return;
		}
		helpRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (show && !helpShown)
		{
			Fade(helpRoot);
		}
		helpShown = show;
	}

	public void ShowSupport(bool show)
	{
		if (!Ready || supportRoot == null)
		{
			return;
		}
		supportRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (show && !supportShown)
		{
			Fade(supportRoot);
		}
		supportShown = show;
	}

	public void ShowBrief(string title, string situation, string task)
	{
		if (!Ready || briefRoot == null)
		{
			return;
		}
		if (briefTitle != null)
		{
			briefTitle.text = title ?? "";
		}
		if (briefSituation != null)
		{
			briefSituation.text = situation ?? "";
		}
		if (briefTask != null)
		{
			briefTask.text = task ?? "";
		}
		briefRoot.style.display = DisplayStyle.Flex;
		if (!briefShown)
		{
			Fade(briefRoot);
		}
		briefShown = true;
	}

	public void ShowTrack(string title, string note, string[] lines, int done, bool agility)
	{
		if (!Ready || trackRoot == null)
		{
			return;
		}
		TrackAgility = agility;
		if (trackTitle != null)
		{
			trackTitle.text = title ?? "";
		}
		if (trackNote != null)
		{
			trackNote.text = note ?? "";
			trackNote.style.display = string.IsNullOrEmpty(note) ? DisplayStyle.None : DisplayStyle.Flex;
		}
		for (int i = 0; i < trackButtons.Length; i++)
		{
			Button button = trackButtons[i];
			if (button == null)
			{
				continue;
			}
			bool open = i <= done;
			button.SetEnabled(open);
			button.text = (i + 1).ToString();
			button.EnableInClassList("done", i < done);
			button.EnableInClassList("locked", !open);
		}
		trackRoot.style.display = DisplayStyle.Flex;
		if (!trackShown)
		{
			Fade(trackRoot);
		}
		trackShown = true;
	}

	public void HideTrack()
	{
		if (trackRoot == null)
		{
			return;
		}
		trackRoot.style.display = DisplayStyle.None;
		trackShown = false;
	}

	private void BuildTrack(VisualElement root)
	{
		trackRoot = new VisualElement();
		trackRoot.name = "track-root";
		trackRoot.AddToClassList("screen");
		trackRoot.pickingMode = PickingMode.Ignore;
		trackRoot.style.display = DisplayStyle.None;
		VisualElement stack = new VisualElement();
		stack.AddToClassList("card-stack");
		stack.AddToClassList("track-stack");
		VisualElement card = new VisualElement();
		card.AddToClassList("menu-card");
		trackTitle = new Label();
		trackTitle.AddToClassList("title");
		trackNote = new Label();
		trackNote.AddToClassList("subtitle");
		card.Add(trackTitle);
		card.Add(trackNote);
		Label trainHead = new Label("Тренировка");
		trainHead.AddToClassList("section");
		VisualElement lessons = new VisualElement();
		lessons.AddToClassList("level-row");
		Label freeHead = new Label("Свободные");
		freeHead.AddToClassList("section");
		VisualElement trials = new VisualElement();
		trials.AddToClassList("level-grid");
		for (int i = 0; i < trackButtons.Length; i++)
		{
			int index = i;
			Button button = new Button();
			button.AddToClassList("level-cell");
			if (i < 3)
			{
				button.AddToClassList("training");
			}
			button.clicked += () =>
			{
				OnTrackPick?.Invoke(index);
			};
			trackButtons[i] = button;
			if (i < 3)
			{
				lessons.Add(button);
			}
			else
			{
				trials.Add(button);
			}
		}
		Button back = new Button { text = "Назад" };
		back.AddToClassList("shell-button");
		back.clicked += () =>
		{
			OnTrackBack?.Invoke();
		};
		Button trackHelp = new Button { text = "Информация о режиме" };
		trackHelp.AddToClassList("shell-button");
		trackHelp.clicked += () => OpenModeInfo(TrackAgility ? 2 : 3);
		card.Add(trainHead);
		card.Add(lessons);
		card.Add(freeHead);
		card.Add(trials);
		card.Add(trackHelp);
		card.Add(back);
		stack.Add(card);
		trackRoot.Add(stack);
		root.Add(trackRoot);
	}

	public void Attach(ChannelAccess source)
	{
		access = source;
		RefreshAccess();
	}

	public void ShowAccess(bool show)
	{
		if (accessRoot == null)
		{
			return;
		}
		accessRoot.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
		if (show)
		{
			if (settingsRoot != null)
			{
				settingsRoot.style.display = DisplayStyle.None;
			}
			RefreshAccess();
			if (!accessShown)
			{
				Fade(accessRoot);
			}
		}
		accessShown = show;
	}

	public void HideAccess()
	{
		if (access != null)
		{
			access.Abort();
		}
		ShowAccess(false);
	}

	public void RefreshAccess()
	{
		if (access == null || accessLine == null)
		{
			return;
		}
		accessLine.text = access.Line;
		if (accessLive != null)
		{
			accessLive.text = "Датчик A " + ChannelAccess.Percent(access.RawA) + "   B " + ChannelAccess.Percent(access.RawB) + "\nИгра видит A " + ChannelAccess.Percent(access.A) + "   B " + ChannelAccess.Percent(access.B);
		}
		SetSlider(sensA, access.SensA);
		SetSlider(sensB, access.SensB);
		SetSlider(floor, access.Floor);
		SetSlider(smooth, access.Smooth);
		SetSlider(release, access.Release);
		if (guideToggle != null)
		{
			guideToggle.text = (access.JumpGuide ? "Вкл. " : "Выкл. ") + "Дуга прыжка и края посадки";
		}
		if (hintToggle != null)
		{
			hintToggle.text = (access.FightHints ? "Вкл. " : "Выкл. ") + "Подробные знаки в бою";
		}
		if (errorToggle != null)
		{
			errorToggle.text = (access.ErrorDetail ? "Вкл. " : "Выкл. ") + "Подробные причины ошибок";
		}
		if (confirmCalibration != null)
		{
			confirmCalibration.SetEnabled(access.CanConfirm);
		}
	}

	private void BuildAccess(VisualElement root)
	{
		accessRoot = new VisualElement();
		accessRoot.name = "access-root";
		accessRoot.AddToClassList("screen");
		accessRoot.pickingMode = PickingMode.Ignore;
		accessRoot.style.display = DisplayStyle.None;
		VisualElement stack = new VisualElement();
		stack.AddToClassList("card-stack");
		stack.style.width = 640;
		VisualElement card = new VisualElement();
		card.AddToClassList("menu-card");
		Label title = new Label("Доступность");
		title.AddToClassList("title");
		Label note = new Label("Меняет только чтение каналов и подсказки. Рецепты, маршруты, бой и сохранения не трогает.");
		note.AddToClassList("subtitle");
		note.style.whiteSpace = WhiteSpace.Normal;
		card.Add(title);
		card.Add(note);
		accessLine = new Label();
		accessLine.style.whiteSpace = WhiteSpace.Normal;
		accessLine.style.fontSize = 24;
		accessLine.style.color = new Color(0.96f, 0.9f, 0.74f);
		accessLine.style.marginBottom = 6;
		card.Add(accessLine);
		accessLive = new Label();
		accessLive.style.whiteSpace = WhiteSpace.Normal;
		accessLive.style.fontSize = 24;
		accessLive.style.color = new Color(0.9f, 0.82f, 0.62f);
		card.Add(accessLive);
		ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
		scroll.style.maxHeight = 520;
		scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
		scroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
		scroll.Add(Caption("Чувствительность A. Выше — легче дойти до полного сжатия. Стандарт 100%."));
		sensA = AddSlider(scroll, 0.6f, 1.8f, 1f, value =>
		{
			if (access == null) return;
			access.SensA = value;
			access.Save();
		});
		scroll.Add(Caption("Чувствительность B. То же для раскрытия. Стандарт 100%."));
		sensB = AddSlider(scroll, 0.6f, 1.8f, 1f, value =>
		{
			if (access == null) return;
			access.SensB = value;
			access.Save();
		});
		scroll.Add(Caption("Нижний порог шума. Ниже него канал для игры равен нулю. Стандарт 0%. На силу прыжка и окна боя не влияет."));
		floor = AddSlider(scroll, 0f, 0.2f, 0f, value =>
		{
			if (access == null) return;
			access.Floor = value;
			access.Save();
		});
		scroll.Add(Caption("Сглаживание. 0 — без дополнительной задержки. Выше — меньше случайных скачков."));
		smooth = AddSlider(scroll, 0f, 12f, 0f, value =>
		{
			if (access == null) return;
			access.Smooth = value;
			access.Save();
		});
		scroll.Add(Caption("Порог отпускания в ловкости. Новый прыжок после опускания канала ниже этой отметки. Стандарт 12%. Прыжок сам не начнётся, пока канал удерживают."));
		release = AddSlider(scroll, 0.05f, 0.32f, 0.12f, value =>
		{
			if (access == null) return;
			access.Release = value;
			access.Save();
		});
		guideToggle = Toggle("Выкл. Дуга прыжка и края посадки", () =>
		{
			if (access == null) return;
			access.JumpGuide = !access.JumpGuide;
			access.Save();
			RefreshAccess();
		});
		hintToggle = Toggle("Вкл. Подробные знаки в бою", () =>
		{
			if (access == null) return;
			access.FightHints = !access.FightHints;
			access.Save();
			RefreshAccess();
		});
		errorToggle = Toggle("Вкл. Подробные причины ошибок", () =>
		{
			if (access == null) return;
			access.ErrorDetail = !access.ErrorDetail;
			access.Save();
			RefreshAccess();
		});
		scroll.Add(guideToggle);
		scroll.Add(hintToggle);
		scroll.Add(errorToggle);
		Button begin = new Button { text = "Калибровка" };
		begin.AddToClassList("shell-button");
		begin.clicked += () =>
		{
			access?.Begin();
			RefreshAccess();
		};
		confirmCalibration = new Button { text = "Подтвердить диапазон" };
		confirmCalibration.AddToClassList("shell-button");
		confirmCalibration.clicked += () =>
		{
			access?.Confirm();
			RefreshAccess();
		};
		Button again = new Button { text = "Повторить калибровку" };
		again.AddToClassList("shell-button");
		again.clicked += () =>
		{
			access?.Begin();
			RefreshAccess();
		};
		Button reset = new Button { text = "Вернуть стандарт" };
		reset.AddToClassList("shell-button");
		reset.clicked += () =>
		{
			access?.ResetDefaults();
			RefreshAccess();
		};
		scroll.Add(begin);
		scroll.Add(confirmCalibration);
		scroll.Add(again);
		scroll.Add(reset);
		card.Add(scroll);
		Button back = new Button { text = "К настройкам" };
		back.AddToClassList("shell-button");
		back.clicked += () =>
		{
			access?.Abort();
			ShowAccess(false);
			if (settingsRoot != null)
			{
				settingsRoot.style.display = DisplayStyle.Flex;
			}
		};
		card.Add(back);
		stack.Add(card);
		accessRoot.Add(stack);
		root.Add(accessRoot);
	}

	private static Label Caption(string text)
	{
		Label label = new Label(text);
		label.style.whiteSpace = WhiteSpace.Normal;
		label.style.fontSize = 22;
		label.style.color = new Color(0.93f, 0.86f, 0.7f);
		label.style.marginTop = 8;
		return label;
	}

	private static Slider AddSlider(ScrollView parent, float min, float max, float value, Action<float> changed)
	{
		Slider slider = new Slider(min, max);
		slider.lowValue = min;
		slider.highValue = max;
		slider.SetValueWithoutNotify(value);
		slider.style.height = 28;
		slider.style.marginTop = 4;
		slider.RegisterValueChangedCallback(evt => changed(evt.newValue));
		parent.Add(slider);
		return slider;
	}

	private static Button Toggle(string text, Action click)
	{
		Button button = new Button { text = text };
		button.AddToClassList("shell-button");
		button.clicked += click;
		return button;
	}

	private static void SetSlider(Slider slider, float value)
	{
		if (slider != null)
		{
			slider.SetValueWithoutNotify(value);
		}
	}

	public void HideBrief()
	{
		if (briefRoot == null)
		{
			return;
		}
		briefRoot.style.display = DisplayStyle.None;
		briefShown = false;
	}

	public void SetHand(bool right)
	{
		if (handLeft != null)
		{
			handLeft.EnableInClassList("is-selected", !right);
		}
		if (handRight != null)
		{
			handRight.EnableInClassList("is-selected", right);
		}
	}

	public void ShowAlchemy(bool show, string text)
	{
		if (!Ready || alchemyRoot == null)
		{
			return;
		}
		if (show && blurb != null)
		{
			blurb.text = text ?? "";
			blurb.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
		}
		alchemyRoot.style.display = (show ? DisplayStyle.Flex : DisplayStyle.None);
		if (!show)
		{
			HideVault();
		}
		if (show && !alchemyShown)
		{
			RefreshLevels();
			Fade(alchemyRoot);
		}
		alchemyShown = show;
	}

	public void ShowResult(bool success, string title, string body, bool canNext)
	{
		if (!Ready || resultRoot == null)
		{
			return;
		}
		if (resultTitle != null)
		{
			resultTitle.text = title ?? "";
		}
		if (resultBody != null)
		{
			resultBody.text = body ?? "";
		}
		if (resultNext != null)
		{
			resultNext.style.display = (canNext ? DisplayStyle.Flex : DisplayStyle.None);
		}
		if (resultRetry != null)
		{
			resultRetry.text = (success ? "Ещё раз" : "Повторить попытку");
		}
		resultRoot.style.display = DisplayStyle.Flex;
		if (!resultShown)
		{
			Fade(resultRoot);
		}
		resultShown = true;
	}

	public void HideResult()
	{
		if (resultRoot == null)
		{
			return;
		}
		resultRoot.style.display = DisplayStyle.None;
		resultShown = false;
	}

	public void ShowReward(int potion)
	{
		if (!Ready || rewardRoot == null)
		{
			return;
		}
		int index = Mathf.Clamp(potion, 1, 10);
		string name = AlchemyLab.PotionName(index);
		if (rewardName != null)
		{
			rewardName.text = name;
		}
		if (rewardCheer != null)
		{
			rewardCheer.text = "Новое зелье добавлено в хранилище.";
		}
		Label kicker = rewardRoot.Q<Label>("reward-kicker");
		if (kicker != null)
		{
			kicker.text = "Новое зелье!";
		}
		if (rewardLore != null)
		{
			rewardLore.text = "";
			rewardLore.style.display = DisplayStyle.None;
		}
		HideVault();
		if (rewardArt != null)
		{
			Sprite sprite = Resources.Load<Sprite>("Art/potion_" + index);
			rewardArt.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
			rewardArt.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
		}
		rewardRoot.style.display = DisplayStyle.Flex;
		if (!rewardShown)
		{
			Fade(rewardRoot);
		}
		rewardShown = true;
	}

	public void HideReward()
	{
		if (rewardRoot == null || !rewardShown)
		{
			return;
		}
		rewardRoot.AddToClassList("is-hidden");
		rewardShown = false;
		rewardRoot.schedule.Execute(() =>
		{
			if (!rewardShown && rewardRoot != null)
			{
				rewardRoot.style.display = DisplayStyle.None;
			}
		}).StartingIn(220L);
	}

	private void BindReward(VisualElement root)
	{
		rewardRoot = root.Q<VisualElement>("reward-root");
		if (rewardRoot == null)
		{
			rewardRoot = BuildReward(root);
		}
		rewardName = rewardRoot.Q<Label>("reward-name");
		rewardCheer = rewardRoot.Q<Label>("reward-cheer");
		rewardLore = rewardRoot.Q<Label>("reward-lore");
		rewardArt = rewardRoot.Q<VisualElement>("reward-art");
		Wire(rewardRoot.Q<Button>("reward-continue"), () => OnReward?.Invoke());
		rewardRoot.pickingMode = PickingMode.Ignore;
		rewardRoot.style.display = DisplayStyle.None;
		rewardShown = false;
	}

	private static VisualElement BuildReward(VisualElement root)
	{
		VisualElement screen = new VisualElement();
		screen.name = "reward-root";
		screen.AddToClassList("screen");
		screen.pickingMode = PickingMode.Ignore;
		VisualElement veil = new VisualElement();
		veil.AddToClassList("reward-veil");
		veil.pickingMode = PickingMode.Position;
		VisualElement stack = new VisualElement();
		stack.AddToClassList("card-stack");
		stack.AddToClassList("reward-stack");
		VisualElement shadow = new VisualElement();
		shadow.AddToClassList("card-shadow");
		shadow.pickingMode = PickingMode.Ignore;
		VisualElement card = new VisualElement();
		card.AddToClassList("menu-card");
		VisualElement well = new VisualElement();
		well.AddToClassList("card-well");
		Label kicker = new Label("Новое зелье!");
		kicker.name = "reward-kicker";
		kicker.AddToClassList("reward-kicker");
		VisualElement art = new VisualElement();
		art.name = "reward-art";
		art.AddToClassList("reward-art");
		art.pickingMode = PickingMode.Ignore;
		Label name = new Label();
		name.name = "reward-name";
		name.AddToClassList("title");
		name.AddToClassList("alchemy-title");
		Label cheer = new Label();
		cheer.name = "reward-cheer";
		cheer.AddToClassList("subtitle");
		Label lore = new Label();
		lore.name = "reward-lore";
		lore.AddToClassList("reward-lore");
		VisualElement rule = new VisualElement();
		rule.AddToClassList("rule");
		rule.pickingMode = PickingMode.Ignore;
		Button button = new Button { text = "Дальше" };
		button.name = "reward-continue";
		button.AddToClassList("shell-button");
		button.AddToClassList("shell-button-primary");
		well.Add(kicker);
		well.Add(art);
		well.Add(name);
		well.Add(cheer);
		well.Add(lore);
		well.Add(rule);
		well.Add(button);
		card.Add(well);
		stack.Add(shadow);
		stack.Add(card);
		screen.Add(veil);
		screen.Add(stack);
		root.Add(screen);
		return screen;
	}

	public void SetChannels(float channelA, float channelB, string line)
	{
		if (!Ready)
		{
			return;
		}
		SetFill(fillA, readA, channelA);
		SetFill(fillB, readB, channelB);
		if (status != null && status.text != line)
		{
			status.text = line ?? "";
		}
	}

	private void RefreshLevels()
	{
		for (int i = 1; i <= levels.Length; i++)
		{
			Button button = levels[i - 1];
			if (button == null)
			{
				continue;
			}
			bool flag = AlchemyLab.LevelOpen(i);
			bool flag2 = AlchemyLab.Has(i);
			button.SetEnabled(flag);
			button.text = i.ToString();
			button.EnableInClassList("done", flag2);
			button.EnableInClassList("locked", !flag);
			button.RemoveFromClassList("is-current");
		}
	}

	private void MarkCurrent(Button button)
	{
		for (int i = 0; i < levels.Length; i++)
		{
			if (levels[i] != null)
			{
				levels[i].EnableInClassList("is-current", levels[i] == button);
			}
		}
	}

	private static void SetFill(VisualElement fill, Label read, float value)
	{
		float num = Mathf.Clamp01(value);
		if (fill != null)
		{
			fill.style.height = Length.Percent(num * 100f);
		}
		if (read != null)
		{
			read.text = Mathf.RoundToInt(num * 100f) + "%";
		}
	}

	private static void BuildResultFallback(VisualElement root)
	{
		VisualElement visualElement = new VisualElement();
		visualElement.name = "result-root";
		visualElement.AddToClassList("screen");
		visualElement.pickingMode = PickingMode.Ignore;
		VisualElement visualElement2 = new VisualElement();
		visualElement2.AddToClassList("card-stack");
		VisualElement visualElement3 = new VisualElement();
		visualElement3.AddToClassList("menu-card");
		Label label = new Label();
		label.name = "result-title";
		label.AddToClassList("title");
		label.AddToClassList("alchemy-title");
		Label label2 = new Label();
		label2.name = "result-body";
		label2.AddToClassList("subtitle");
		Button button = new Button { text = "Следующий уровень" };
		button.name = "result-next";
		button.AddToClassList("shell-button");
		button.AddToClassList("shell-button-primary");
		Button button2 = new Button { text = "Ещё раз" };
		button2.name = "result-retry";
		button2.AddToClassList("shell-button");
		Button button3 = new Button { text = "К уровням" };
		button3.name = "result-back";
		button3.AddToClassList("shell-button");
		visualElement3.Add(label);
		visualElement3.Add(label2);
		visualElement3.Add(button);
		visualElement3.Add(button2);
		visualElement3.Add(button3);
		visualElement2.Add(visualElement3);
		visualElement.Add(visualElement2);
		root.Add(visualElement);
	}

	private void BuildVault(VisualElement root)
	{
		VisualElement screen = new VisualElement();
		screen.name = "vault-root";
		screen.AddToClassList("screen");
		screen.AddToClassList("vault-screen");
		screen.pickingMode = PickingMode.Position;
		VisualElement column = new VisualElement();
		column.AddToClassList("vault-column");
		Label title = new Label("Хранилище");
		title.AddToClassList("title");
		title.AddToClassList("alchemy-title");
		vaultCount = new Label();
		vaultCount.AddToClassList("subtitle");
		vaultShelf = new VisualElement();
		vaultShelf.AddToClassList("vault-shelf");
		vaultShelf.pickingMode = PickingMode.Ignore;
		Sprite shelfSprite = Resources.Load<Sprite>("Art/potion_shelf");
		if (shelfSprite != null)
		{
			vaultShelf.style.backgroundImage = new StyleBackground(shelfSprite);
		}
		for (int i = 1; i <= 10; i++)
		{
			int potion = i;
			int col = (i - 1) % 5;
			Button cell = new Button();
			cell.AddToClassList("vault-slot");
			cell.AddToClassList(i <= 5 ? "vault-slot-top" : "vault-slot-bot");
			cell.AddToClassList("vault-col-" + col);
			VisualElement art = new VisualElement();
			art.name = "art";
			art.AddToClassList("vault-slot-art");
			art.pickingMode = PickingMode.Ignore;
			cell.Add(art);
			cell.clicked += () => SelectVault(potion);
			vaultCells[i - 1] = cell;
			vaultShelf.Add(cell);
		}
		VisualElement detail = new VisualElement();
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
		Button back = new Button { text = "Назад" };
		back.AddToClassList("shell-button");
		back.clicked += HideVault;
		column.Add(title);
		column.Add(vaultCount);
		column.Add(vaultShelf);
		column.Add(detail);
		column.Add(back);
		screen.Add(column);
		screen.style.display = DisplayStyle.None;
		screen.RegisterCallback<GeometryChangedEvent>(_ => FitVaultShelf());
		root.Add(screen);
		vaultRoot = screen;
	}

	public void OpenVault()
	{
		ShowVault();
	}

	private void ShowVault()
	{
		if (vaultRoot == null || rewardShown || resultShown)
		{
			return;
		}
		int owned = 0;
		for (int i = 1; i <= 10; i++)
		{
			bool has = AlchemyLab.Has(i);
			if (has)
			{
				owned++;
			}
			Button cell = vaultCells[i - 1];
			if (cell == null)
			{
				continue;
			}
			VisualElement art = cell.Q<VisualElement>("art");
			Sprite sprite = has ? Resources.Load<Sprite>("Art/potion_" + i) : null;
			if (art != null)
			{
				art.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
				art.style.unityBackgroundImageTintColor = Color.white;
				art.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}
		if (vaultCount != null)
		{
			vaultCount.text = "Открыто " + owned + " из 10";
		}
		ClearVaultDetail();
		vaultOpen = true;
		vaultRoot.style.display = DisplayStyle.Flex;
		vaultRoot.BringToFront();
		FitVaultShelf();
		Fade(vaultRoot);
	}

	private void FitVaultShelf()
	{
		if (vaultShelf == null || vaultShelf.parent == null)
		{
			return;
		}
		float parentW = vaultShelf.parent.resolvedStyle.width;
		if (parentW < 40f)
		{
			return;
		}
		float width = Mathf.Min(parentW, 980f);
		float height = width * 545f / 819f;
		float limit = vaultRoot != null ? vaultRoot.resolvedStyle.height * 0.62f : 0f;
		if (limit > 80f && height > limit)
		{
			height = limit;
			width = height * 819f / 545f;
		}
		if (Mathf.Abs(vaultShelf.resolvedStyle.width - width) > 2f)
		{
			vaultShelf.style.width = width;
		}
		if (Mathf.Abs(vaultShelf.resolvedStyle.height - height) > 2f)
		{
			vaultShelf.style.height = height;
		}
	}

	private void HideVault()
	{
		vaultOpen = false;
		if (vaultRoot != null)
		{
			vaultRoot.style.display = DisplayStyle.None;
		}
	}

	private void ClearVaultDetail()
	{
		if (vaultDetailArt != null)
		{
			vaultDetailArt.style.backgroundImage = StyleKeyword.None;
			vaultDetailArt.style.display = DisplayStyle.None;
		}
		if (vaultDetailTitle != null)
		{
			vaultDetailTitle.text = "Выберите зелье";
		}
		if (vaultDetailBody != null)
		{
			vaultDetailBody.text = "";
		}
	}

	private void SelectVault(int potion)
	{
		if (!AlchemyLab.Has(potion))
		{
			if (vaultDetailArt != null)
			{
				vaultDetailArt.style.display = DisplayStyle.None;
			}
			if (vaultDetailTitle != null)
			{
				vaultDetailTitle.text = "Не найдено";
			}
			if (vaultDetailBody != null)
			{
				vaultDetailBody.text = "Это зелье ещё не открыто.";
			}
			return;
		}
		Sprite sprite = Resources.Load<Sprite>("Art/potion_" + potion);
		if (vaultDetailArt != null)
		{
			vaultDetailArt.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;
			vaultDetailArt.style.display = sprite != null ? DisplayStyle.Flex : DisplayStyle.None;
			vaultDetailArt.style.unityBackgroundImageTintColor = Color.white;
		}
		if (vaultDetailTitle != null)
		{
			vaultDetailTitle.text = AlchemyLab.PotionName(potion);
		}
		if (vaultDetailBody != null)
		{
			vaultDetailBody.text = AlchemyLab.Purpose(potion) + "\n" + AlchemyLab.DiscoveryText(potion);
		}
	}

	private void BuildHandbook(VisualElement root)
	{
		VisualElement screen = new VisualElement();
		screen.name = "handbook-root";
		screen.AddToClassList("screen");
		screen.AddToClassList("handbook-screen");
		screen.pickingMode = PickingMode.Position;
		VisualElement column = new VisualElement();
		column.AddToClassList("handbook-column");
		handbookTitle = new Label("Справочник");
		handbookTitle.AddToClassList("handbook-title");
		VisualElement tabs = new VisualElement();
		tabs.AddToClassList("handbook-tabs");
		handbookTabsRow = tabs;
		handbookTabs = new Button[Handbook.Titles.Length];
		for (int i = 0; i < Handbook.Titles.Length; i++)
		{
			int section = i;
			Button tab = new Button { text = Handbook.Titles[i] };
			tab.AddToClassList("handbook-tab");
			tab.clicked += () => ShowHandbookPage(section);
			handbookTabs[i] = tab;
			tabs.Add(tab);
		}
		handbookScroll = new ScrollView(ScrollViewMode.Vertical);
		handbookScroll.AddToClassList("handbook-scroll");
		handbookScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
		handbookScroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
		handbookScroll.contentContainer.style.width = Length.Percent(100f);
		handbookScroll.contentContainer.style.maxWidth = Length.Percent(100f);
		handbookScroll.contentContainer.style.minWidth = 0f;
		handbookScroll.contentContainer.style.flexShrink = 0f;
		handbookScroll.contentContainer.style.alignItems = Align.Stretch;
		Button close = new Button { text = "Закрыть" };
		close.AddToClassList("shell-button");
		close.clicked += CloseHandbook;
		column.Add(handbookTitle);
		column.Add(tabs);
		column.Add(handbookScroll);
		column.Add(close);
		screen.Add(column);
		screen.style.display = DisplayStyle.None;
		root.Add(screen);
		handbookRoot = screen;
	}

	public void OpenHandbook(int section)
	{
		OpenHandbookPanel(section, modeOnly: false);
	}

	public void OpenModeInfo(int section)
	{
		OpenHandbookPanel(section, modeOnly: true);
	}

	private void OpenHandbookPanel(int section, bool modeOnly)
	{
		if (handbookRoot == null || rewardShown || resultShown)
		{
			return;
		}
		modeInfoOnly = modeOnly;
		if (handbookTabsRow != null)
		{
			handbookTabsRow.style.display = modeOnly ? DisplayStyle.None : DisplayStyle.Flex;
		}
		ShowHandbookPage(section);
		handbookOpen = true;
		if (menuShown && menuRoot != null)
		{
			menuRoot.style.display = DisplayStyle.Flex;
		}
		handbookRoot.style.display = DisplayStyle.Flex;
		handbookRoot.BringToFront();
		Fade(handbookRoot);
	}

	public void CloseHandbook()
	{
		handbookOpen = false;
		modeInfoOnly = false;
		if (handbookRoot != null)
		{
			handbookRoot.style.display = DisplayStyle.None;
		}
	}

	private void ShowHandbookPage(int section)
	{
		if (section < 0 || section >= Handbook.Titles.Length)
		{
			section = 0;
		}
		handbookSection = section;
		if (handbookTitle != null)
		{
			handbookTitle.text = modeInfoOnly ? "Информация о режиме" : "Справочник";
		}
		if (handbookTabs != null)
		{
			for (int i = 0; i < handbookTabs.Length; i++)
			{
				if (handbookTabs[i] != null)
				{
					handbookTabs[i].EnableInClassList("is-selected", i == section);
				}
			}
		}
		if (handbookScroll == null)
		{
			return;
		}
		handbookScroll.contentContainer.Clear();
		VisualElement aspect = null;
		string page = Handbook.Page(section) ?? "";
		string[] blocks = page.Split(new[] { "\n\n" }, System.StringSplitOptions.None);
		for (int i = 0; i < blocks.Length; i++)
		{
			AddHandbookBlock(blocks[i], ref aspect);
		}
		handbookScroll.scrollOffset = UnityEngine.Vector2.zero;
	}

	private void AddHandbookBlock(string raw, ref VisualElement aspect)
	{
		string block = (raw ?? "").Trim();
		if (block.Length == 0)
		{
			return;
		}
		if (block.StartsWith("§ "))
		{
			string rest = block.Substring(2);
			int lineBreak = rest.IndexOf('\n');
			string title = lineBreak < 0 ? rest.Trim() : rest.Substring(0, lineBreak).Trim();
			string leftover = lineBreak < 0 ? "" : rest.Substring(lineBreak + 1).Trim();
			AddHandbookLine(handbookScroll, title, "handbook-head");
			aspect = new VisualElement();
			aspect.AddToClassList("handbook-aspect");
			aspect.style.minWidth = 0f;
			aspect.style.width = Length.Percent(100f);
			aspect.style.maxWidth = Length.Percent(100f);
			aspect.style.overflow = Overflow.Hidden;
			handbookScroll.Add(aspect);
			if (leftover.Length > 0)
			{
				AddHandbookBlock(leftover, ref aspect);
			}
			return;
		}
		VisualElement parent = aspect != null ? aspect : handbookScroll;
		string[] lines = block.Split('\n');
		bool listed = lines.Length > 0;
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i].Trim();
			if (line.Length == 0)
			{
				continue;
			}
			if (!line.StartsWith("• ") && !HandbookNumbered(line))
			{
				listed = false;
				break;
			}
		}
		if (listed)
		{
			for (int i = 0; i < lines.Length; i++)
			{
				string line = lines[i].Trim();
				if (line.Length == 0)
				{
					continue;
				}
				AddHandbookLine(parent, line, "handbook-item");
			}
			return;
		}
		AddHandbookLine(parent, block, "handbook-body");
	}

	private static void AddHandbookLine(VisualElement parent, string text, string style)
	{
		Label label = new Label(text);
		label.enableRichText = true;
		label.AddToClassList(style);
		label.style.whiteSpace = WhiteSpace.Normal;
		label.style.overflow = Overflow.Hidden;
		label.style.flexShrink = 0f;
		label.style.minWidth = 0f;
		label.style.width = Length.Percent(100f);
		label.style.maxWidth = Length.Percent(100f);
		parent.Add(label);
	}

	private static bool HandbookNumbered(string line)
	{
		if (line.Length < 3 || !char.IsDigit(line[0]))
		{
			return false;
		}
		int i = 1;
		while (i < line.Length && char.IsDigit(line[i]))
		{
			i++;
		}
		return i + 1 < line.Length && line[i] == '.' && line[i + 1] == ' ';
	}

	private static void Wire(Button button, Action action)
	{
		if (button != null)
		{
			button.clicked += action;
		}
	}

	private void Update()
	{
		if (!menuShown || menuTitle == null)
		{
			return;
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

	private static void Fade(VisualElement element)
	{
		element.AddToClassList("is-hidden");
		Action action = delegate
		{
			element.RemoveFromClassList("is-hidden");
		};
		element.schedule.Execute(action).StartingIn(20L);
	}
}
