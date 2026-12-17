using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class TrailGame : MonoBehaviour
{
	private enum Mode
	{
		Menu,
		Map,
		Settings,
		Help,
		Support,
		Alchemy,
		Rope,
		Jumps,
		Vine,
		Spar,
		Parry,
		Duel,
		Victory,
		AlchemyPick
	}

	private enum BeatKind
	{
		Band,
		Cue,
		Ramp,
		Vine
	}

	private enum Body
	{
		Idle,
		Run,
		Jump,
		Reach,
		Fall,
		Brew,
		Cast
	}

	private enum Air
	{
		Ground,
		Rise,
		Fall,
		Land
	}

	private struct Beat
	{
		public BeatKind Kind;

		public bool ChannelB;

		public bool Strong;

		public bool Block;

		public float Ramp;

		public float Hold;

		public string Say;

		public bool ResetLeave;

		public bool Sharp;

		public static Beat Band(float hold, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Band,
				Hold = hold,
				Say = say
			};
		}

		public static Beat Cue(bool channelB, bool strong, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Cue,
				ChannelB = channelB,
				Strong = strong,
				Say = say
			};
		}

		public static Beat BlockCue(string say)
		{
			Beat result = Cue(channelB: true, strong: true, say);
			result.Block = true;
			return result;
		}

		public static Beat Rise(float ramp, float hold, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Ramp,
				Ramp = ramp,
				Hold = hold,
				Say = say
			};
		}

		public static Beat Vine(string say)
		{
			return new Beat
			{
				Kind = BeatKind.Vine,
				Ramp = 3.2f,
				Hold = 2.4f,
				Say = say
			};
		}

		public static Beat Steady(bool channelB, float seconds, bool resetOnLeave, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Band,
				ChannelB = channelB,
				Hold = seconds,
				ResetLeave = resetOnLeave,
				Say = say
			};
		}

		public static Beat Lift(bool channelB, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Ramp,
				ChannelB = channelB,
				Say = say
			};
		}

		public static Beat Surge(bool channelB, string say)
		{
			return new Beat
			{
				Kind = BeatKind.Ramp,
				ChannelB = channelB,
				Sharp = true,
				Say = say
			};
		}
	}

	private sealed class Lesson
	{
		public string Title;

		public string Backdrop;

		public string Actor;

		public string Prop;

		public string Fx;

		public bool Mortal;

		public Beat[] Beats;
	}

	private sealed class FitScroll : MonoBehaviour
	{
		public ScrollRect Scroll;

		public LayoutElement Slot;

		public float MaxHeight = 720f;

		private void LateUpdate()
		{
			if (!(Scroll == null) && !(Scroll.content == null) && !(Slot == null))
			{
				float preferredHeight = LayoutUtility.GetPreferredHeight(Scroll.content);
				float num = Mathf.Clamp(preferredHeight, 80f, MaxHeight);
				Scroll.vertical = preferredHeight > MaxHeight + 1f;
				if (!(Mathf.Abs(Slot.preferredHeight - num) < 0.5f) || !(Mathf.Abs(Slot.minHeight - num) < 0.5f))
				{
					Slot.preferredHeight = num;
					Slot.minHeight = num;
				}
			}
		}
	}

	private sealed class MenuBreath : MonoBehaviour
	{
		public Outline Border;

		public Image[] GoldEdges;

		public Image[] PrimaryEdges;

		public Image[] ButtonEdges;

		private const float CardPeriod = 2.5f;

		private const float ButtonPeriod = 3.7f;

		private float cardTime;

		private float buttonTime;

		private void Update()
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			cardTime += unscaledDeltaTime;
			buttonTime += unscaledDeltaTime;
			float t = Ease(cardTime, 2.5f);
			float t2 = Mathf.SmoothStep(0f, 1f, Ease(buttonTime, 3.7f));
			if (Border != null)
			{
				Color effectColor = Border.effectColor;
				effectColor.a = Mathf.Lerp(0.45f, 1f, t);
				Border.effectColor = effectColor;
			}
			float alpha = Mathf.Lerp(0.35f, 0.62f, t2);
			Color rgb = new Color(0.9f, 0.74f, 0.4f, 1f);
			Paint(GoldEdges, rgb, Mathf.Lerp(0.45f, 1f, t));
			Paint(PrimaryEdges, new Color(0.98f, 0.86f, 0.52f, 1f), alpha);
			Paint(ButtonEdges, rgb, alpha);
		}

		private static float Ease(float time, float period)
		{
			float num = Mathf.Repeat(time, period) / period;
			float t = ((num < 0.5f) ? (num * 2f) : ((1f - num) * 2f));
			return Mathf.SmoothStep(0f, 1f, t);
		}

		private static void Paint(Image[] images, Color rgb, float alpha)
		{
			if (images == null)
			{
				return;
			}
			rgb.a = alpha;
			for (int i = 0; i < images.Length; i++)
			{
				if (!(images[i] == null))
				{
					images[i].color = rgb;
					images[i].rectTransform.localScale = Vector3.one;
				}
			}
		}
	}

	private sealed class FrameReel
	{
		public Sprite[] Frames;

		public float Fps = 10f;

		public bool Loop = true;

		public int Index;

		private float time;

		public bool Finished
		{
			get
			{
				if (!Loop && Frames != null && Frames.Length != 0)
				{
					return time >= (float)Frames.Length / Mathf.Max(0.01f, Fps);
				}
				return false;
			}
		}

		public static FrameReel Load(string prefix, int count, float fps, bool loop)
		{
			Sprite[] array = new Sprite[count];
			int num = 0;
			for (int i = 1; i <= count; i++)
			{
				Sprite sprite = Biggest(prefix + i);
				if (!(sprite == null))
				{
					array[num++] = sprite;
				}
			}
			if (num != count)
			{
				Array.Resize(ref array, num);
			}
			return new FrameReel
			{
				Frames = array,
				Fps = fps,
				Loop = loop
			};
		}

		public void Restart()
		{
			time = 0f;
			Index = 0;
		}

		public Sprite FrameAt(float u)
		{
			if (Frames == null || Frames.Length == 0)
			{
				return null;
			}
			int num = (Index = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(u) * (float)Frames.Length), 0, Frames.Length - 1));
			return Frames[num];
		}

		public Sprite Tick(float dt)
		{
			if (Frames == null || Frames.Length == 0)
			{
				return null;
			}
			time += dt;
			int num = (int)(time * Fps);
			num = (Index = ((!Loop) ? Mathf.Min(num, Frames.Length - 1) : (num % Frames.Length)));
			return Frames[num];
		}
	}

	private const string UnlockKey = "tt_courtyards";

	private const float CastX = 0.54f;

	private const float CastY = 0.63f;

	private const float BattlePath = 0.08f;

	private const float HeroSoleX = 0.27137178f;

	private const float HeroSoleY = 0.03661017f;

	private const float FoeSoleX = 0.42587477f;

	private const float FoeSoleY = 0.040745858f;

	private const float HeroStand = 0.24f;

	private const float FoeStand = 0.8f;

	private readonly EmgRig rig = new EmgRig();

	private readonly GestureSense sense = new GestureSense();

	private CanvasScaler scaler;

	private RectTransform safe;

	private RectTransform controls;

	private RectTransform stage;

	private RectTransform picture;

	private Image plate;

	private RawImage backdrop;

	private RawImage canyonMist;

	private Image actor;

	private Image actorGhost;

	private Image alchemyTable;

	private bool vaultWasOpen;

	private bool shelfWasOpen;

	private bool handbookWasOpen;

	private Image foe;

	private bool alchemySplit;

	private bool alchemyPlaying;

	private bool guardHeld;

	private bool keepGuard;

	private bool castHeld;

	private bool foeSwinging;

	private bool foeGuarding;

	private float foeGuardHold;

	private Image prop;

	private Image propB;

	private Image fx;

	private Image fxGhost;

	private RectTransform castPoint;

	private Rect stageWorld;

	private bool stageWorldLive;

	private float dockNorm = 0.16f;

	private float beatRest;

	private Image missPlate;

	private Image rimTop;

	private Image rimBottom;

	private Image rimLeft;

	private Image rimRight;

	private TMP_Text title;

	private TMP_Text prompt;

	private TMP_Text feedback;

	private TMP_Text status;

	private TMP_Text channelReadout;

	private TMP_Text playMeters;

	private TMP_Text meterLineA;

	private TMP_Text meterLineB;

	private Image linkDot;

	private RectTransform meterPanel;

	private RectTransform meterTrackA;

	private RectTransform meterTrackB;

	private Image meterFillA;

	private Image meterFillB;

	private float meterShownA;

	private float meterShownB;

	private TMP_Text pauseLabel;

	private Image pauseGlyph;

	private Sprite pauseSprite;

	private Sprite playSprite;

	private RectTransform lifeRoot;

	private Image[] lifePips;

	private Image progressFill;

	private RectTransform hudButtons;

	private AlchemyBook alchemyBook;

	private AlchemyShelf alchemyShelf;

	private AlchemyCampaign campaign;

	private GameShell shell;

	private bool debugHud = true;

	private bool slidersOpen;

	private Button sliderToggle;

	private Button labToolsToggle;

	private Button backButton;

	private Button handbookButton;

	private bool labToolsOpen;

	private float labToolsBlend;

	private Slider sliderA;

	private Slider sliderB;

	private SliderDragRelay dragA;

	private SliderDragRelay dragB;

	private GameObject menuPage;

	private GameObject mapPage;

	private GameObject settingsPage;

	private GameObject helpPage;

	private GameObject victoryPage;

	private GameObject briefPage;

	private TMP_Text briefTitle;

	private TMP_Text briefSituation;

	private TMP_Text briefTask;

	private int briefKind;

	private int pendingCourt;

	private int pendingLevel;

	private TMP_Text agilityLock;

	private TMP_Text fightLock;

	private TMP_Text victoryBody;

	private GameObject agilityFinish;

	private GameObject fightDefeat;

	private Button agilityNext;

	private Button agilityAgain;

	private Button victoryNext;

	private TMP_Text playLabel;

	private Button menuContinue;

	private Button leftHand;

	private Button rightHand;

	private Mode mode;

	private Lesson lesson;

	private int beat;

	private int phase;

	private float clock;

	private float accum;

	private float outside;

	private float jerkTime;

	private bool rampLive;

	private bool paused;

	private bool restHold;

	private DialogueReel dialogue;

	private readonly HashSet<int> alchemyIntroSeen = new HashSet<int>();

	private readonly HashSet<int> alchemyDropSeen = new HashSet<int>();

	private readonly HashSet<int> alchemyFailSeen = new HashSet<int>();

	private readonly HashSet<int> alchemyRewardSeen = new HashSet<int>();

	private readonly HashSet<int> agilityIntroSeen = new HashSet<int>();

	private readonly HashSet<int> agilityFallSeen = new HashSet<int>();

	private readonly HashSet<int> fightIntroSeen = new HashSet<int>();

	private bool agilityFinishSaid;

	private bool fightCheerSaid;

	private bool fightMissSaid;

	private float feedbackLeft;

	private float feedbackAge;

	private bool feedbackBad;

	private float edgeTime;

	private float pageBlend;

	private float hudBlend = 1f;

	private float frameDt;

	private float shownX;

	private float shownFeet;

	private float shownScale;

	private bool standWarm;

	private Mode standMode;

	private float actorBlend = 1f;

	private float fxBlend = 1f;

	private bool gate;

	private int hp = 5;

	private int duel;

	private Air air;

	private float airTime;

	private float hop;

	private bool jumpArmed;

	private bool shotLive;

	private bool shotOut;

	private float shotTime;

	private Vector2 shotFrom;

	private Vector2 shotTo;

	[Header("Синхронизация снаряда и блока")]
	[Tooltip("Скорость снаряда игрока в долях экрана за секунду. От неё считается и полёт, и момент блока.")]
	[Min(0.05f)]
	[SerializeField]
	private float projectileSpeed = 0.45f;

	[Tooltip("0 — дистанция реакции считается из скорости и момента блока. Иначе это дистанция при скорости 0,45; другая скорость масштабирует её, чтобы упреждение не сбивалось.")]
	[Min(0f)]
	[SerializeField]
	private float blockReactionDistance;

	[Tooltip("Сколько секунд длится анимация блока противника. Ролик foe_guard подгоняется под это время.")]
	[Min(0.05f)]
	[SerializeField]
	private float blockAnimationDuration = 0.7f;

	[Tooltip("Секунда внутри анимации блока, когда рука уже поднята и защита готова принять удар. По умолчанию кадр foe_guard_4.")]
	[Min(0.05f)]
	[SerializeField]
	private float blockImpactOffset = 0.3f;

	[Tooltip("Насколько близко снаряд должен подойти к защите, чтобы столкновение засчиталось.")]
	[Min(0.005f)]
	[SerializeField]
	private float projectileImpactRadius = 0.045f;

	[Tooltip("Небольшой запас: блок выходит в готовую позу чуть раньше, чем снаряд входит в зону удара.")]
	[Min(0f)]
	[SerializeField]
	private float blockSyncSlack = 0.04f;

	[Tooltip("Секунда анимации броска, на которой снаряд отделяется от руки. Каст — восемь кадров по 12 в секунду, выпуск на четвёртом, когда рука вытянута.")]
	[Min(0f)]
	[SerializeField]
	private float castReleaseTime = 0.25f;

	[Header("Алхимия: время подсказок")]
	[Tooltip("Нижняя граница: столько секунд подсказка точно остаётся на экране, даже если текст короткий.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyHintMin = 4f;

	[Tooltip("Сколько держать короткую подсказку, чтобы её успели прочитать.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyHintShort = 5f;

	[Tooltip("Сколько держать длинную инструкцию. Средний текст берёт время между короткой и длинной.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyHintLong = 10f;

	[Tooltip("Пауза после успешного действия, прежде чем появится следующая подсказка. На экране остаётся одна, текущая.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyNextDelay = 2f;

	[Tooltip("0 — ждать действие игрока без ограничения. Иначе после прочтения через столько секунд бездействие на импульсе считается опозданием.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyActionWait = 0f;

	[Header("Алхимия: удержание")]
	[Tooltip("Нижняя граница полосы удержания. 0,4 = 40%.")]
	[Range(0f, 1f)]
	[SerializeField]
	private float alchemyHoldMin = 0.4f;

	[Tooltip("Верхняя граница полосы удержания. 0,6 = 60%.")]
	[Range(0f, 1f)]
	[SerializeField]
	private float alchemyHoldMax = 0.6f;

	[Tooltip("0 — длительность берётся из задания. Иначе столько секунд нужно держать полосу в любом задании на удержание.")]
	[Min(0f)]
	[SerializeField]
	private float alchemyHoldOverride = 0f;

	[Tooltip("Включено — выход из полосы сбрасывает прогресс во всех заданиях на удержание. Выключено — задание само решает, сбросить или поставить на паузу.")]
	[SerializeField]
	private bool alchemyResetOnLeave = false;

	[Header("Алхимия: плавный подъём и импульс")]
	[Tooltip("Канал должен вернуться к этому значению, прежде чем подъём начнётся. 0,08 = около 0%.")]
	[Range(0f, 0.3f)]
	[SerializeField]
	private float alchemyRestMax = 0.08f;

	[Tooltip("Промежуточная отметка плавного подъёма. 0,4 = 40%.")]
	[Range(0.05f, 0.95f)]
	[SerializeField]
	private float alchemyRiseMark = 0.4f;

	[Tooltip("Резкий подъём засчитывается выше этого уровня. 0,85 — выше 85%, до максимума дожимать не нужно.")]
	[Range(0.5f, 1f)]
	[SerializeField]
	private float alchemySpikeMin = 0.85f;

	[Header("Испытание ловкости")]
	[Tooltip("Выключено — прыжок с канала A, сжатие. Включено — с канала B, раскрытие.")]
	[SerializeField]
	private bool agilityChannelB = false;

	[Tooltip("Прыжок начинается, когда выбранный канал достигает этого значения. 0,4 = 40%.")]
	[Range(0.05f, 1f)]
	[SerializeField]
	private float agilityJumpMin = 0.4f;

	[Tooltip("Верх ориентира для подсказки. Прыжок уже разрешён с нижнего порога, сильнее жать не требуется.")]
	[Range(0.05f, 1f)]
	[SerializeField]
	private float agilityJumpMax = 0.5f;

	[Tooltip("После приземления канал должен опуститься до этого значения, иначе новый прыжок не начнётся.")]
	[Range(0f, 0.4f)]
	[SerializeField]
	private float agilityRestMax = 0.12f;

	[Tooltip("Сглаживание канала перед расчётом силы. Выше — спокойнее, ниже — отзывчивее.")]
	[SerializeField]
	private float agilitySignalSmooth = 8f;

	[Tooltip("Вертикальная скорость слабого прыжка, на самом пороге.")]
	[SerializeField]
	private float agilityJumpVyMin = 6.8f;

	[Tooltip("Вертикальная скорость самого сильного прыжка.")]
	[SerializeField]
	private float agilityJumpVyMax = 12.2f;

	[Tooltip("Горизонтальная скорость слабого прыжка.")]
	[SerializeField]
	private float agilityJumpVxMin = 3.4f;

	[Tooltip("Горизонтальная скорость самого сильного прыжка.")]
	[SerializeField]
	private float agilityJumpVxMax = 8.4f;

	[Tooltip("Притяжение во время полёта. Сила прыжка после отрыва уже не меняется.")]
	[SerializeField]
	private float agilityGravity = 18f;

	private AgilityRun agilityRun;

	private readonly ChannelAccess access = new ChannelAccess();

	private int agilityLevel;

	private int fightLevel = -1;

	private const string AgilityDoneKey = "tt_agility_done";

	private const string FightDoneKey = "tt_fight_done";

	private const float AuthoredProjectileSpeed = 0.45f;

	private bool castReleasePending;

	private float castReleaseClock;

	private float hintAge;

	private bool alchemyPassQueued;

	private bool alchemyBetween;

	private float alchemyBetweenLeft;

	private bool alchemyFresh;

	private float alchemyRisePrev = -1f;

	private FrameReel pendingReel;

	private bool foeBlockArmed;

	private bool shotBlocked;

	private float shotTravel;

	private float shotSpan;

	private float foeGuardRate = 1f;

	private float impactClock;

	private bool built;

	private VideoPlayer player;

	private RenderTexture rt;

	private AspectRatioFitter fitter;

	private string currentLoop;

	private FrameReel brewReel;

	private FrameReel guardReel;

	private FrameReel castReel;

	private FrameReel foeGuardReel;

	private FrameReel foeAtkReel;

	private FrameReel jumpReel;

	private FrameReel fallReel;

	private FrameReel sparkReel;

	private FrameReel dustReel;

	private FrameReel poisonReel;

	private FrameReel[] spellbook;

	private FrameReel shotReel;

	private Body body;

	private bool tripped;

	private const float JumpRise = 0.72f;

	private const float JumpFall = 0.8f;

	private const float JumpLand = 0.36f;

	private const float JumpHeight = 0.48f;

	private static readonly Vector4[] JumpFits = new Vector4[8]
	{
		new Vector4(0.4469f, 0.2578f, 1.2037f, 0.9362f),
		new Vector4(0.3975f, 0.2316f, 1.2037f, 0.9362f),
		new Vector4(0.4505f, 0.1858f, 1.2037f, 0.9362f),
		new Vector4(0.4753f, 0.2288f, 1.2037f, 0.9362f),
		new Vector4(0.4303f, 0.2706f, 1.2037f, 0.9362f),
		new Vector4(0.3825f, 0.2232f, 1.2037f, 0.9362f),
		new Vector4(0.3968f, 0.2333f, 1.2037f, 0.9362f),
		new Vector4(0.3581f, 0.2807f, 1.2037f, 0.9362f)
	};

	private static readonly Vector2[] AgilityJumpSole = new Vector2[8]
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

	private static readonly Vector2[] AgilityFallSole = new Vector2[6]
	{
		new Vector2(0.5576f, 0.255f),
		new Vector2(0.5407f, 0.2623f),
		new Vector2(0.641f, 0.2612f),
		new Vector2(0.6491f, 0.2768f),
		new Vector2(0.6504f, 0.2734f),
		new Vector2(0.6488f, 0.2751f)
	};

	private static readonly Vector4[] FallFits = new Vector4[6]
	{
		new Vector4(0.5791f, 0.255f, 1.8537f, 1.622f),
		new Vector4(0.5609f, 0.2617f, 1.8537f, 1.622f),
		new Vector4(0.6494f, 0.26f, 1.8537f, 1.622f),
		new Vector4(0.6631f, 0.2757f, 1.8537f, 1.622f),
		new Vector4(0.6523f, 0.2723f, 1.8537f, 1.622f),
		new Vector4(0.6488f, 0.274f, 1.8537f, 1.622f)
	};

	private static readonly Vector4[] AlchemyFits = new Vector4[13]
	{
		new Vector4(0.3841f, 0.0244f, 0.75f, 1f),
		new Vector4(0.3814f, 0.0224f, 0.75f, 1f),
		new Vector4(0.3832f, 0.023f, 0.75f, 1f),
		new Vector4(0.4043f, 0.0276f, 0.7075788f, 1f),
		new Vector4(0.4234f, 0.0236f, 0.75f, 1f),
		new Vector4(0.3889f, 0.0296f, 0.7075788f, 1f),
		new Vector4(0.3883f, 0.0304f, 0.7075788f, 1f),
		new Vector4(0.4045f, 0.0335f, 0.75f, 1f),
		new Vector4(0.3744f, 0.0291f, 0.7075788f, 1f),
		new Vector4(0.3903f, 0.031f, 0.7075788f, 1f),
		new Vector4(0.3852f, 0.0298f, 0.7075788f, 1f),
		new Vector4(0.3609f, 0.0095f, 0.75f, 1f),
		new Vector4(0.3858f, 0.0298f, 0.7075788f, 1f)
	};

	private static readonly Vector2 TableFit = new Vector2(0.3087f, 0.0214f);

	private static readonly Vector3[] CastFits = new Vector3[8]
	{
		new Vector3(0.3005f, 0.0383f, 0.9f),
		new Vector3(0.3046f, 0.0361f, 0.9f),
		new Vector3(0.202f, 0.0399f, 0.9f),
		new Vector3(0.201f, 0.042f, 0.9f),
		new Vector3(0.1839f, 0.0413f, 0.9f),
		new Vector3(0.183f, 0.0405f, 0.9f),
		new Vector3(0.2546f, 0.0413f, 0.9f),
		new Vector3(0.202f, 0.0413f, 0.9f)
	};

	private static readonly Vector3[] GuardFits = new Vector3[8]
	{
		new Vector3(0.4868f, 0.0471f, 0.75f),
		new Vector3(0.483f, 0.0268f, 0.7075788f),
		new Vector3(0.5143f, 0.0468f, 0.75f),
		new Vector3(0.5011f, 0.0595f, 0.7075788f),
		new Vector3(0.5376f, 0.047f, 0.75f),
		new Vector3(0.4704f, 0.048f, 0.75f),
		new Vector3(0.4851f, 0.0444f, 0.75f),
		new Vector3(0.52f, 0.0477f, 0.75f)
	};

	private static readonly Vector3[] FoeGuardFits = new Vector3[7]
	{
		new Vector3(0.4641f, 0.0703f, 2f / 3f),
		new Vector3(0.6151f, 0.0658f, 2f / 3f),
		new Vector3(0.5202f, 0.0703f, 2f / 3f),
		new Vector3(0.6467f, 0.0664f, 2f / 3f),
		new Vector3(0.5505f, 0.0703f, 2f / 3f),
		new Vector3(0.4579f, 0.069f, 2f / 3f),
		new Vector3(0.4559f, 0.0703f, 2f / 3f)
	};

	private static readonly Vector3[] FoeAtkFits = new Vector3[8]
	{
		new Vector3(0.299f, 0.0558f, 0.9f),
		new Vector3(0.2318f, 0.0561f, 0.9f),
		new Vector3(0.2255f, 0.0558f, 0.9f),
		new Vector3(0.2262f, 0.0546f, 0.9f),
		new Vector3(0.2079f, 0.0552f, 0.9f),
		new Vector3(0.2102f, 0.0558f, 0.9f),
		new Vector3(0.2424f, 0.0552f, 0.9f),
		new Vector3(0.2271f, 0.0558f, 0.9f)
	};

	private const string SaveMarkKey = "tt_run";

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void LockLandscape()
	{
		Screen.autorotateToPortrait = false;
		Screen.autorotateToPortraitUpsideDown = false;
		Screen.autorotateToLandscapeLeft = true;
		Screen.autorotateToLandscapeRight = true;
		Screen.orientation = ScreenOrientation.LandscapeLeft;
		Screen.orientation = ScreenOrientation.AutoRotation;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Bootstrap()
	{
		LockLandscape();
		if (!(UnityEngine.Object.FindAnyObjectByType<TrailGame>() != null))
		{
			new GameObject("Trail Game").AddComponent<TrailGame>();
		}
	}

	private void Awake()
	{
		rig.Load();
		access.Load();
		rig.AllowKeys = SystemInfo.deviceType == DeviceType.Desktop;
		rig.Listen();
	}

	private void OnDestroy()
	{
		rig.Dispose();
	}

	private void Start()
	{
		Camera main = Camera.main;
		if (main != null)
		{
			main.clearFlags = CameraClearFlags.Color;
			main.backgroundColor = PlateOf("hearth");
		}
		QualitySettings.globalTextureMipmapLimit = 0;
		Application.targetFrameRate = 60;
		BuildUi();
		alchemyBook = base.gameObject.AddComponent<AlchemyBook>();
		alchemyBook.Build(safe);
		alchemyShelf = base.gameObject.AddComponent<AlchemyShelf>();
		alchemyShelf.Build(safe);
		labToolsToggle = UiKit.RoundIcon(safe, UiKit.MoreGlyph, ToggleLabTools, 108f);
		UiKit.EmphasizeCircle(labToolsToggle);
		RectTransform toolsRect = labToolsToggle.GetComponent<RectTransform>();
		toolsRect.anchorMin = new Vector2(1f, 0f);
		toolsRect.anchorMax = new Vector2(1f, 0f);
		toolsRect.pivot = new Vector2(1f, 0f);
		toolsRect.anchoredPosition = new Vector2(-16f, 16f);
		toolsRect.sizeDelta = new Vector2(108f, 108f);
		labToolsToggle.gameObject.SetActive(false);
		campaign = base.gameObject.AddComponent<AlchemyCampaign>();
		campaign.Build(safe);
		campaign.OnLeave = () =>
		{
			Show(Mode.Map);
		};
		shell = base.gameObject.AddComponent<GameShell>();
		shell.Build();
		shell.Attach(access);
		campaign.UseLegacyMap = !shell.Ready;
		shell.OnContinue = ContinueRun;
		shell.OnNewGame = StartNew;
		shell.OnCourts = () =>
		{
			Show(Mode.Map);
		};
		shell.OnSettings = () =>
		{
			Show(Mode.Settings);
		};
		shell.OnHelp = () =>
		{
			if (shell.Ready)
			{
				shell.OpenHandbook(0);
			}
			else
			{
				Show(Mode.Help);
			}
		};
		shell.OnSupport = () =>
		{
			Show(Mode.Support);
		};
		shell.OnLevel = delegate(int index)
		{
			if (index <= 3)
			{
				OfferLevelBrief(1, index);
			}
			else
			{
				StartLab(index);
			}
		};
		shell.OnLeave = delegate
		{
			Show(Mode.Map);
		};
		shell.OnAlchemy = OpenAlchemyPick;
		shell.OnAgility = OpenAgilityTrack;
		shell.OnFight = OpenFightTrack;
		shell.OnTrackPick = StartTrack;
		shell.OnTrackBack = delegate
		{
			Show(Mode.Map);
		};
		shell.OnCourtBack = delegate
		{
			Show(Mode.Menu);
		};
		shell.OnLeftHand = delegate
		{
			SetHand(right: false);
		};
		shell.OnRightHand = delegate
		{
			SetHand(right: true);
		};
		shell.OnSettingsBack = delegate
		{
			Show(Mode.Menu);
		};
		shell.OnHelpBack = delegate
		{
			Show(Mode.Menu);
		};
		shell.OnSupportBack = delegate
		{
			Show(Mode.Menu);
		};
		shell.OnBriefStart = ConfirmBrief;
		shell.OnBriefBack = BackBrief;
		shell.OnRetry = delegate
		{
			if (campaign != null)
			{
				campaign.RetryLevel();
			}
		};
		shell.OnNext = delegate
		{
			if (campaign != null)
			{
				campaign.NextLevel();
			}
		};
		shell.OnResultBack = delegate
		{
			OpenAlchemyPick();
		};
		shell.OnReward = delegate
		{
			if (campaign == null)
			{
				return;
			}
			bool next = campaign.TakeReward();
			shell.HideReward();
			if (next)
			{
				campaign.NextLevel();
			}
			else
			{
				OpenAlchemyPick();
			}
		};
		campaign.OnExit = delegate
		{
			OpenAlchemyPick();
		};
		campaign.OnLevelStarted = delegate(int index)
		{
			if (alchemyBook != null)
			{
				alchemyBook.SetRecipe(AlchemyLab.RecipeCard(index));
			}
			if (shell != null)
			{
				shell.HideResult();
				shell.HideReward();
			}
			OfferAlchemyIntro(index);
		};
		campaign.OnIngredient = OfferAlchemyDrop;
		LoadReels();
		Show(Mode.Menu);
	}

	private void Update()
	{
		if (built)
		{
			float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
			rig.AllowKeys = SystemInfo.deviceType == DeviceType.Desktop;
			if (dragA != null && dragA.Dragging)
			{
				rig.DragCloseValue = Mathf.RoundToInt(sliderA.value);
			}
			if (dragB != null && dragB.Dragging)
			{
				rig.DragOpenValue = Mathf.RoundToInt(sliderB.value);
			}
			rig.DragClose = dragA != null && dragA.Dragging;
			rig.DragOpen = dragB != null && dragB.Dragging;
			rig.Tick(dt);
			access.Tick(rig.A, rig.B, dt);
			if (shell != null)
			{
				shell.RefreshAccess();
			}
			Keyboard current = Keyboard.current;
			if (current != null && current[Key.F8].wasPressedThisFrame)
			{
				ToggleSliders();
			}
			bool rewardCard = campaign != null && (campaign.RewardOpen || campaign.ResultOpen);
			bool bookOpen = alchemyBook != null && alchemyBook.IsOpen;
			bool shelfOpenNow = alchemyShelf != null && alchemyShelf.IsOpen;
			bool labTools = mode == Mode.Alchemy && !GameLocked && !bookOpen && !shelfOpenNow && !rewardCard;
			labToolsBlend = Mathf.MoveTowards(labToolsBlend, (labTools && labToolsOpen) ? 1f : 0f, dt * 4.2f);
			if (labToolsToggle != null)
			{
				labToolsToggle.gameObject.SetActive(labTools);
				if (labTools)
				{
					labToolsToggle.transform.SetAsLastSibling();
				}
			}
			if (alchemyBook != null)
			{
				alchemyBook.PlaceDock(labToolsBlend);
				alchemyBook.SetAvailable(labTools && labToolsBlend > 0.12f);
				alchemyBook.Tick(dt);
			}
			if (alchemyShelf != null)
			{
				alchemyShelf.PlaceDock(labToolsBlend);
				alchemyShelf.SetAvailable(labTools && labToolsBlend > 0.12f && !rewardCard);
				alchemyShelf.Tick(dt);
			}
			bool shelfOpen = alchemyShelf != null && alchemyShelf.IsOpen;
			if (shelfWasOpen && !shelfOpen && IsPlay(mode))
			{
				restHold = true;
			}
			shelfWasOpen = shelfOpen;
			bool handbookOpen = shell != null && shell.HandbookOpen;
			if (handbookWasOpen && !handbookOpen && IsPlay(mode))
			{
				restHold = true;
			}
			handbookWasOpen = handbookOpen;
			bool flag = (alchemyBook != null && alchemyBook.IsOpen) || shelfOpen;
			bool vaultOpen = shell != null && shell.VaultOpen;
			if (vaultWasOpen && !vaultOpen && IsPlay(mode))
			{
				restHold = true;
			}
			vaultWasOpen = vaultOpen;
			if (restHold && !GameLocked && ChannelsResting())
			{
				sense.Tick(access.A, access.B, dt);
				sense.Clear();
				restHold = false;
			}
			if (!InputLocked && IsPlay(mode) && !flag && !vaultOpen && !handbookOpen)
			{
				sense.Tick(access.A, access.B, dt);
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
	}

	private static bool IsPlay(Mode mode)
	{
		if (mode != Mode.Alchemy && mode != Mode.Rope && mode != Mode.Jumps && mode != Mode.Vine && mode != Mode.Spar && mode != Mode.Parry)
		{
			return mode == Mode.Duel;
		}
		return true;
	}

	private static bool IsFight(Mode mode)
	{
		if (mode != Mode.Spar && mode != Mode.Parry)
		{
			return mode == Mode.Duel;
		}
		return true;
	}

	private void TickPlay(float dt)
	{
		if (mode == Mode.Alchemy && campaign != null && campaign.Busy)
		{
			campaign.Place(rig.RightHand);
			campaign.Tick(dt, access.A, access.B);
			if (campaign.TakeStir())
			{
				BeginAlchemyStir();
			}
			title.text = campaign.Heading;
			prompt.text = string.IsNullOrEmpty(campaign.Coach) ? campaign.Banner : campaign.Banner + "\n" + campaign.Coach;
			if (shell != null && shell.Ready)
			{
				shell.ShowAlchemy(false, "");
				if (campaign.RewardOpen)
				{
					shell.HideResult();
					if (dialogue != null && dialogue.Open)
					{
						shell.HideReward();
					}
					else if (OfferAlchemyReward())
					{
						shell.HideReward();
					}
					else
					{
						shell.ShowReward(campaign.RewardLevel);
					}
				}
				else if (campaign.ResultOpen)
				{
					shell.HideReward();
					if (dialogue != null && dialogue.Open)
					{
						shell.HideResult();
					}
					else if (!campaign.ResultOk && OfferAlchemyFail())
					{
						shell.HideResult();
					}
					else
					{
						shell.ShowResult(campaign.ResultOk, campaign.ResultTitle, campaign.ResultBody, campaign.CanNext);
					}
				}
				else
				{
					shell.HideReward();
					shell.HideResult();
				}
			}
			status.text = StatusLine();
			PaintHud();
			return;
		}
		if (mode == Mode.Jumps || mode == Mode.Rope || mode == Mode.Vine)
		{
			TickJump(dt);
		}
		else
		{
			TickLesson(dt);
		}
		status.text = StatusLine();
		PaintHud();
	}

	private void TickLesson(float dt)
	{
		if (lesson == null || beat >= lesson.Beats.Length)
		{
			return;
		}
		if (mode == Mode.Alchemy)
		{
			hintAge += dt;
			if (alchemyBetween)
			{
				alchemyBetweenLeft -= dt;
				if (alchemyBetweenLeft <= 0f)
				{
					CommitAlchemyPass();
				}
				return;
			}
			if (alchemyPassQueued)
			{
				if (!AlchemyReading())
				{
					HoldAlchemyPass();
				}
				return;
			}
		}
		Beat step = lesson.Beats[beat];
		if (mode == Mode.Alchemy && step.Kind == BeatKind.Band)
		{
			TickAlchemyHold(step, dt);
		}
		else if (mode == Mode.Alchemy && step.Kind == BeatKind.Ramp)
		{
			TickAlchemyRise(step, dt);
		}
		else if (step.Kind == BeatKind.Cue)
		{
			TickCue(step, dt);
		}
		else if (step.Kind == BeatKind.Band)
		{
			TickBand(step, dt, failOnLeave: true);
		}
		else if (step.Kind == BeatKind.Ramp)
		{
			TickRamp(step, dt, vine: false);
		}
		else
		{
			TickRamp(step, dt, vine: true);
		}
	}

	private float HintReadTime(string text)
	{
		int num = text != null ? text.Length : 0;
		float num2 = (num <= 48) ? alchemyHintShort : ((num >= 96) ? alchemyHintLong : ((alchemyHintShort + alchemyHintLong) * 0.5f));
		return Mathf.Max(alchemyHintMin, num2);
	}

	private bool AlchemyReading()
	{
		if (mode != Mode.Alchemy || prompt == null)
		{
			return false;
		}
		return hintAge < HintReadTime(prompt.text);
	}

	private void HoldAlchemyPass()
	{
		alchemyPassQueued = false;
		if (alchemyNextDelay > 0f)
		{
			alchemyBetween = true;
			alchemyBetweenLeft = alchemyNextDelay;
			return;
		}
		CommitAlchemyPass();
	}

	private string Describe(Beat step)
	{
		if (mode == Mode.Alchemy && step.Kind == BeatKind.Band)
		{
			return AlchemyHoldLine(step);
		}
		if (mode == Mode.Alchemy && step.Kind == BeatKind.Ramp)
		{
			return AlchemyRiseLine(step);
		}
		if (step.Kind == BeatKind.Cue)
		{
			return CueLine(step, wait: false);
		}
		if (step.Kind == BeatKind.Band)
		{
			return BandLine(step);
		}
		if (step.Kind == BeatKind.Ramp || step.Kind == BeatKind.Vine)
		{
			return "Канал A, сжатие: начните с 14–30%, затем плавно с 20% до 55%.";
		}
		return step.Say;
	}

	private string AlchemyHoldLine(Beat step)
	{
		string text = (step.ChannelB ? "Канал B, раскрытие" : "Канал A, сжатие");
		string text2 = (alchemyResetOnLeave || step.ResetLeave) ? "Выход из полосы сбрасывает прогресс." : "Выход из полосы ставит прогресс на паузу.";
		return text + ": держите " + Pct(alchemyHoldMin) + "–" + Pct(alchemyHoldMax) + " " + Seconds(HoldNeed(step)) + " с. " + text2;
	}

	private string AlchemyRiseLine(Beat step)
	{
		string text = (step.ChannelB ? "Канал B, раскрытие" : "Канал A, сжатие");
		if (step.Sharp)
		{
			return text + ": от нуля резко поднимите выше " + Pct(SpikeLevel()) + ".";
		}
		return text + ": от нуля плавно поднимите примерно до " + Pct(alchemyRiseMark) + ".";
	}

	private float SpikeLevel()
	{
		if (alchemySpikeMin >= 0.97f)
		{
			alchemySpikeMin = 0.85f;
		}
		return alchemySpikeMin;
	}

	private void OnValidate()
	{
		SpikeLevel();
	}

	private float HoldNeed(Beat step)
	{
		if (alchemyHoldOverride > 0f)
		{
			return alchemyHoldOverride;
		}
		return Mathf.Max(0.1f, step.Hold);
	}

	private float AlchemyValue(Beat step)
	{
		return step.ChannelB ? sense.B.Value : sense.A.Value;
	}

	private void TickAlchemyHold(Beat step, float dt)
	{
		prompt.text = AlchemyHoldLine(step);
		float num = AlchemyValue(step);
		float num2 = Mathf.Min(alchemyHoldMin, alchemyHoldMax);
		float num3 = Mathf.Max(alchemyHoldMin, alchemyHoldMax);
		bool flag = num >= num2 && num <= num3;
		if (alchemyFresh)
		{
			if (!flag)
			{
				alchemyFresh = false;
			}
			return;
		}
		if (flag)
		{
			accum += dt;
			if (accum >= HoldNeed(step))
			{
				Pass("Держите ровно");
			}
			return;
		}
		if (alchemyResetOnLeave || step.ResetLeave)
		{
			accum = 0f;
		}
	}

	private void TickAlchemyRise(Beat step, float dt)
	{
		prompt.text = AlchemyRiseLine(step);
		float num = AlchemyValue(step);
		float num2 = alchemyRisePrev;
		float num3 = SpikeLevel();
		alchemyRisePrev = num;
		if (phase == 0)
		{
			if (num <= alchemyRestMax)
			{
				phase = 1;
				clock = 0f;
			}
			return;
		}
		if (num <= alchemyRestMax)
		{
			phase = 1;
			clock = 0f;
			return;
		}
		if (step.Sharp)
		{
			if (num > num3)
			{
				Pass("Резко");
			}
			return;
		}
		if (num > num3 && num2 < alchemyRiseMark - 0.12f)
		{
			phase = 0;
			return;
		}
		if (num >= alchemyRiseMark && num <= num3 && num2 < alchemyRiseMark && num2 >= alchemyRiseMark - 0.25f)
		{
			Pass("Плавно");
		}
	}

	private string CuePrompt(Beat step, bool wait)
	{
		if (IsFight(mode) && access.FightHints)
		{
			return FightCuePrompt(step);
		}
		return CueLine(step, wait);
	}

	private string FightCuePrompt(Beat step)
	{
		string sign = step.Block ? "Блок" : (step.ChannelB ? (step.Strong ? "B3, сильный удар" : "B1, короткий удар") : (step.Strong ? "A3, сильный удар" : "A1, короткий удар"));
		string how = step.Block ? "Раскрытие B, 70–90%. Снаряд не выходит." : (step.ChannelB ? (step.Strong ? "Раскрытие B, 70–90%, затем отпустить." : "Короткое раскрытие B, 35–70%, сразу отпустить.") : (step.Strong ? "Сжатие A, 70–90%, затем отпустить." : "Короткое сжатие A, 35–70%, сразу отпустить."));
		int left = (lesson != null) ? Mathf.Max(0, lesson.Beats.Length - beat - 1) : 0;
		string tail = " Осталось знаков: " + left + ". " + how;
		if (beatRest > 0f)
		{
			return sign + ". Пауза " + Seconds(beatRest) + " с, ввод сейчас не читается." + tail;
		}
		if (!gate)
		{
			return sign + ". Сначала отпустите оба канала ниже 22%." + tail;
		}
		if (phase == 1)
		{
			return sign + ". Тишина " + Seconds(Mathf.Max(0f, 0.9f - clock)) + " с. Жест сейчас — слишком рано." + tail;
		}
		if (phase == 3)
		{
			return sign + ". Знак принят.";
		}
		float window = FightActLimit();
		if (window <= 0f)
		{
			return sign + ". Шаг ждёт. Таймера нет, сделайте жест, когда будете готовы." + tail;
		}
		return sign + ". Сейчас можно делать жест. Осталось " + Seconds(Mathf.Max(0f, window - clock)) + " с." + tail;
	}

	private bool TrackFight()
	{
		return fightLevel >= 0 && IsFight(mode);
	}

	private float FightActLimit()
	{
		if (!IsFight(mode))
		{
			return 1.35f;
		}
		if (fightLevel < 0)
		{
			return 2.4f;
		}
		if (fightLevel < 7)
		{
			return 0f;
		}
		if (fightLevel == 7)
		{
			return 8f;
		}
		if (fightLevel == 8)
		{
			return 7f;
		}
		return 6f;
	}

	private string FightBandPrompt(Beat step)
	{
		float need = Mathf.Max(0.1f, step.Hold);
		float left = Mathf.Max(0f, need - accum);
		string warn = "";
		if (sense.A.Value >= 0.9f)
		{
			warn = " Слишком высоко: 90% — промах.";
		}
		else if (outside > 0f)
		{
			warn = " Вы вышли из полосы. Вернитесь за " + Seconds(Mathf.Max(0f, 0.2f - outside)) + " с.";
		}
		else if (!sense.A.InBand)
		{
			warn = " Сейчас вне полосы 40–60%.";
		}
		int leftSigns = (lesson != null) ? Mathf.Max(0, lesson.Beats.Length - beat - 1) : 0;
		return "Защита A2. Держите сжатие A в полосе 40–60%. Набрано " + Seconds(accum) + " из " + Seconds(need) + " с, осталось " + Seconds(left) + "." + warn + " Осталось знаков: " + leftSigns + ".";
	}

	private string Pretty(string why)
	{
		if (!access.ErrorDetail)
		{
			return why;
		}
		Beat step = default(Beat);
		bool known = lesson != null && beat >= 0 && beat < lesson.Beats.Length;
		if (known)
		{
			step = lesson.Beats[beat];
		}
		switch (why)
		{
		case "Рано":
			return "Слишком рано: жест попал в тишину.";
		case "Поздно":
			return "Слишком поздно: время знака вышло.";
		case "Не тот жест":
			return known && step.ChannelB ? "Другой канал. Нужно раскрытие B." : "Другой канал. Нужно сжатие A.";
		case "Максимум — провал":
			return "Слишком высокая интенсивность: 90% и выше.";
		case "Слишком долго":
			return "Слишком долгое удержание для этого знака.";
		case "Слабо для этого знака":
			return "Недостаточная интенсивность: нужно 70–90%.";
		case "Слишком сильно":
			return "Слишком высокая интенсивность для короткого удара.";
		case "Вышли из полосы":
			return "Выход из полосы 40–60% дольше 0,2 с.";
		default:
			return why;
		}
	}

	private string CueLine(Beat step, bool wait)
	{
		string text = (step.ChannelB ? "Канал B, раскрытие" : "Канал A, сжатие");
		string text2;
		if (step.Block)
		{
			text2 = "сильно 70–90%. Это блок, снаряд не выходит";
		}
		else
		{
			text2 = (step.Strong ? "сильно 70–90% и отпустите. 90% и выше — провал" : "импульс от 35% и ниже 70%, сразу отпустите");
		}
		if (wait)
		{
			return "Подождите. Жест сейчас — рано. Затем " + text + ": " + text2 + ".";
		}
		float actLimit = FightActLimit();
		string text3 = (actLimit <= 0f) ? "без ограничения по времени" : (Seconds(actLimit) + " с");
		string text4;
		if (step.Block)
		{
			text4 = "Успех — верный блок";
		}
		else
		{
			text4 = (IsFight(mode) ? "Успех — верный жест, выходит снаряд" : "Успех — верный жест");
		}
		return text + ": " + text2 + ". " + text4 + " за " + text3 + ".";
	}

	private string BandLine(Beat step)
	{
		return "Канал A, сжатие: держите 40–60% " + Seconds(step.Hold) + " с. Уход из полосы дольше 0,2 с или 90% — промах.";
	}

	private static string Seconds(float t)
	{
		int num = Mathf.RoundToInt(t * 10f);
		if (num % 10 == 0)
		{
			return (num / 10).ToString();
		}
		return num / 10 + "," + Mathf.Abs(num % 10);
	}

	private void TickCue(Beat step, float dt)
	{
		if (beatRest > 0f)
		{
			beatRest = Mathf.Max(0f, beatRest - dt);
			prompt.text = CuePrompt(step, wait: false);
			return;
		}
		if (step.Block && shotLive && shotOut)
		{
			EndShot();
		}
		if (!gate)
		{
			if (!sense.Resting)
			{
				sense.Clear();
				if (!(mode == Mode.Alchemy && AlchemyReading()))
				{
					prompt.text = "Сначала отпустите оба канала ниже 22%.";
				}
				return;
			}
			sense.Clear();
			gate = true;
			phase = (mode == Mode.Alchemy || TrackFight()) ? 2 : 1;
			clock = 0f;
			if (TrackFight() && IsBlocking())
			{
				LooseEnemy();
			}
			return;
		}
		if (phase == 1)
		{
			prompt.text = CuePrompt(step, wait: true);
			clock += dt;
			if (SawEarly())
			{
				Miss("Рано");
				return;
			}
			float num = (IsFight(mode) ? 0.9f : 0.5f);
			if (clock >= num)
			{
				phase = 2;
				clock = 0f;
				sense.Clear();
				if (IsFight(mode) && IsBlocking())
				{
					LooseEnemy();
				}
			}
			return;
		}
		prompt.text = CuePrompt(step, wait: false);
		if (phase == 3)
		{
			if (step.Block)
			{
				EndShot();
				Pass("Чисто");
			}
			else if (!shotLive && !castReleasePending)
			{
				Pass("Чисто");
			}
			return;
		}
		clock += dt;
		GestureKind gestureKind = (step.ChannelB ? sense.B : sense.A).Consume();
		GestureKind gestureKind2 = (step.ChannelB ? sense.A : sense.B).Consume();
		if (gestureKind2 == GestureKind.Impulse || gestureKind2 == GestureKind.Strong || gestureKind2 == GestureKind.Pinned)
		{
			Miss("Не тот жест");
			return;
		}
		switch (gestureKind)
		{
		case GestureKind.Pinned:
			Miss("Максимум — провал");
			break;
		case GestureKind.TooLong:
			Miss("Слишком долго");
			break;
		case GestureKind.Impulse:
		case GestureKind.Strong:
			if (gestureKind == GestureKind.Strong != step.Strong)
			{
				Miss(step.Strong ? "Слабо для этого знака" : "Слишком сильно");
			}
			else if (step.Block)
			{
				EndShot();
				BeginGuard();
				Pass("Чисто");
			}
			else if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
			{
				LaunchOutgoing();
				phase = 3;
				clock = 0f;
			}
			else
			{
				Pass("Чисто");
			}
			break;
		default:
		{
			float num2 = FightActLimit();
			if (mode == Mode.Alchemy)
			{
				if (alchemyActionWait <= 0f)
				{
					break;
				}
				num2 = alchemyActionWait;
			}
			if (num2 > 0f && clock >= num2)
			{
				Miss("Поздно");
			}
			break;
		}
		}
	}

	private bool SawEarly()
	{
		GestureKind gestureKind = sense.A.Consume();
		GestureKind gestureKind2 = sense.B.Consume();
		if (gestureKind == GestureKind.None)
		{
			return gestureKind2 != GestureKind.None;
		}
		return true;
	}

	private void BeginGuard()
	{
		if (guardReel != null && guardReel.Frames != null && guardReel.Frames.Length != 0)
		{
			guardReel.Restart();
			guardHeld = true;
			keepGuard = true;
			castHeld = false;
		}
	}

	private void BeginCast()
	{
		if (castReel != null && castReel.Frames != null && castReel.Frames.Length != 0)
		{
			castReel.Restart();
			castHeld = true;
		}
	}

	private static int AttackPose(FrameReel reel)
	{
		if (reel == null || reel.Frames == null || reel.Frames.Length == 0)
		{
			return 0;
		}
		return Mathf.Min(3, reel.Frames.Length - 1);
	}

	private bool IsBlocking()
	{
		if (lesson == null || beat < 0 || beat >= lesson.Beats.Length)
		{
			return false;
		}
		return lesson.Beats[beat].Block;
	}

	private void LaunchOutgoing()
	{
		if (IsBlocking())
		{
			EndShot();
		}
		else if (!(actor == null) && !(fx == null) && !castReleasePending && !shotLive)
		{
			Vector2 vector = CastNorm();
			Vector2 to = ((foe != null) ? BodyNorm(foe.rectTransform, 0.44f, 0.58f) : (vector + new Vector2(0.4f, 0f)));
			if (to.x < vector.x + 0.08f)
			{
				to.x = vector.x + 0.08f;
			}
			shotFrom = vector;
			shotTo = to;
			shotOut = true;
			pendingReel = PlayerShot();
			castReleaseClock = 0f;
			castReleasePending = true;
			foeBlockArmed = false;
			shotBlocked = false;
			BeginCast();
		}
	}

	private void BeginFoeGuard(float skip = 0f)
	{
		if (foeGuarding)
		{
			return;
		}
		foeSwinging = false;
		foeGuardHold = 0.3f;
		if (foeGuardReel == null || foeGuardReel.Frames == null || foeGuardReel.Frames.Length == 0)
		{
			foeGuarding = false;
			return;
		}
		foeGuardReel.Restart();
		if (skip > 0f)
		{
			foeGuardReel.Tick(skip);
		}
		foeGuarding = true;
	}

	private float BlockReadyTime()
	{
		return Mathf.Clamp(blockImpactOffset, 0.05f, Mathf.Max(0.05f, blockAnimationDuration));
	}

	private float BlockLeadTime()
	{
		return BlockReadyTime() + Mathf.Max(0f, blockSyncSlack);
	}

	private float ReactionDistance()
	{
		blockReactionDistance = Mathf.Max(0f, blockReactionDistance);
		float num = Mathf.Max(0.05f, projectileSpeed);
		float num2 = num * BlockLeadTime() + Mathf.Max(0f, projectileImpactRadius);
		if (blockReactionDistance <= 0.0001f)
		{
			return num2;
		}
		return blockReactionDistance * (num / AuthoredProjectileSpeed);
	}

	private float GuardFitRate()
	{
		float num = 0.7f;
		if (foeGuardReel != null && foeGuardReel.Frames != null && foeGuardReel.Frames.Length > 0)
		{
			num = (float)foeGuardReel.Frames.Length / Mathf.Max(0.01f, foeGuardReel.Fps);
		}
		return num / Mathf.Max(0.05f, blockAnimationDuration);
	}

	private void ArmFoeBlock(float timeToImpact)
	{
		float num = BlockReadyTime();
		foeBlockArmed = false;
		if (timeToImpact <= projectileImpactRadius / Mathf.Max(0.05f, projectileSpeed))
		{
			foeGuardRate = GuardFitRate();
			BeginFoeGuard(BlockReadyTime() * GuardFitRate());
			return;
		}
		if (timeToImpact <= BlockLeadTime())
		{
			float num2 = Mathf.Max(0.05f, timeToImpact);
			foeGuardRate = GuardFitRate() * ((num2 < num) ? (num / num2) : 1f);
			BeginFoeGuard((timeToImpact <= 0.02f) ? (num * GuardFitRate()) : 0f);
			return;
		}
		foeGuardRate = GuardFitRate();
		foeBlockArmed = true;
	}

	private void TickCastRelease(float dt)
	{
		castReleaseClock += dt;
		if (!(castReleaseClock < Mathf.Max(0f, castReleaseTime)))
		{
			castReleasePending = false;
			Vector2 vector = CastNorm();
			if (shotTo.x < vector.x + 0.08f)
			{
				shotTo.x = vector.x + 0.08f;
			}
			StartShot(outward: true, vector, shotTo, pendingReel);
			pendingReel = null;
			shotTravel = 0f;
			shotBlocked = false;
			shotSpan = Vector2.Distance(shotFrom, shotTo);
			if (shotSpan < 0.02f)
			{
				shotSpan = 0.4f;
			}
			ArmFoeBlock(Mathf.Max(0f, shotSpan - projectileImpactRadius) / Mathf.Max(0.05f, projectileSpeed));
		}
	}

	private void ConsiderFoeBlock(float remaining, float dt)
	{
		if (!foeBlockArmed || foeGuarding || shotBlocked || remaining > ReactionDistance())
		{
			return;
		}
		float num = Mathf.Max(0f, remaining) / Mathf.Max(0.05f, projectileSpeed);
		float num2 = BlockReadyTime();
		foeGuardRate = GuardFitRate() * ((num < num2) ? (num2 / Mathf.Max(0.05f, num)) : 1f);
		foeBlockArmed = false;
		BeginFoeGuard((num <= dt) ? (num2 * GuardFitRate()) : 0f);
	}

	private void BeginBlockedImpact()
	{
		if (shotBlocked)
		{
			return;
		}
		shotBlocked = true;
		foeBlockArmed = false;
		impactClock = 0f;
		shotReel?.Restart();
		Sprite frame = shotReel?.Tick(0f);
		float num = (shotSpan > 0.02f) ? Mathf.Clamp01(shotTravel / shotSpan) : 1f;
		PlaceShot(num);
		PresentFx(frame, 1f);
	}

	private void TickBlockedImpact(float dt)
	{
		impactClock += dt;
		Sprite frame = shotReel?.Tick(dt);
		float num = 0.2f;
		if (shotReel != null && shotReel.Frames != null && shotReel.Frames.Length > 0)
		{
			num = (float)shotReel.Frames.Length / Mathf.Max(0.01f, shotReel.Fps);
		}
		float num2 = (shotSpan > 0.02f) ? Mathf.Clamp01(shotTravel / shotSpan) : 1f;
		PlaceShot(num2);
		float num3 = 1f;
		if (impactClock >= num - 0.12f)
		{
			num3 = Mathf.Clamp01((num - impactClock) / 0.12f);
		}
		PresentFx(frame, num3);
		if (impactClock >= num)
		{
			EndShot();
		}
	}

	private void TickOutgoingFlight(float dt)
	{
		float num = Mathf.Max(0.05f, projectileSpeed);
		float num2 = shotTravel + num * dt;
		float num3 = shotSpan - num2;
		ConsiderFoeBlock(num3, dt);
		float num4 = Mathf.Max(0f, shotSpan - projectileImpactRadius);
		if (num2 >= num4)
		{
			shotTravel = num4;
			if (!foeGuarding)
			{
				foeGuardRate = GuardFitRate();
				foeBlockArmed = false;
				BeginFoeGuard(BlockReadyTime() * GuardFitRate());
			}
			BeginBlockedImpact();
			return;
		}
		shotTravel = num2;
		float u2 = (shotSpan > 0.02f) ? Mathf.Clamp01(shotTravel / shotSpan) : 1f;
		PlaceShot(u2);
		PresentFx(shotReel?.FrameAt(u2), ShotAlpha(Mathf.Clamp(u2, 0.15f, 0.9f)));
	}

	private void LooseEnemy()
	{
		foeGuarding = false;
		foeGuardHold = 0f;
		if (foeAtkReel != null)
		{
			foeAtkReel.Restart();
		}
		foeSwinging = true;
		if (!(fx == null) && !(picture == null))
		{
			float num = picture.rect.height;
			float num2 = picture.rect.width;
			if (num < 8f)
			{
				num = 900f;
			}
			if (num2 < 8f)
			{
				num2 = 1600f;
			}
			float num3 = ((actor != null) ? actor.rectTransform.sizeDelta.y : (num * 0.2f));
			if (num3 < 8f)
			{
				num3 = num * 0.2f;
			}
			float num4 = num3 * 0.75f;
			float num5 = (stageWorldLive ? (stageWorld.xMin + 0.8f * stageWorld.width) : 0.8f);
			float num6 = (stageWorldLive ? (stageWorld.yMin + 0.08f * stageWorld.height) : 0.08f);
			float num7 = num5 + -0.5361f * num4 / num2;
			float y = num6 + 0.55840003f * num3 / num;
			Vector2 from = (foe != null && foe.color.a > 0.05f) ? BodyNorm(foe.rectTransform, 0.44f, 0.58f) : new Vector2(num7, y);
			from.x = Mathf.Clamp01(from.x);
			from.y = Mathf.Clamp01(from.y);
			Vector2 to = ((actor != null) ? BodyNorm(actor.rectTransform, 0.48f, 0.58f) : new Vector2(from.x - 0.4f, from.y));
			if (to.x > from.x - 0.08f)
			{
				to.x = from.x - 0.08f;
			}
			StartShot(outward: false, from, to, FoeShot());
		}
	}

	private FrameReel PlayerShot()
	{
		if (dustReel != null && dustReel.Frames != null && dustReel.Frames.Length > 0)
		{
			return dustReel;
		}
		return TakeSpell();
	}

	private FrameReel FoeShot()
	{
		if (poisonReel != null && poisonReel.Frames != null && poisonReel.Frames.Length > 0)
		{
			return poisonReel;
		}
		return TakeSpell();
	}

	private FrameReel TakeSpell()
	{
		if (spellbook == null || spellbook.Length == 0)
		{
			return sparkReel;
		}
		return spellbook[UnityEngine.Random.Range(0, spellbook.Length)];
	}

	private Vector2 BodyNorm(RectTransform rt, float fx, float fy)
	{
		float num = ((picture != null) ? picture.rect.width : 1600f);
		float num2 = ((picture != null) ? picture.rect.height : 900f);
		if (num < 8f)
		{
			num = 1600f;
		}
		if (num2 < 8f)
		{
			num2 = 900f;
		}
		if (rt == null)
		{
			return new Vector2(fx, fy);
		}
		Vector2 anchorMin = rt.anchorMin;
		Vector2 pivot = rt.pivot;
		Vector2 sizeDelta = rt.sizeDelta;
		return new Vector2(anchorMin.x + (fx - pivot.x) * sizeDelta.x / num, anchorMin.y + (fy - pivot.y) * sizeDelta.y / num2);
	}

	private Vector2 CastNorm()
	{
		if (castPoint != null && picture != null && picture.rect.width > 8f && picture.rect.height > 8f)
		{
			Rect rect = picture.rect;
			Vector3 vector = picture.InverseTransformPoint(castPoint.position);
			return new Vector2((vector.x - rect.xMin) / rect.width, (vector.y - rect.yMin) / rect.height);
		}
		RectTransform rectTransform = actor.rectTransform;
		float num = ((picture != null) ? picture.rect.height : 900f);
		float num2 = ((picture != null) ? picture.rect.width : 500f);
		if (num < 8f)
		{
			num = 900f;
		}
		if (num2 < 8f)
		{
			num2 = 500f;
		}
		float num3 = rectTransform.sizeDelta.y / num;
		float num4 = rectTransform.sizeDelta.x / num2;
		float num5 = ((rectTransform.anchorMin.x < 0.5f) ? 1f : (-1f));
		return new Vector2(rectTransform.anchorMin.x + num5 * num4 * 0.04000002f, rectTransform.anchorMin.y + num3 * 0.63f);
	}

	private void TrackShotToHand()
	{
		if (shotOut && !(castPoint == null) && shotLive)
		{
			Vector2 vector = CastNorm();
			Vector2 vector2 = shotTo - shotFrom;
			if (vector2.x < 0.05f)
			{
				vector2.x = 0.4f;
			}
			shotFrom = vector;
			shotTo = vector + vector2;
		}
	}

	private void StartShot(bool outward, Vector2 from, Vector2 to, FrameReel reel)
	{
		shotOut = outward;
		shotFrom = from;
		shotTo = to;
		shotTime = 0f;
		shotLive = true;
		fxBlend = 1f;
		shotReel = reel;
		reel?.Restart();
		Sprite sprite = reel?.Tick(0f);
		if (sprite != null)
		{
			fx.sprite = sprite;
			fx.preserveAspect = true;
		}
		if (fxGhost != null)
		{
			fxGhost.color = new Color(1f, 1f, 1f, 0f);
		}
		fx.transform.SetAsLastSibling();
		PlaceShot(0f);
	}

	private void EndShot()
	{
		shotLive = false;
		castReleasePending = false;
		foeBlockArmed = false;
		shotBlocked = false;
		shotTravel = 0f;
		impactClock = 0f;
		pendingReel = null;
		if (fx != null)
		{
			fx.color = new Color(1f, 1f, 1f, 0f);
			fx.rectTransform.localScale = Vector3.one;
		}
		if (fxGhost != null)
		{
			fxGhost.color = new Color(1f, 1f, 1f, 0f);
			fxGhost.rectTransform.localScale = Vector3.one;
		}
	}

	private void TickShot(float dt)
	{
		if (IsBlocking() && (shotOut || castReleasePending))
		{
			EndShot();
		}
		else if (!(fx == null) && !GameLocked)
		{
			if (castReleasePending)
			{
				TickCastRelease(dt);
			}
			if (shotLive)
			{
				if (shotBlocked)
				{
					TickBlockedImpact(dt);
				}
				else if (shotOut && IsFight(mode))
				{
					TickOutgoingFlight(dt);
				}
				else
				{
					shotTime += dt;
					float num = (IsFight(mode) ? 1.15f : 0.64f);
					float num2 = Mathf.Clamp01(shotTime / num);
					bool holdIncoming = TrackFight() && !shotOut;
					if (holdIncoming)
					{
						num2 = Mathf.Min(num2, 0.72f);
					}
					TrackShotToHand();
					PlaceShot(num2);
					Sprite frame = shotReel?.FrameAt(num2);
					float alpha = ShotAlpha(num2);
					PresentFx(frame, alpha);
					if (!holdIncoming && num2 >= 1f)
					{
						EndShot();
					}
				}
			}
		}
	}

	private float ShotAlpha(float u)
	{
		float num = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.12f)));
		float num2 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.92f, 1f, u));
		return num * num2;
	}

	private void PlaceShot(float u)
	{
		float t = (shotOut ? Mathf.Clamp01(u) : Mathf.SmoothStep(0f, 1f, u));
		Vector2 vector = Vector2.Lerp(shotFrom, shotTo, t);
		RectTransform rectTransform = fx.rectTransform;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		Vector2 anchorMin = (rectTransform.anchorMax = vector);
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.localScale = new Vector3(shotOut ? (-1f) : 1f, 1f, 1f);
		float num = ((actor != null) ? actor.rectTransform.sizeDelta.y : 0f);
		if (num < 8f)
		{
			float num2 = ((picture != null) ? picture.rect.height : 900f);
			if (num2 < 8f)
			{
				num2 = 900f;
			}
			num = num2 * 0.2f;
		}
		float num3 = num * ((mode == Mode.Spar) ? 0.55f : 0.42f);
		float num4 = Mathf.Lerp(t: shotOut ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.42f)) : Mathf.SmoothStep(0f, 1f, u), a: shotOut ? (num3 * 0.36f) : (num3 * 0.72f), b: num3);
		rectTransform.sizeDelta = new Vector2(num4, num4);
		float a = ShotAlpha(u);
		fx.color = new Color(1f, 1f, 1f, a);
	}

	private void PresentFx(Sprite frame, float alpha)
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
		float num = Mathf.SmoothStep(0f, 1f, fxBlend);
		fx.color = new Color(1f, 1f, 1f, alpha * num);
		if (!(fxGhost == null))
		{
			CopyRect(fx.rectTransform, fxGhost.rectTransform);
			fxGhost.rectTransform.localScale = fx.rectTransform.localScale;
			float num2 = ((fxGhost.sprite != null) ? (1f - num) : 0f);
			fxGhost.color = new Color(1f, 1f, 1f, alpha * num2);
		}
	}

	private void TickBand(Beat step, float dt, bool failOnLeave)
	{
		prompt.text = (IsFight(mode) && access.FightHints) ? FightBandPrompt(step) : BandLine(step);
		bool flag = mode == Mode.Alchemy && AlchemyReading();
		if (!flag && sense.A.Value >= 0.9f)
		{
			Miss("Максимум — провал");
		}
		else if (sense.A.InBand)
		{
			outside = 0f;
			accum += dt;
			if (accum >= step.Hold)
			{
				Pass("Держите ровно");
			}
		}
		else if (!flag && (accum > 0.12f) & failOnLeave)
		{
			outside += dt;
			if (outside > 0.2f)
			{
				Miss("Вышли из полосы");
			}
		}
	}

	private void TickRamp(Beat step, float dt, bool vine)
	{
		if (!vine && mode == Mode.Alchemy && AlchemyReading() && phase == 0)
		{
			prompt.text = "Канал A, сжатие: начните с 14–30%. Выше 34% — рывок.";
			float value = sense.A.Value;
			if (value >= 0.14f && value <= 0.3f)
			{
				rampLive = true;
				clock = 0f;
				jerkTime = 0f;
			}
			else if (value < 0.14f)
			{
				rampLive = false;
			}
			return;
		}
		if (phase == 0)
		{
			float value = sense.A.Value;
			if (!rampLive)
			{
				prompt.text = "Канал A, сжатие: начните с 14–30%. Выше 34% — рывок.";
				if (value > 0.34f)
				{
					Miss("Рывок");
				}
				else if (value >= 0.14f && value <= 0.3f)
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
			float t = ((step.Ramp <= 0.01f) ? 1f : Mathf.Clamp01(clock / step.Ramp));
			float num = Mathf.Lerp(0.2f, 0.55f, t);
			prompt.text = "Канал A: плавно к " + Pct(num) + ", от 20% до 55%. Отклонение больше 14% дольше 0,3 с — рывок.";
			if (Mathf.Abs(value - num) > 0.14f)
			{
				jerkTime += dt;
			}
			else
			{
				jerkTime = Mathf.Max(0f, jerkTime - dt * 0.5f);
			}
			if (jerkTime > 0.3f)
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
				if (!vine && mode == Mode.Alchemy)
				{
					hintAge = 0f;
				}
			}
			MoveVine(vine, 0f);
		}
		else if (phase == 1)
		{
			prompt.text = (vine ? "Канал A: держите 40–60%. Уход из полосы дольше 0,2 с — падение." : ("Канал A: теперь держите 40–60% " + Seconds(step.Hold) + " с. 90% или уход дольше 0,2 с — промах."));
			bool flag = !vine && mode == Mode.Alchemy && AlchemyReading();
			if (!flag && sense.A.Value >= 0.9f)
			{
				Miss("Максимум — провал");
				return;
			}
			if (!sense.A.InBand)
			{
				if (!flag)
				{
					outside += dt;
					if (outside > 0.2f)
					{
						Miss(vine ? "Упали с лозы" : "Вышли из полосы");
					}
				}
				return;
			}
			outside = 0f;
			accum += dt;
			MoveVine(vine, Mathf.Clamp01(accum / Mathf.Max(0.1f, step.Hold)));
			if (accum >= step.Hold)
			{
				if (!vine)
				{
					Pass("Пламя ровное");
					return;
				}
				phase = 2;
				clock = 0f;
			}
		}
		else
		{
			prompt.text = "Отпустите канал A ниже 18% за 1,5 с. Выше 70% — промах.";
			clock += dt;
			MoveVine(vine: true, 1f);
			if (sense.A.Value >= 0.7f)
			{
				Miss("Не зажимайте");
			}
			else if (sense.A.Value < 0.18f)
			{
				Pass("Вверх");
			}
			else if (clock > 1.5f)
			{
				Miss("Поздно отпустили");
			}
		}
	}

	private void MoveVine(bool vine, float sunk)
	{
	}

	private void TickJump(float dt)
	{
		title.text = "Испытание ловкости";
		SetSprite(prop, null);
		SetSprite(propB, null);
		if (mode == Mode.Jumps)
		{
			PrepareAgility();
			float channel = (agilityChannelB ? sense.B.Value : sense.A.Value);
			agilityRun.Tick(dt, channel);
			title.text = (agilityLevel + 1) + ". " + agilityRun.Title;
			if (agilityRun.Cleared)
			{
				RememberStep(AgilityDoneKey, agilityLevel);
				if (!agilityFinishSaid)
				{
					agilityFinishSaid = true;
					if (Say(new DialogueReel.Line[2]
					{
						new DialogueReel.Line("Герой", "Получилось! Отличный маршрут.", "hero_joy"),
						new DialogueReel.Line("Герой", "Вот это был прыжок!", "hero_laugh")
					}, ShowAgilityPlaque))
					{
						return;
					}
				}
				if (dialogue != null && dialogue.Open)
				{
					return;
				}
				ShowAgilityPlaque();
			}
			prompt.text = agilityRun.Hint;
			air = (agilityRun.Pose == 1) ? Air.Rise : ((agilityRun.Pose == 2) ? Air.Fall : Air.Ground);
			airTime = agilityRun.AirTime;
			hop = 0f;
			return;
		}
		if (air == Air.Ground)
		{
			hop = 0f;
			if (mode == Mode.Jumps)
			{
				float num = (agilityChannelB ? sense.B.Value : sense.A.Value);
				string text = (agilityChannelB ? "Канал B, раскрытие" : "Канал A, сжатие");
				if (!jumpArmed)
				{
					prompt.text = "Сначала отпустите " + text + " ниже " + Pct(agilityRestMax) + ". Новый прыжок — после приземления.";
					if (num <= agilityRestMax)
					{
						jumpArmed = true;
					}
					return;
				}
				prompt.text = text + ": поднимите до " + Pct(agilityJumpMin) + "–" + Pct(agilityJumpMax) + ". Сильнее жать не нужно.";
				if (num >= agilityJumpMin)
				{
					jumpArmed = false;
					air = Air.Rise;
					airTime = 0f;
					if (jumpReel != null)
					{
						jumpReel.Restart();
					}
				}
				return;
			}
			prompt.text = (jumpArmed ? "Канал A, сжатие: импульс от 35% и ниже 70%, сразу отпустите. Сильный жест не прыгает." : "Сначала оба канала ниже 22%. Потом короткий импульс A. Следующий — после приземления.");
			if (!jumpArmed)
			{
				if (sense.Resting)
				{
					jumpArmed = true;
				}
				sense.A.Consume();
				sense.B.Consume();
				return;
			}
			GestureKind gestureKind = sense.A.Consume();
			sense.B.Consume();
			if (gestureKind == GestureKind.Impulse)
			{
				jumpArmed = false;
				air = Air.Rise;
				airTime = 0f;
				if (jumpReel != null)
				{
					jumpReel.Restart();
				}
			}
			return;
		}
		sense.A.Consume();
		sense.B.Consume();
		airTime += dt;
		if (air == Air.Rise)
		{
			prompt.text = "Прыжок. Следующий импульс примется только после приземления.";
			float num = Mathf.Clamp01(airTime / 0.72f);
			hop = 0.48f * (1f - (1f - num) * (1f - num));
			if (num >= 1f)
			{
				air = Air.Fall;
				airTime = 0f;
				if (fallReel != null)
				{
					fallReel.Restart();
				}
			}
		}
		else if (air == Air.Fall)
		{
			prompt.text = "Падение. Ждите приземления.";
			float num2 = Mathf.Clamp01(airTime / 0.8f);
			hop = 0.48f * (1f - num2 * num2);
			if (num2 >= 1f)
			{
				air = Air.Land;
				airTime = 0f;
				hop = 0f;
			}
		}
		else
		{
			prompt.text = ((mode == Mode.Jumps) ? ("Приземление. Отпустите " + (agilityChannelB ? "канал B" : "канал A") + " ниже " + Pct(agilityRestMax) + ".") : "Приземление. Новый прыжок — когда оба канала снова ниже 22%.");
			hop = 0f;
			if (airTime >= 0.36f)
			{
				air = Air.Ground;
				airTime = 0f;
				jumpArmed = ((mode == Mode.Jumps) ? false : sense.Resting);
			}
		}
	}

	private void Miss(string why)
	{
		if (mode == Mode.Alchemy && AlchemyReading())
		{
			return;
		}
		string told = Pretty(why);
		Flash(told, bad: true);
		if (lesson != null && lesson.Mortal)
		{
			hp--;
			if (hp <= 0)
			{
				if (IsFight(mode))
				{
					ShowFightDefeat();
					return;
				}
				hp = 5;
				beat = 0;
				Flash(told + ". Удар прошёл, схватка сначала.", bad: true);
			}
			else if (fightLevel >= 0 && !fightMissSaid && Say(new DialogueReel.Line[2]
			{
				new DialogueReel.Line("Герой", "Чёрт, не получилось.", "alchemy_pose_1"),
				new DialogueReel.Line("Противник", "Слишком медленно!", "foe_idle")
			}, BeginBeat))
			{
				fightMissSaid = true;
				return;
			}
		}
		BeginBeat();
	}

	private void Pass(string why)
	{
		if (mode == Mode.Alchemy)
		{
			if (!alchemyPassQueued && !alchemyBetween)
			{
				alchemyPassQueued = true;
			}
			return;
		}
		Flash(why, bad: false);
		beat++;
		if (lesson != null && beat >= lesson.Beats.Length)
		{
			AdvanceLesson();
		}
		else if (fightLevel >= 0 && !fightCheerSaid && Say(new DialogueReel.Line[1]
		{
			new DialogueReel.Line("Герой", "Есть!", "alchemy_pose_1")
		}, BeginBeat))
		{
			fightCheerSaid = true;
		}
		else
		{
			BeginBeat();
		}
	}

	private void CommitAlchemyPass()
	{
		alchemyBetween = false;
		alchemyPassQueued = false;
		beat++;
		BeginAlchemyStir();
		if (lesson != null && beat >= lesson.Beats.Length)
		{
			AdvanceLesson();
		}
		else
		{
			BeginBeat();
		}
	}

	private void BeginBeat()
	{
		phase = 0;
		clock = 0f;
		beatRest = (IsFight(mode) ? 0.8f : 0f);
		accum = 0f;
		outside = 0f;
		jerkTime = 0f;
		rampLive = false;
		gate = false;
		hintAge = 0f;
		alchemyPassQueued = false;
		alchemyBetween = false;
		alchemyFresh = mode == Mode.Alchemy;
		alchemyRisePrev = -1f;
		sense.Clear();
		if (!keepGuard)
		{
			guardHeld = false;
		}
		keepGuard = false;
		foeSwinging = false;
		foeGuarding = false;
		foeGuardHold = 0f;
		foeGuardRate = 1f;
		foeBlockArmed = false;
		castHeld = false;
		if (foe != null && IsFight(mode))
		{
			SetSprite(foe, "foe_idle");
		}
		if (lesson != null)
		{
			title.text = lesson.Title + "   " + Mathf.Min(beat + 1, lesson.Beats.Length) + "/" + lesson.Beats.Length;
			if (beat < lesson.Beats.Length)
			{
				string text = Describe(lesson.Beats[beat]);
				if (mode == Mode.Alchemy && prompt.text != text)
				{
					DismissFeedback();
				}
				prompt.text = text;
			}
			SetSprite(prop, lesson.Prop);
			SetSprite(propB, null);
			HideFx();
			ApplyStand();
		}
	}

	private void AdvanceLesson()
	{
		if (mode == Mode.Alchemy)
		{
			int num = AlchemyIndex();
			if (num + 1 < Alchemy().Length)
			{
				lesson = Alchemy()[num + 1];
				beat = 0;
				BeginBeat();
			}
			else
			{
				PlayerPrefs.SetInt("tt_courtyards", 1);
				PlayerPrefs.Save();
				ShowVictory("Зелье готово.\nИспытание ловкости и тренировочный бой открыты.", next: false);
			}
		}
		else if (mode == Mode.Vine)
		{
			ShowVictory("Лоза бросила вверх.\nИспытание ловкости пройдено.", next: false);
		}
		else if (mode == Mode.Spar)
		{
			if (fightLevel >= 0)
			{
				RememberStep(FightDoneKey, fightLevel);
				string victoryText = (fightLevel + 1) + ". " + lesson.Title + " пройдено";
				bool victoryNext = fightLevel < 9;
				if (!Say(new DialogueReel.Line[2]
				{
					new DialogueReel.Line("Герой", "Ха! А я говорил, что справлюсь.", "hero_laugh"),
					new DialogueReel.Line("Противник", "В этот раз тебе повезло.", "foe_idle")
				}, () => ShowVictory(victoryText, victoryNext)))
				{
					ShowVictory(victoryText, victoryNext);
				}
			}
			else
			{
				OpenBrief(4);
			}
		}
		else if (mode == Mode.Parry)
		{
			duel = 0;
			OpenBrief(5);
		}
		else if (mode == Mode.Duel)
		{
			duel++;
			if (duel < 3)
			{
				OpenBrief(5);
				return;
			}
			ShowVictory("Тень отступила.\nТренировочный бой пройден.", next: false);
		}
	}

	private void ShowVictory(string text, bool next)
	{
		victoryBody.text = text;
		if (victoryNext != null)
		{
			victoryNext.gameObject.SetActive(next);
		}
		Show(Mode.Victory);
	}

	private void ContinueAgility()
	{
		int next = agilityLevel + 1;
		if (next > 9 || next > PlayerPrefs.GetInt(AgilityDoneKey, 0))
		{
			return;
		}
		agilityLevel = next;
		StartAgility();
	}

	private void ContinueFight()
	{
		int next = fightLevel + 1;
		if (fightLevel < 0 || next > 9 || next > PlayerPrefs.GetInt(FightDoneKey, 0))
		{
			return;
		}
		fightLevel = next;
		StartFight();
	}

	private int AlchemyIndex()
	{
		Lesson[] array = Alchemy();
		for (int i = 0; i < array.Length; i++)
		{
			if (lesson != null && lesson.Title == array[i].Title)
			{
				return i;
			}
		}
		return 0;
	}

	private void Show(Mode next)
	{
		EndShot();
		standWarm = false;
		pageBlend = 0f;
		hudBlend = 0f;
		mode = next;
		paused = false;
		restHold = false;
		if (dialogue != null)
		{
			dialogue.Dismiss();
		}
		if (shell != null)
		{
			shell.CloseHandbook();
		}
		if (agilityFinish != null)
		{
			agilityFinish.SetActive(false);
		}
		if (fightDefeat != null)
		{
			fightDefeat.SetActive(false);
		}
		if (pauseGlyph != null)
		{
			pauseGlyph.sprite = pauseSprite;
		}
		bool shellMenu = shell != null && shell.Ready && next == Mode.Menu;
		menuPage.SetActive(next == Mode.Menu && !shellMenu);
		if (shell != null)
		{
			shell.ShowMenu(next == Mode.Menu, HasValidSave());
			shell.ShowAlchemy(next == Mode.AlchemyPick, "");
			shell.ShowCourts(next == Mode.Map);
			shell.ShowSettings(next == Mode.Settings);
			shell.ShowHelp(next == Mode.Help);
			shell.ShowSupport(next == Mode.Support);
			shell.HideBrief();
			shell.HideTrack();
			shell.HideAccess();
			if (next == Mode.Settings)
			{
				shell.SetHand(rig.RightHand);
			}
			if (next != Mode.Alchemy)
			{
				shell.HideResult();
				shell.HideReward();
			}
		}
		mapPage.SetActive(next == Mode.Map && (shell == null || !shell.CourtsReady));
		settingsPage.SetActive(next == Mode.Settings && (shell == null || !shell.SettingsReady));
		helpPage.SetActive(next == Mode.Help && (shell == null || !shell.HelpReady));
		victoryPage.SetActive(next == Mode.Victory);
		if (briefPage != null)
		{
			briefPage.SetActive(value: false);
		}
		bool flag = IsPlay(next);
		controls.gameObject.SetActive(flag && slidersOpen);
		if (stage != null)
		{
			stage.gameObject.SetActive(flag);
		}
		title.gameObject.SetActive(flag);
		prompt.gameObject.SetActive(flag);
		if (next == Mode.Menu)
		{
			RefreshMenu();
		}
		if (next == Mode.Map)
		{
			RefreshLocks();
		}
		alchemyPlaying = false;
		if (!IsPlay(next))
		{
			labToolsOpen = false;
			labToolsBlend = 0f;
			if (labToolsToggle != null)
			{
				labToolsToggle.gameObject.SetActive(false);
			}
		}
		if (alchemyBook != null)
		{
			if (next != Mode.Alchemy)
			{
				alchemyBook.Dismiss();
			}
			alchemyBook.SetAvailable(false);
		}
		if (alchemyShelf != null)
		{
			if (next != Mode.Alchemy)
			{
				alchemyShelf.Dismiss();
			}
			alchemyShelf.SetAvailable(false);
		}
		if (campaign != null && next != Mode.Alchemy)
		{
			campaign.Hide();
		}
		if (brewReel != null)
		{
			brewReel.Restart();
		}
		switch (next)
		{
		case Mode.Alchemy:
			PlayLoop("alchemy");
			break;
		case Mode.Menu:
		case Mode.Map:
		case Mode.Settings:
		case Mode.Help:
		case Mode.Support:
		case Mode.Victory:
		case Mode.AlchemyPick:
			ShowMenuBack();
			break;
		case Mode.Rope:
		case Mode.Vine:
			PlayLoop("bridge");
			break;
		case Mode.Jumps:
			ShowCanyon();
			break;
		default:
			PlayLoop("ruins");
			break;
		}
		if (next == Mode.Map || !flag)
		{
			PoseKey((next == Mode.Map || next == Mode.Menu || next == Mode.AlchemyPick) ? null : "mage_1", aspect: true);
			SetSprite(prop, null);
			SetSprite(propB, null);
			HideFx();
		}
		ApplyStand();
		if (next == Mode.Settings)
		{
			TintHand();
		}
		if (next != Mode.Jumps && agilityRun != null)
		{
			agilityRun.Hide();
		}
	}

	private void OpenBrief(int kind)
	{
		briefKind = kind;
		string text;
		string text2;
		string text3;
		switch (kind)
		{
		case 2:
			text = "Испытание ловкости";
			text2 = "Острова над пропастью. Дальность прыжка зависит от силы сжатия.";
			text3 = "Канал A: сожмите от 40% и отпустите. Слабое сжатие — короткий прыжок, сильное — дальний. Следующий прыжок после приземления и отпускания ниже 12%.";
			break;
		case 3:
			text = "Искры";
			text2 = "В коридоре встреча. Удар выпускает искру, блок её гасит.";
			text3 = "Удар — канал A, импульс от 35% и ниже 70%. Блок — канал B, 70–90%, снаряд не выходит.";
			break;
		case 4:
			text = "Оттолкни";
			text2 = "Жест должен совпасть со знаком. Слишком сильный максимум ломает приём.";
			text3 = "A1 — импульс от 35% и ниже 70%. A3 и B3 — 70–90%. 90% и выше — провал.";
			break;
		case 5:
			text = "Теневая схватка";
			text2 = "Тень повторяет знаки зала и двора. Ошибка снимает одну жизнь из пяти.";
			text3 = "Импульс A или B: 35–70%. Сильное: 70–90%. Полоса защиты: канал A, 40–60%.";
			break;
		default:
			text = "Алхимический зал";
			text2 = "Рецепт написан под номером уровня. Ингредиент не выбирается кнопкой.";
			text3 = "Выполните жест из книги каналами A и B. После трёх жестов зелье проверяется. Неверный состав начинает варку заново.";
			break;
		}
		PresentBrief(text, text2, text3);
	}

	private void OfferLevelBrief(int court, int level)
	{
		pendingCourt = court;
		pendingLevel = level;
		briefKind = 10;
		string title;
		string situation;
		string task;
		if (court == 1)
		{
			title = "Алхимия · уровень " + level;
			situation = level == 1 ? "Первое зелье." : (level == 2 ? "Второе зелье." : "Третий учебный опыт.");
			task = level == 1
				? "Здесь вы научитесь варить зелье. Откройте книгу в правом нижнем углу — в ней жесты для каждого ингредиента. Нужны три компонента подряд. После жеста отпустите оба канала."
				: (level == 2
					? "Снова три ингредиента из книги. Если жест не засчитался, отпустите каналы ниже 22% и повторите. Стеллаж над книгой хранит уже сваренные зелья."
					: "После этой варки следующие рецепты придётся собирать самим. Пока сверяйтесь с жестами в книге: три ингредиента подряд попадают в котёл.");
		}
		else if (court == 2)
		{
			title = "Ловкость · уровень " + (level + 1);
			situation = "Острова над пропастью.";
			task = level == 0
				? "Здесь вам предстоит улучшить показатели своей ловкости. Сожмите канал A от 40% и отпустите: слабое сжатие — короткий прыжок, сильное — дальний. Следующий прыжок после приземления и отпускания ниже 12%."
				: (level == 1
					? "Сила сжатия по-прежнему задаёт дальность. Не удерживайте канал в воздухе. Если сорвётесь, вы вернётесь на первый остров этого маршрута."
					: "Смотрите на расстояние до острова и подбирайте силу. Финиш — последний остров. После него управление блокируется.");
		}
		else
		{
			title = "Бой · уровень " + (level + 1);
			situation = "Схватка с противником.";
			task = level == 0
				? "Противник стоит справа. Знак на экране — нужный жест. Короткий удар: канал A, 35–70%, затем отпустите. Блок: канал B, 70–90%. 90% и выше — промах."
				: (level == 1
					? "Удар выпускает магическую пыль, противник отвечает ядовитым облаком. Блок гасит снаряд. Жизни показаны сердцами сверху."
					: "Оба канала нужно отпустить ниже 22% перед следующим знаком. Слишком ранний жест не засчитывается.");
		}
		PresentBrief(title, situation, task);
	}

	private void PresentBrief(string text, string text2, string text3)
	{
		if (briefTitle != null)
		{
			briefTitle.text = text;
		}
		if (briefSituation != null)
		{
			briefSituation.text = text2;
		}
		if (briefTask != null)
		{
			briefTask.text = text3;
		}
		if (menuPage != null)
		{
			menuPage.SetActive(value: false);
		}
		if (mapPage != null)
		{
			mapPage.SetActive(value: false);
		}
		if (shell != null)
		{
			shell.ShowCourts(false);
			shell.ShowMenu(false, false);
			shell.ShowSettings(false);
			shell.ShowHelp(false);
			shell.ShowAlchemy(false, "");
			shell.HideTrack();
		}
		if (settingsPage != null)
		{
			settingsPage.SetActive(value: false);
		}
		if (helpPage != null)
		{
			helpPage.SetActive(value: false);
		}
		if (victoryPage != null)
		{
			victoryPage.SetActive(value: false);
		}
		if (stage != null)
		{
			stage.gameObject.SetActive(value: false);
		}
		bool shellBrief = shell != null && shell.BriefReady;
		if (shellBrief)
		{
			shell.ShowBrief(text, text2, text3);
		}
		if (briefPage != null)
		{
			briefPage.SetActive(!shellBrief);
		}
		pageBlend = 0f;
	}

	private void BackBrief()
	{
		int court = pendingCourt;
		int kind = briefKind;
		pendingCourt = 0;
		pendingLevel = -1;
		briefKind = 0;
		if (briefPage != null)
		{
			briefPage.SetActive(value: false);
		}
		if (shell != null)
		{
			shell.HideBrief();
		}
		if (court == 1)
		{
			OpenAlchemyPick();
		}
		else if (court == 2)
		{
			OpenAgilityTrack();
		}
		else if (court == 3)
		{
			OpenFightTrack();
		}
		else if (kind == 1)
		{
			Show(Mode.Menu);
		}
		else
		{
			Show(Mode.Map);
		}
	}

	private void ConfirmBrief()
	{
		RememberRun();
		int num = briefKind;
		int court = pendingCourt;
		int level = pendingLevel;
		briefKind = 0;
		pendingCourt = 0;
		pendingLevel = -1;
		if (briefPage != null)
		{
			briefPage.SetActive(value: false);
		}
		if (shell != null)
		{
			shell.HideBrief();
		}
		if (num == 10)
		{
			if (court == 1)
			{
				StartLab(level);
			}
			else if (court == 2)
			{
				agilityLevel = level;
				StartAgility();
			}
			else
			{
				fightLevel = level;
				StartFight();
			}
			return;
		}
		switch (num)
		{
		case 2:
			StartAgility();
			break;
		case 3:
			StartFight();
			break;
		case 4:
			StartParry();
			break;
		case 5:
			StartDuel();
			break;
		case 1:
			OpenAlchemyPick();
			break;
		}
	}

	private void OpenAlchemyPick()
	{
		lesson = null;
		beat = 0;
		if (campaign != null)
		{
			campaign.CloseLab();
		}
		if (shell == null || !shell.Ready)
		{
			Show(Mode.Alchemy);
			if (campaign != null)
			{
				campaign.OpenMap();
			}
			return;
		}
		Show(Mode.AlchemyPick);
	}

	private void StartLab(int index)
	{
		if (campaign == null || !AlchemyLab.LevelOpen(index))
		{
			return;
		}
		RememberRun();
		hp = 5;
		lesson = null;
		beat = 0;
		Show(Mode.Alchemy);
		if (shell != null)
		{
			shell.ShowAlchemy(false, "");
			shell.HideResult();
			shell.HideReward();
		}
		campaign.OpenLevel(index);
	}

	private void StartAlchemy()
	{
		OpenAlchemyPick();
	}

	private void StartAgility()
	{
		RememberRun();
		lesson = null;
		air = Air.Ground;
		airTime = 0f;
		hop = 0f;
		jumpArmed = false;
		Show(Mode.Jumps);
		PrepareAgility();
		agilityRun.Begin(picture, agilityLevel);
		agilityFinishSaid = false;
		title.text = (agilityLevel + 1) + ". " + agilityRun.Title;
		prompt.text = agilityRun.Hint;
		OfferAgilityIntro();
		PoseKey("jump_1", aspect: true);
		SetSprite(prop, null);
		SetSprite(propB, null);
		HideFx();
		ApplyStand();
	}

	private void PrepareAgility()
	{
		if (agilityRun == null)
		{
			agilityRun = new AgilityRun();
		}
		agilityRun.Tune(agilityJumpMin, access.Release, agilitySignalSmooth, agilityJumpVyMin, agilityJumpVyMax, agilityJumpVxMin, agilityJumpVxMax, agilityGravity);
		agilityRun.SetGuide(access.JumpGuide);
	}

	private void OpenAgilityTrack()
	{
		OpenTrack(agility: true);
	}

	private void OpenFightTrack()
	{
		OpenTrack(agility: false);
	}

	private void OpenTrack(bool agility)
	{
		if (shell == null || !shell.Ready)
		{
			if (agility)
			{
				agilityLevel = 0;
				StartAgility();
			}
			else
			{
				fightLevel = 0;
				StartFight();
			}
			return;
		}
		int done = PlayerPrefs.GetInt(agility ? AgilityDoneKey : FightDoneKey, 0);
		shell.ShowCourts(false);
		shell.ShowMenu(false, false);
		shell.ShowTrack(agility ? "Испытание ловкости" : "Тренировочный бой", "", null, done, agility);
	}

	private void StartTrack(int index)
	{
		int done = PlayerPrefs.GetInt(shell != null && shell.TrackAgility ? AgilityDoneKey : FightDoneKey, 0);
		if (index > done)
		{
			return;
		}
		bool agility = shell != null && shell.TrackAgility;
		if (index < 3)
		{
			OfferLevelBrief(agility ? 2 : 3, index);
			return;
		}
		if (agility)
		{
			agilityLevel = index;
			StartAgility();
		}
		else
		{
			fightLevel = index;
			StartFight();
		}
	}

	private static void RememberStep(string key, int level)
	{
		int done = PlayerPrefs.GetInt(key, 0);
		if (level == done && done < 10)
		{
			PlayerPrefs.SetInt(key, done + 1);
			PlayerPrefs.Save();
		}
	}

	private void StartFight()
	{
		RememberRun();
		hp = 5;
		lesson = (fightLevel >= 0) ? FightCourse(fightLevel) : Spar();
		beat = 0;
		Show(Mode.Spar);
		BeginBeat();
		fightCheerSaid = false;
		fightMissSaid = false;
		OfferFightIntro();
	}

	private void StartParry()
	{
		hp = 5;
		lesson = Parry();
		beat = 0;
		Show(Mode.Parry);
		BeginBeat();
	}

	private void StartDuel()
	{
		hp = 5;
		lesson = Duel(duel);
		beat = 0;
		Show(Mode.Duel);
		BeginBeat();
	}

	private string StatusLine()
	{
		string text = rig.Source + "  ·  " + rig.Link;
		if (lesson != null && lesson.Mortal)
		{
			return "Жизнь " + hp + "/5    " + text;
		}
		if (mode == Mode.Jumps || mode == Mode.Rope || mode == Mode.Vine)
		{
			return "Мост    " + text;
		}
		return text;
	}

	private void DismissFeedback()
	{
		feedbackLeft = 0f;
		feedbackAge = 0f;
		if (feedback != null)
		{
			feedback.text = "";
		}
	}

	private void Flash(string word, bool bad)
	{
		feedbackBad = bad;
		feedback.text = word;
		feedbackAge = 0f;
		feedbackLeft = (bad ? 1.7f : 1.45f);
		if (bad)
		{
			edgeTime = 0.85f;
		}
	}

	private void TickFeedback(float dt)
	{
		if (edgeTime > 0f)
		{
			edgeTime = Mathf.Max(0f, edgeTime - dt);
		}
		float num = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackAge / 0.24f));
		float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeTime / 0.45f));
		float num3 = ((edgeTime > 0f) ? (num * num2) : 0f);
		Color color = new Color(0.55f, 0.32f, 0.18f, 0.16f * num3);
		if (rimTop != null)
		{
			rimTop.color = color;
		}
		if (rimBottom != null)
		{
			rimBottom.color = color;
		}
		if (rimLeft != null)
		{
			rimLeft.color = color;
		}
		if (rimRight != null)
		{
			rimRight.color = color;
		}
		if (feedback == null)
		{
			return;
		}
		if (feedbackLeft <= 0f)
		{
			feedback.text = "";
			if (missPlate != null)
			{
				missPlate.color = new Color(0.16f, 0.08f, 0.04f, 0f);
			}
			return;
		}
		feedbackAge += dt;
		feedbackLeft -= dt;
		float num4 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackAge / 0.28f));
		float num5 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(feedbackLeft / 0.5f));
		float num6 = num4 * num5;
		if (missPlate != null)
		{
			if (feedbackBad)
			{
				missPlate.color = new Color(0.36f, 0.16f, 0.07f, 0.78f * num6);
			}
			else
			{
				missPlate.color = new Color(0.22f, 0.12f, 0.05f, 0.7f * num6);
			}
		}
		if (feedbackBad)
		{
			feedback.color = new Color(0.98f, 0.91f, 0.8f, num6);
		}
		else
		{
			feedback.color = new Color(0.93f, 0.8f, 0.52f, 0.92f * num6);
		}
		feedback.rectTransform.localScale = Vector3.one;
		if (feedbackLeft <= 0f)
		{
			feedback.text = "";
		}
	}

	private void TickPages(float dt)
	{
		pageBlend = Mathf.MoveTowards(pageBlend, 1f, dt / 0.32f);
		float u = Mathf.SmoothStep(0f, 1f, pageBlend);
		EasePage(menuPage, u);
		EasePage(mapPage, u);
		EasePage(settingsPage, u);
		EasePage(helpPage, u);
		EasePage(victoryPage, u);
		EasePage(briefPage, u);
	}

	private void EasePage(GameObject page, float u)
	{
		if (!(page == null) && page.activeSelf)
		{
			CanvasGroup canvasGroup = page.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = page.AddComponent<CanvasGroup>();
			}
			canvasGroup.alpha = u;
			canvasGroup.blocksRaycasts = u > 0.55f;
			page.transform.localScale = Vector3.one;
		}
	}

	private void TickHud(float dt)
	{
		if (!(stage == null) && stage.gameObject.activeSelf)
		{
			hudBlend = Mathf.MoveTowards(hudBlend, 1f, dt / 0.34f);
			float alpha = Mathf.SmoothStep(0f, 1f, hudBlend);
			CanvasGroup canvasGroup = stage.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = stage.gameObject.AddComponent<CanvasGroup>();
			}
			canvasGroup.alpha = alpha;
		}
	}

	private void HideFx()
	{
		shotLive = false;
		if (fx != null)
		{
			fx.color = new Color(1f, 1f, 1f, 0f);
			fx.rectTransform.localScale = Vector3.one;
		}
		if (fxGhost != null)
		{
			fxGhost.color = new Color(1f, 1f, 1f, 0f);
			fxGhost.rectTransform.localScale = Vector3.one;
		}
	}

	private static string Pct(float value)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
	}

	private bool GameLocked => paused || (dialogue != null && dialogue.Open) || FightDefeatOpen;

	private bool FightDefeatOpen => fightDefeat != null && fightDefeat.activeSelf;

	private bool InputLocked => GameLocked || restHold;

	private bool ChannelsResting()
	{
		return access.A < 0.22f && access.B < 0.22f;
	}

	private bool Say(DialogueReel.Line[] lines, Action then)
	{
		if (dialogue == null || dialogue.Open || lines == null || lines.Length == 0)
		{
			return false;
		}
		DismissFeedback();
		return dialogue.Play(lines, () =>
		{
			then?.Invoke();
			restHold = IsPlay(mode);
		});
	}

	private void ShowAgilityPlaque()
	{
		if (agilityFinish == null || agilityFinish.activeSelf)
		{
			return;
		}
		bool more = agilityLevel < 9;
		if (agilityNext != null)
		{
			agilityNext.gameObject.SetActive(more);
		}
		if (agilityAgain != null)
		{
			StyleMenuButton(agilityAgain, primary: !more);
		}
		agilityFinish.SetActive(true);
		agilityFinish.transform.SetAsLastSibling();
	}

	private void ShowFightDefeat()
	{
		if (fightDefeat == null)
		{
			RestartBout();
			return;
		}
		if (dialogue != null)
		{
			dialogue.Dismiss();
		}
		DismissFeedback();
		HideFx();
		fightDefeat.SetActive(true);
		fightDefeat.transform.SetAsLastSibling();
	}

	private void RestartBout()
	{
		if (fightDefeat != null)
		{
			fightDefeat.SetActive(false);
		}
		fightCheerSaid = false;
		fightMissSaid = false;
		hp = 5;
		beat = 0;
		BeginBeat();
	}

	private void OfferAlchemyIntro(int level)
	{
		if (alchemyIntroSeen.Contains(level))
		{
			return;
		}
		DialogueReel.Line[] lines = level == 1
			? new DialogueReel.Line[3]
			{
				new DialogueReel.Line("Герой", "Посмотрим, что сегодня получится сварить.", "alchemy_pose_1"),
				new DialogueReel.Line("Герой", "Все доступные мне ингредиенты — в этой книге. Открой её, если забудешь жест.", "alchemy_pose_13", "book_icon"),
				new DialogueReel.Line("Герой", "Книга прячется за круглой кнопкой внизу справа. Нажми её — и книжка выедет.", "alchemy_pose_1")
			}
			: new DialogueReel.Line[2]
			{
				new DialogueReel.Line("Герой", "Посмотрим, что сегодня получится сварить.", "alchemy_pose_1"),
				new DialogueReel.Line("Герой", "В рецепте три ингредиента. Главное — ничего не перепутать.", "alchemy_pose_13")
			};
		if (Say(lines, null))
		{
			alchemyIntroSeen.Add(level);
		}
	}

	private void OfferAlchemyDrop(int ingredient)
	{
		if (campaign == null || alchemyDropSeen.Contains(campaign.RewardLevel))
		{
			return;
		}
		if (Say(new DialogueReel.Line[1]
		{
			new DialogueReel.Line("Герой", "Есть! Этот ингредиент нам пригодится.", "alchemy_pose_1")
		}, null))
		{
			alchemyDropSeen.Add(campaign.RewardLevel);
		}
	}

	private bool OfferAlchemyReward()
	{
		if (campaign == null || alchemyRewardSeen.Contains(campaign.RewardLevel))
		{
			return false;
		}
		if (!Say(new DialogueReel.Line[3]
		{
			new DialogueReel.Line("Герой", "Получилось! Отличное сочетание.", "hero_joy"),
			new DialogueReel.Line("Герой", "Зелье сразу ушло в хранилище. Это стеллаж рядом с книгой.", "hero_laugh", "potion_shelf"),
			new DialogueReel.Line("Герой", "Открой круглую кнопку внизу справа — и стеллаж выедет.", "alchemy_pose_1")
		}, () =>
		{
			if (shell != null && campaign != null && campaign.RewardOpen)
			{
				shell.ShowReward(campaign.RewardLevel);
			}
		}))
		{
			return false;
		}
		alchemyRewardSeen.Add(campaign.RewardLevel);
		return true;
	}

	private bool OfferAlchemyFail()
	{
		if (campaign == null || alchemyFailSeen.Contains(campaign.RewardLevel))
		{
			return false;
		}
		if (!Say(new DialogueReel.Line[2]
		{
			new DialogueReel.Line("Герой", "Хм, что-то пошло не так.", "alchemy_pose_1"),
			new DialogueReel.Line("Герой", "Попробуем изменить сочетание.", "alchemy_pose_13")
		}, () =>
		{
			if (shell != null && campaign != null && campaign.ResultOpen)
			{
				shell.ShowResult(campaign.ResultOk, campaign.ResultTitle, campaign.ResultBody, campaign.CanNext);
			}
		}))
		{
			return false;
		}
		alchemyFailSeen.Add(campaign.RewardLevel);
		return true;
	}

	private void OfferAgilityIntro()
	{
		if (agilityIntroSeen.Contains(agilityLevel))
		{
			return;
		}
		if (Say(new DialogueReel.Line[2]
		{
			new DialogueReel.Line("Герой", "Главное — не торопиться.", "alchemy_pose_1"),
			new DialogueReel.Line("Герой", "Посмотрим, насколько далеко я смогу забраться.", "alchemy_pose_13")
		}, null))
		{
			agilityIntroSeen.Add(agilityLevel);
		}
	}

	private void OfferAgilityFall()
	{
		if (agilityFallSeen.Contains(agilityLevel) || (dialogue != null && dialogue.Open))
		{
			return;
		}
		if (Say(new DialogueReel.Line[2]
		{
			new DialogueReel.Line("Герой", "Немного не рассчитал.", "alchemy_pose_1"),
			new DialogueReel.Line("Герой", "Ладно, попробуем ещё раз.", "alchemy_pose_13")
		}, null))
		{
			agilityFallSeen.Add(agilityLevel);
		}
	}

	private void OfferFightIntro()
	{
		if (fightLevel < 0 || fightIntroSeen.Contains(fightLevel))
		{
			return;
		}
		if (Say(new DialogueReel.Line[2]
		{
			new DialogueReel.Line("Герой", "Ну что, готов?", "alchemy_pose_1"),
			new DialogueReel.Line("Противник", "Посмотрим, на что ты способен.", "foe_idle")
		}, null))
		{
			fightIntroSeen.Add(fightLevel);
		}
	}

	private void TogglePause()
	{
		if (dialogue != null && dialogue.Open)
		{
			return;
		}
		if (IsPlay(mode))
		{
			paused = !paused;
			if (pauseGlyph != null)
			{
				pauseGlyph.sprite = paused ? playSprite : pauseSprite;
			}
			if (!paused)
			{
				sense.Clear();
			}
		}
	}

	private void RefreshLocks()
	{
		agilityLock.text = "Испытание ловкости";
		fightLock.text = "Тренировочный бой";
	}

	private void RefreshMenu()
	{
		bool save = HasValidSave();
		if (playLabel != null)
		{
			playLabel.text = "Играть";
		}
		if (menuContinue != null)
		{
			menuContinue.gameObject.SetActive(true);
		}
		if (shell != null)
		{
			shell.ShowMenu(mode == Mode.Menu, save);
		}
	}

	private void StartNew()
	{
		Show(Mode.Map);
	}

	private void ContinueRun()
	{
		Show(Mode.Map);
	}

	private static bool HasValidSave()
	{
		if (!ProgressInRange())
		{
			return false;
		}
		if (PlayerPrefs.GetInt(SaveMarkKey, 0) == 1)
		{
			return true;
		}
		if (PlayerPrefs.GetInt(AgilityDoneKey, 0) > 0 || PlayerPrefs.GetInt(FightDoneKey, 0) > 0)
		{
			return true;
		}
		int bits = PlayerPrefs.GetInt("tt_potion_bits", 0);
		int open = PlayerPrefs.GetInt("tt_potion_open", 1);
		return bits != 0 || open > 1;
	}

	private static bool ProgressInRange()
	{
		int agility = PlayerPrefs.GetInt(AgilityDoneKey, 0);
		int fight = PlayerPrefs.GetInt(FightDoneKey, 0);
		int bits = PlayerPrefs.GetInt("tt_potion_bits", 0);
		int open = PlayerPrefs.HasKey("tt_potion_open") ? PlayerPrefs.GetInt("tt_potion_open", 1) : 1;
		return agility >= 0 && agility <= 10 && fight >= 0 && fight <= 10 && bits >= 0 && bits <= 1023 && open >= 1 && open <= 11;
	}

	private static void RememberRun()
	{
		if (!ProgressInRange() || PlayerPrefs.GetInt(SaveMarkKey, 0) == 1)
		{
			return;
		}
		PlayerPrefs.SetInt(SaveMarkKey, 1);
		PlayerPrefs.Save();
	}

	private void SetHand(bool right)
	{
		rig.RightHand = right;
		rig.Save();
		TintHand();
		if (shell != null)
		{
			shell.SetHand(right);
		}
		OrderBars();
	}

	private void TintHand()
	{
		Tint(leftHand, !rig.RightHand);
		Tint(rightHand, rig.RightHand);
	}

	private static void Tint(Button button, bool on)
	{
		if (button == null)
		{
			return;
		}
		Image component = button.GetComponent<Image>();
		if (component != null)
		{
			component.color = Color.white;
		}
		ColorBlock colors = button.colors;
		if (on)
		{
			colors.normalColor = new Color(0.78f, 0.52f, 0.18f, 0.96f);
			colors.highlightedColor = new Color(0.9f, 0.64f, 0.26f, 1f);
			colors.pressedColor = new Color(0.52f, 0.32f, 0.1f, 0.98f);
		}
		else
		{
			colors.normalColor = new Color(0.26f, 0.12f, 0.06f, 0.55f);
			colors.highlightedColor = new Color(0.4f, 0.22f, 0.1f, 0.7f);
			colors.pressedColor = new Color(0.16f, 0.08f, 0.04f, 0.78f);
		}
		colors.selectedColor = colors.highlightedColor;
		button.colors = colors;
		TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
		if (componentInChildren != null)
		{
			componentInChildren.rectTransform.localScale = Vector3.one;
			componentInChildren.color = (on ? new Color(0.24f, 0.1f, 0.04f, 1f) : new Color(0.96f, 0.9f, 0.78f, 0.92f));
		}
		Image[] componentsInChildren = button.GetComponentsInChildren<Image>(includeInactive: true);
		Color color = (on ? new Color(0.98f, 0.86f, 0.52f, 0.95f) : new Color(0.9f, 0.74f, 0.4f, 0.32f));
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(componentsInChildren[i] == null) && !(componentsInChildren[i].gameObject.name != "Edge"))
			{
				componentsInChildren[i].color = color;
				componentsInChildren[i].rectTransform.localScale = Vector3.one;
			}
		}
	}

	private static string MotionWord(float value, float delta)
	{
		if (delta > 0.04f)
		{
			return "набор";
		}
		if (delta < -0.04f)
		{
			return "отпускание";
		}
		if (value >= 0.4f && value <= 0.6f)
		{
			return "полоса";
		}
		if (value >= 0.22f)
		{
			return "удержание";
		}
		return "покой";
	}

	private string ReadyWord()
	{
		if (mode == Mode.Jumps && agilityRun != null && agilityRun.Active)
		{
			if (agilityRun.JumpClosed)
			{
				return "Прыжок закрыт";
			}
			if (agilityRun.JumpCharging)
			{
				return "Набор прыжка";
			}
			if (agilityRun.JumpReady)
			{
				return "Можно прыгать";
			}
			return "В полёте";
		}
		if (IsFight(mode))
		{
			if (beatRest > 0f)
			{
				return "Пауза, ввод не читается";
			}
			if (!gate)
			{
				return "Жду отпускания";
			}
			if (phase == 1)
			{
				return "Тишина";
			}
			if (phase == 3)
			{
				return "Знак принят";
			}
			return "Можно делать знак";
		}
		if (mode == Mode.Alchemy)
		{
			return access.A < 0.22f && access.B < 0.22f ? "Можно начинать жест" : "Жест идёт";
		}
		return access.A < 0.22f && access.B < 0.22f ? "Покой" : "Канал активен";
	}

	private void OrderBars()
	{
		if (!(sliderA == null))
		{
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
	}

	private void SyncBars()
	{
		if (sliderA != null)
		{
			if (!dragA.Dragging)
			{
				sliderA.SetValueWithoutNotify(rig.Close);
			}
			if (!dragB.Dragging)
			{
				sliderB.SetValueWithoutNotify(rig.Open);
			}
			channelReadout.text = "<color=#78C785>A " + Pct(access.A) + "</color>    <color=#73A8C7>B " + Pct(access.B) + "</color>";
			channelReadout.color = Color.white;
		}
		if (meterLineA != null)
		{
			meterLineA.text = "<color=#78C785>A " + Pct(access.A) + "</color>  " + MotionWord(access.A, access.DeltaA);
		}
		if (meterLineB != null)
		{
			meterLineB.text = "<color=#73A8C7>B " + Pct(access.B) + "</color>  " + MotionWord(access.B, access.DeltaB);
		}
		if (playMeters != null)
		{
			bool lab = IsPlay(mode);
			playMeters.text = lab
				? ReadyWord()
				: ("<color=#78C785>A " + Pct(access.A) + "</color>  " + MotionWord(access.A, access.DeltaA) + "\n<color=#73A8C7>B " + Pct(access.B) + "</color>  " + MotionWord(access.B, access.DeltaB) + "\n" + ReadyWord());
			playMeters.rectTransform.localScale = Vector3.one;
		}
		float step = Time.unscaledDeltaTime * 3.4f;
		meterShownA = Mathf.MoveTowards(meterShownA, access.A, step);
		meterShownB = Mathf.MoveTowards(meterShownB, access.B, step);
		PaintMeter(meterFillA, meterShownA);
		PaintMeter(meterFillB, meterShownB);
		if (linkDot != null)
		{
			bool external = rig.External;
			linkDot.color = (external ? new Color(0.62f, 0.74f, 0.42f, 0.95f) : new Color(0.45f, 0.28f, 0.14f, 0.4f));
		}
	}

	private void ApplyLayout()
	{
		if (safe == null || scaler == null)
		{
			return;
		}
		FitCanvas();
		Rect safeArea = Screen.safeArea;
		Rect pixelRect = scaler.GetComponent<Canvas>().pixelRect;
		if (!(pixelRect.width < 1f) && !(pixelRect.height < 1f))
		{
			safe.anchorMin = new Vector2(safeArea.xMin / pixelRect.width, safeArea.yMin / pixelRect.height);
			safe.anchorMax = new Vector2(safeArea.xMax / pixelRect.width, safeArea.yMax / pixelRect.height);
			safe.offsetMin = new Vector2(16f, 16f);
			safe.offsetMax = new Vector2(-16f, -16f);
			if (shell != null)
			{
				shell.FitSafe();
			}
			picture.anchorMin = Vector2.zero;
			picture.anchorMax = Vector2.one;
			stage.anchorMin = Vector2.zero;
			stage.anchorMax = Vector2.one;
			float num = safe.rect.width;
			if (num < 32f)
			{
				num = 1920f;
			}
			bool alchemyDock = mode == Mode.Alchemy;
			float dockWidth = (alchemyDock ? Mathf.Clamp(num * 0.16f, 260f, 340f) : Mathf.Clamp(num * 0.18f, 320f, 400f));
			float num2 = (dockNorm = Mathf.Clamp(dockWidth / num, alchemyDock ? 0.14f : 0.16f, alchemyDock ? 0.2f : 0.24f));
			bool flag = rig.RightHand;
			controls.anchorMin = new Vector2(0f, 0.12f);
			controls.anchorMax = new Vector2(num2, 0.94f);
			picture.offsetMin = Vector2.zero;
			picture.offsetMax = Vector2.zero;
			stage.offsetMin = Vector2.zero;
			stage.offsetMax = Vector2.zero;
			controls.offsetMin = Vector2.zero;
			controls.offsetMax = Vector2.zero;
			float b = 244f / Mathf.Max(num, 32f);
			float x = ((debugHud && !flag) ? (num2 + 0.012f) : 0.018f);
			float x2 = ((debugHud & flag) ? (1f - num2 - 0.012f) : (1f - Mathf.Max(0.02f, b)));
			if (IsPlay(mode))
			{
				x = 0.018f;
				x2 = 1f - Mathf.Clamp(480f / num, 0.22f, 0.38f);
				if (slidersOpen)
				{
					x = Mathf.Max(x, num2 + 0.012f);
				}
				if (controls != null)
				{
					controls.gameObject.SetActive(slidersOpen);
				}
			}
			RectTransform rectTransform = ((title != null) ? (title.transform.parent as RectTransform) : null);
			if (rectTransform != null)
			{
				rectTransform.anchorMin = new Vector2(x, 1f);
				rectTransform.anchorMax = new Vector2(x2, 1f);
				rectTransform.pivot = new Vector2(0.5f, 1f);
				rectTransform.anchoredPosition = new Vector2(0f, -8f);
				float banner = 116f;
				RectTransform rule = rectTransform.Find("Rule") as RectTransform;
				if (mode == Mode.Alchemy || mode == Mode.Jumps || IsFight(mode))
				{
					banner = 214f;
					StretchZone(title.rectTransform, 0.03f, 0.78f, 0.72f, 0.98f);
					if (rule != null)
					{
						StretchZone(rule, 0.03f, 0.74f, 0.97f, 0.77f);
					}
					StretchZone(prompt.rectTransform, 0.03f, 0.03f, 0.97f, 0.72f);
				}
				else
				{
					StretchZone(title.rectTransform, 0.03f, 0.6f, 0.74f, 0.96f);
					if (rule != null)
					{
						StretchZone(rule, 0.03f, 0.54f, 0.97f, 0.59f);
					}
					StretchZone(prompt.rectTransform, 0.03f, 0.05f, 0.97f, 0.52f);
				}
				rectTransform.sizeDelta = new Vector2(0f, banner);
				if (title != null)
				{
					title.fontSize = (mode == Mode.Alchemy || mode == Mode.Jumps || IsFight(mode)) ? 42f : 40f;
				}
				if (prompt != null)
				{
					prompt.fontSize = (mode == Mode.Alchemy || mode == Mode.Jumps || IsFight(mode)) ? 34f : 38f;
				}
				rectTransform.localScale = Vector3.one;
			}
			PlaceMessage();
			PlaceMeters();
			PlaceHudButtons();
			FitColumns();
			ApplyStand();
			PaintHud();
			if (backdrop != null && player != null && player.clip != null && (player.isPlaying || player.frame > 0))
			{
				backdrop.color = Color.white;
			}
		}
	}

	private void PlaceMessage()
	{
		if (!(missPlate == null) && !(feedback == null))
		{
			RectTransform rectTransform = missPlate.rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 1f));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.localScale = Vector3.one;
			string text = feedback.text ?? "";
			float x = 128f;
			float y = 40f;
			if (text.Length > 0)
			{
				Vector2 preferredValues = feedback.GetPreferredValues(text, 520f, 0f);
				x = Mathf.Clamp(preferredValues.x + 36f, 128f, 560f);
				y = Mathf.Clamp(preferredValues.y + 18f, 40f, 132f);
			}
			rectTransform.sizeDelta = new Vector2(x, y);
			rectTransform.anchoredPosition = new Vector2(0f, -144f);
		}
	}

	private void PlaceMeters()
	{
		if (!(meterPanel == null))
		{
			RectTransform rectTransform = meterPanel;
			Vector2 anchorMin = (meterPanel.anchorMax = new Vector2(1f, 1f));
			rectTransform.anchorMin = anchorMin;
			meterPanel.pivot = new Vector2(1f, 1f);
			meterPanel.anchoredPosition = new Vector2(-12f, -8f);
			bool lab = IsPlay(mode);
			meterPanel.sizeDelta = (lab ? new Vector2(460f, 124f) : new Vector2(260f, 84f));
			meterPanel.localScale = Vector3.one;
			if (meterTrackA != null)
			{
				meterTrackA.gameObject.SetActive(lab);
				StretchZone(meterTrackA, 0.38f, 0.768f, 0.985f, 0.832f);
			}
			if (meterTrackB != null)
			{
				meterTrackB.gameObject.SetActive(lab);
				StretchZone(meterTrackB, 0.38f, 0.418f, 0.985f, 0.482f);
			}
			if (meterLineA != null)
			{
				meterLineA.gameObject.SetActive(lab);
				StretchZone(meterLineA.rectTransform, 0.03f, 0.62f, 0.35f, 0.98f);
			}
			if (meterLineB != null)
			{
				meterLineB.gameObject.SetActive(lab);
				StretchZone(meterLineB.rectTransform, 0.03f, 0.3f, 0.35f, 0.6f);
			}
			if (playMeters != null)
			{
				playMeters.enableAutoSizing = true;
				playMeters.fontSizeMin = 16f;
				playMeters.fontSizeMax = lab ? 20f : 26f;
				playMeters.overflowMode = TextOverflowModes.Ellipsis;
				playMeters.textWrappingMode = TextWrappingModes.Normal;
				if (lab)
				{
					StretchZone(playMeters.rectTransform, 0.03f, 0.02f, 0.97f, 0.28f);
				}
				else
				{
					StretchZone(playMeters.rectTransform, 0f, 0f, 1f, 1f);
					playMeters.rectTransform.offsetMin = new Vector2(12f, 6f);
					playMeters.rectTransform.offsetMax = new Vector2(-16f, -6f);
				}
			}
		}
	}

	private void PlaceHudButtons()
	{
		if (hudButtons != null)
		{
			RectTransform rectTransform = hudButtons;
			Vector2 anchorMin = (hudButtons.anchorMax = Vector2.zero);
			rectTransform.anchorMin = anchorMin;
			hudButtons.pivot = Vector2.zero;
			bool agilityHud = mode == Mode.Jumps;
			hudButtons.anchoredPosition = new Vector2(12f, agilityHud ? 8f : 14f);
			hudButtons.sizeDelta = new Vector2(400f, 96f);
			hudButtons.localScale = Vector3.one;
			if (handbookButton != null)
			{
				handbookButton.gameObject.SetActive(mode != Mode.Alchemy && mode != Mode.Jumps && !IsFight(mode));
			}
		}
	}

	private void PlaceLife()
	{
		if (lifeRoot == null || actor == null)
		{
			return;
		}
		lifeRoot.SetParent(actor.transform, false);
		lifeRoot.anchorMin = new Vector2(0.5f, 0f);
		lifeRoot.anchorMax = new Vector2(0.5f, 0f);
		lifeRoot.pivot = new Vector2(0.5f, 1f);
		lifeRoot.anchoredPosition = Vector2.zero;
		lifeRoot.sizeDelta = new Vector2(168f, 32f);
		lifeRoot.localScale = Vector3.one;
		lifeRoot.SetAsLastSibling();
	}

	private void PaintHud()
	{
		bool flag = IsPlay(mode) && lesson != null && lesson.Mortal;
		if (lifeRoot != null)
		{
			lifeRoot.gameObject.SetActive(flag);
			lifeRoot.localScale = Vector3.one;
		}
		int num = Mathf.Clamp(hp, 0, 5);
		if (lifePips != null)
		{
			for (int i = 0; i < lifePips.Length; i++)
			{
				if (!(lifePips[i] == null))
				{
					if (!flag)
					{
						lifePips[i].color = new Color(0.9f, 0.74f, 0.4f, 0f);
					}
					else if (i < num)
					{
						lifePips[i].color = new Color(0.86f, 0.12f, 0.14f, 1f);
					}
					else
					{
						lifePips[i].color = new Color(0.45f, 0.1f, 0.12f, 0.38f);
					}
				}
			}
		}
		if (!(progressFill == null))
		{
			bool flag2 = lesson != null && lesson.Beats != null && lesson.Beats.Length != 0 && (mode == Mode.Alchemy || IsFight(mode));
			float b = (flag2 ? Mathf.Clamp01((float)Mathf.Min(beat, lesson.Beats.Length) / (float)lesson.Beats.Length) : 1f);
			RectTransform rectTransform = progressFill.rectTransform;
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, b), 1f);
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			rectTransform.localScale = Vector3.one;
			progressFill.color = (flag2 ? new Color(0.95f, 0.82f, 0.46f, 0.95f) : new Color(0.9f, 0.74f, 0.4f, 0.55f));
		}
	}

	private void OpenHandbookHere()
	{
		if (shell == null || !shell.Ready || GameLocked || mode == Mode.Alchemy)
		{
			return;
		}
		if (dialogue != null && dialogue.Open)
		{
			return;
		}
		if (campaign != null && (campaign.RewardOpen || campaign.ResultOpen))
		{
			return;
		}
		int section = 0;
		if (mode == Mode.Alchemy || mode == Mode.AlchemyPick)
		{
			section = 1;
		}
		else if (IsFight(mode))
		{
			section = 3;
		}
		else if (mode == Mode.Jumps)
		{
			section = 2;
		}
		shell.OpenHandbook(section);
	}

	private void ToggleLabTools()
	{
		labToolsOpen = !labToolsOpen;
	}

	private void ToggleSliders()
	{
		slidersOpen = !slidersOpen;
		debugHud = slidersOpen;
		if (sliderToggle != null)
		{
			Transform fill = sliderToggle.transform.Find("Fill");
			Image well = fill != null ? fill.GetComponent<Image>() : sliderToggle.GetComponent<Image>();
			if (well != null)
			{
				well.color = slidersOpen ? new Color(0.48f, 0.28f, 0.16f, 0.96f) : UiKit.Well;
			}
		}
		if (controls != null)
		{
			controls.gameObject.SetActive(IsPlay(mode) && slidersOpen);
		}
	}

	private void SetDebugHud(bool on)
	{
		if (on != slidersOpen)
		{
			ToggleSliders();
		}
	}

	private void FitCanvas()
	{
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		scaler.dynamicPixelsPerUnit = 1f;
	}

	private void FitColumns()
	{
		if (!(safe == null))
		{
			float width = safe.rect.width;
			if (!(width < 32f))
			{
				float width2 = Mathf.Clamp(width * 0.48f, 520f, 880f);
				SizeColumn(menuPage, width2);
				SizeColumn(mapPage, width2);
				SizeColumn(settingsPage, width2);
				SizeColumn(helpPage, width2);
				SizeColumn(victoryPage, width2);
			}
		}
	}

	private static void SizeColumn(GameObject column, float width)
	{
		if (!(column == null))
		{
			RectTransform rectTransform = (RectTransform)column.transform;
			if (!(Mathf.Abs(rectTransform.sizeDelta.x - width) < 0.5f))
			{
				rectTransform.sizeDelta = new Vector2(width, rectTransform.sizeDelta.y);
			}
		}
	}

	private void ApplyStand()
	{
		if (mode != Mode.Alchemy)
		{
			HideAlchemyTable();
		}
		if (picture == null || actor == null)
		{
			return;
		}
		if (mode == Mode.Map)
		{
			PoseKey(null, aspect: true);
			SetSprite(prop, null);
			SetSprite(propB, null);
			HideFx();
			HideFoe();
			return;
		}
		float num = picture.rect.height;
		if (num < 8f)
		{
			num = 900f;
		}
		bool flag = Screen.height >= Screen.width;
		float num2 = (flag ? 0.33f : 0.08f);
		bool flag2 = mode == Mode.Alchemy;
		bool flag3 = mode == Mode.Menu || mode == Mode.Settings || mode == Mode.Help || mode == Mode.Support || mode == Mode.Victory;
		bool flag4 = mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine;
		bool agilityCourse = mode == Mode.Jumps && agilityRun != null && agilityRun.Active;
		stageWorldLive = false;
		float num3 = (flag ? 0.504f : 0.588f);
		float x;
		float scale;
		float feet;
		if (agilityCourse)
		{
			agilityRun.Layout(picture);
			if (agilityRun.ConsumeSnap())
			{
				standWarm = false;
				if (!agilityRun.Cleared)
				{
					OfferAgilityFall();
				}
			}
			x = agilityRun.ScreenX;
			feet = agilityRun.ScreenY;
			scale = 0.3f;
		}
		else if (flag2)
		{
			x = 0.3f;
			feet = num2;
			scale = num3;
		}
		else if (flag3)
		{
			x = 0.16f;
			feet = num2;
			scale = num3;
		}
		else if (flag4)
		{
			Rect rect = (stageWorld = StageOf("bridge"));
			stageWorldLive = true;
			float num4 = rect.yMin + 0.4f * rect.height;
			scale = 0.36f * rect.height;
			feet = num4 + hop * scale;
			float num5 = rect.yMin + rect.height * 0.04f;
			float b = rect.yMax - scale - rect.height * 0.03f;
			feet = Mathf.Clamp(feet, num5, Mathf.Max(num5, b));
			x = rect.xMin + 0.52f * rect.width;
		}
		else
		{
			Rect rect2 = (stageWorld = StageOf("ruins"));
			stageWorldLive = true;
			VisibleLane(rect2, out float laneL, out float laneR);
			float aspect = Mathf.Max(1f, Screen.width) / Mathf.Max(1f, Screen.height);
			scale = Mathf.Lerp(0.46f, 0.38f, Mathf.InverseLerp(1.6f, 2.33f, aspect));
			feet = Mathf.Clamp(rect2.yMin + 0.08f * rect2.height, 0.04f, 0.16f);
			float num6 = 0.92f - scale;
			if (feet > num6)
			{
				feet = num6;
			}
			x = Mathf.Lerp(laneL, laneR, 0.22f);
			if (!rig.RightHand)
			{
				float num7 = ((picture.rect.width > 8f) ? (num * scale * 0.68f / picture.rect.width) : 0.1f);
				float num8 = dockNorm + num7 * 0.55f;
				if (x < num8)
				{
					x = Mathf.Min(num8, Mathf.Lerp(laneL, laneR, 0.28f));
				}
			}
		}
		if ((Screen.width > Screen.height && !rig.RightHand) & flag4 & !agilityCourse)
		{
			x = 1f - x;
		}
		if (stageWorldLive)
		{
			if (IsFight(mode))
			{
				VisibleLane(stageWorld, out float laneL, out float laneR);
				x = Mathf.Clamp(x, laneL, laneR);
			}
			else
			{
				float num9 = stageWorld.width * 0.06f;
				x = Mathf.Clamp(x, stageWorld.xMin + num9, stageWorld.xMax - num9);
			}
		}
		SmoothStand(ref x, ref feet, ref scale);
		float num10 = num * scale;
		float num11;
		if (flag2)
		{
			num11 = num10 * 0.75f;
		}
		else
		{
			num11 = ((actor.sprite != null && actor.sprite.rect.height > 1f) ? (num10 * (actor.sprite.rect.width / actor.sprite.rect.height)) : (num10 * 0.72f));
		}
		RectTransform rectTransform = actor.rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(feet)));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = new Vector2(num11, num10);
		actor.preserveAspect = !flag2;
		PlaceLife();
		float num12 = 0.2f;
		float num13 = 0.58f;
		if (Screen.width > Screen.height && !rig.RightHand)
		{
			num12 = 1f - num12;
			num13 = 1f - num13;
		}
		float x2;
		float x3;
		float height;
		float height2;
		float anchorY;
		float anchorY2;
		if (flag4 && stageWorldLive)
		{
			float num14 = ((picture.rect.width > 8f) ? (num11 / picture.rect.width) : 0.08f);
			if (mode == Mode.Vine)
			{
				x2 = x;
			}
			else
			{
				x2 = ((mode == Mode.Jumps) ? num12 : (x - num14 * 0.13f));
			}
			x3 = ((mode == Mode.Jumps) ? num13 : (x + num14 * 0.4f));
			height = ((mode == Mode.Vine) ? (num10 * 1.09f) : (num10 * 0.32f));
			height2 = num10 * 0.32f;
			anchorY = ((mode == Mode.Vine) ? (feet + scale) : feet);
			anchorY2 = ((mode == Mode.Jumps) ? (feet + scale * 0.12f) : feet);
		}
		else
		{
			if (mode == Mode.Vine)
			{
				x2 = x;
			}
			else
			{
				x2 = ((mode == Mode.Jumps) ? num12 : (x - 0.08f));
			}
			x3 = ((mode == Mode.Jumps) ? num13 : (x + 0.16f));
			height = num * ((mode == Mode.Vine) ? 0.55f : 0.16f);
			height2 = num * 0.16f;
			anchorY = ((mode == Mode.Vine) ? (feet + 0.5f) : feet);
			anchorY2 = ((mode == Mode.Jumps) ? (feet + 0.06f) : feet);
		}
		PlaceSceneProp(prop, x2, anchorY, height, mode == Mode.Vine);
		PlaceSceneProp(propB, x3, anchorY2, height2, hanging: false);
		if (fx != null)
		{
			if (fx.sprite == null || fx.color.a < 0.01f)
			{
				fx.color = new Color(1f, 1f, 1f, (fx.sprite == null) ? 0f : fx.color.a);
			}
			if (flag2)
			{
				RectTransform rectTransform2 = fx.rectTransform;
				anchorMin = (rectTransform2.anchorMax = rectTransform.anchorMin);
				rectTransform2.anchorMin = anchorMin;
				rectTransform2.pivot = new Vector2(0.5f, 0f);
				rectTransform2.anchoredPosition = Vector2.zero;
				rectTransform2.sizeDelta = rectTransform.sizeDelta;
				fx.preserveAspect = false;
			}
			else if (!shotLive)
			{
				if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
				{
					if (!shotLive)
					{
						fx.color = new Color(1f, 1f, 1f, 0f);
						if (fxGhost != null)
						{
							fxGhost.color = new Color(1f, 1f, 1f, 0f);
						}
					}
				}
				else
				{
					PlaceFeet(fx.rectTransform, Mathf.Clamp01(x + 0.1f), feet + scale * 0.32f, num * scale * 0.42f);
				}
			}
		}
		if (flag2 && alchemySplit)
		{
			PlaceAlchemySplit(x, feet, num10);
		}
		else
		{
			HideAlchemyTable();
		}
		if (stageWorldLive && (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel))
		{
			Vector3 vector2 = new Vector3(0.27137178f, 0.03661017f, 0.6820339f);
			if (guardHeld && guardReel != null && GuardFits.Length != 0)
			{
				int num15 = Mathf.Clamp(guardReel.Index, 0, GuardFits.Length - 1);
				vector2 = GuardFits[num15];
			}
			else if (castHeld && castReel != null && CastFits.Length != 0)
			{
				int num16 = Mathf.Clamp(AttackPose(castReel), 0, CastFits.Length - 1);
				vector2 = CastFits[num16];
			}
			rectTransform.pivot = new Vector2(vector2.x, vector2.y);
			rectTransform.localScale = Vector3.one;
			rectTransform.sizeDelta = new Vector2(num10 * vector2.z, num10);
			PlaceFoe(feet, num10, stageWorld);
		}
		else
		{
			HideFoe();
		}
		if (flag4)
		{
			PlaceAgilityFeet(x, feet, num10);
		}
	}

	private void PlaceAgilityFeet(float anchorX, float anchorY, float refH)
	{
		if (!(actor == null) && !(actor.sprite == null))
		{
			if (mode == Mode.Jumps)
			{
				bool falling = air == Air.Fall;
				Vector2[] soles = (falling ? AgilityFallSole : AgilityJumpSole);
				int soleIndex = 0;
				if (falling && fallReel != null)
				{
					soleIndex = fallReel.Index;
				}
				else if (!falling && air == Air.Rise && jumpReel != null)
				{
					soleIndex = jumpReel.Index;
				}
				if (soleIndex < 0 || soleIndex >= soles.Length)
				{
					soleIndex = 0;
				}
				Vector2 sole = soles[soleIndex];
				RectTransform agilityRect = actor.rectTransform;
				Vector2 agilityAnchor = (agilityRect.anchorMax = new Vector2(Mathf.Clamp01(anchorX), Mathf.Clamp01(anchorY)));
				agilityRect.anchorMin = agilityAnchor;
				agilityRect.pivot = sole;
				agilityRect.anchoredPosition = Vector2.zero;
				agilityRect.localScale = Vector3.one;
				agilityRect.sizeDelta = new Vector2(refH * (2f / 3f) * 1.2037f, refH * 0.9362f);
				actor.preserveAspect = true;
				return;
			}
			bool flag = air == Air.Fall;
			Vector4[] array = (flag ? FallFits : JumpFits);
			int num = 0;
			if (flag && fallReel != null)
			{
				num = fallReel.Index;
			}
			else if (!flag && air == Air.Rise && jumpReel != null)
			{
				num = jumpReel.Index;
			}
			if (num < 0 || num >= array.Length)
			{
				num = 0;
			}
			Vector4 vector = array[num];
			float num2 = (flag ? 0.75f : (2f / 3f));
			RectTransform rectTransform = actor.rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(Mathf.Clamp01(anchorX), Mathf.Clamp01(anchorY)));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(vector.x, vector.y);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.localScale = Vector3.one;
			rectTransform.sizeDelta = new Vector2(refH * num2 * vector.z, refH * vector.w);
			actor.preserveAspect = true;
		}
	}

	private void PlaceAlchemySplit(float anchorX, float anchorY, float canvasH)
	{
		int num = ((brewReel != null) ? brewReel.Index : 0);
		if (num < 0 || num >= AlchemyFits.Length)
		{
			num = 0;
		}
		Vector4 vector = AlchemyFits[num];
		Vector2 vector2 = new Vector2(Mathf.Clamp01(anchorX), Mathf.Clamp01(anchorY));
		RectTransform rectTransform = actor.rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = vector2);
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(vector.x, vector.y);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.localScale = Vector3.one;
		rectTransform.sizeDelta = new Vector2(canvasH * vector.z, canvasH * vector.w);
		actor.preserveAspect = true;
		if (!(alchemyTable == null))
		{
			if (!alchemyTable.gameObject.activeSelf)
			{
				alchemyTable.gameObject.SetActive(value: true);
			}
			float x = canvasH * 0.75f;
			RectTransform rectTransform2 = alchemyTable.rectTransform;
			anchorMin = (rectTransform2.anchorMax = vector2);
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.pivot = TableFit;
			rectTransform2.anchoredPosition = Vector2.zero;
			rectTransform2.localScale = Vector3.one;
			rectTransform2.sizeDelta = new Vector2(x, canvasH);
			if (alchemyTable.sprite == null)
			{
				SetSprite(alchemyTable, "alchemy_table");
			}
			alchemyTable.preserveAspect = true;
			alchemyTable.color = ((alchemyTable.sprite != null) ? Color.white : new Color(1f, 1f, 1f, 0f));
			int num2 = actor.transform.GetSiblingIndex();
			if (actorGhost != null)
			{
				num2 = Mathf.Max(num2, actorGhost.transform.GetSiblingIndex());
			}
			if (alchemyTable.transform.GetSiblingIndex() <= num2)
			{
				alchemyTable.transform.SetSiblingIndex(num2 + 1);
			}
		}
	}

	private void HideAlchemyTable()
	{
		if (!(alchemyTable == null))
		{
			alchemyTable.color = new Color(1f, 1f, 1f, 0f);
			if (alchemyTable.gameObject.activeSelf)
			{
				alchemyTable.gameObject.SetActive(value: false);
			}
		}
	}

	private static void VisibleLane(Rect world, out float left, out float right)
	{
		left = Mathf.Max(0.10f, world.xMin);
		right = Mathf.Min(0.90f, world.xMax);
		if (right - left < 0.48f)
		{
			left = 0.10f;
			right = 0.90f;
		}
	}

	private void PlaceFoe(float ground, float actorH, Rect world)
	{
		if (foe == null)
		{
			return;
		}
		if (foe.sprite == null)
		{
			SetSprite(foe, "foe_idle");
		}
		if (foe.sprite == null)
		{
			HideFoe();
			return;
		}
		VisibleLane(world, out float left, out float right);
		float value = Mathf.Lerp(left, right, 0.82f);
		float picW = (picture != null && picture.rect.width > 8f) ? picture.rect.width : 1920f;
		float spriteW = actorH * 0.75f / picW;
		value = Mathf.Clamp(value, left + spriteW * 0.35f, right - spriteW * 0.45f);
		Vector3 vector = new Vector3(0.42587477f, 0.040745858f, 0.75f);
		if (foeGuarding && foeGuardReel != null && FoeGuardFits.Length != 0)
		{
			int num2 = Mathf.Clamp(foeGuardReel.Index, 0, FoeGuardFits.Length - 1);
			vector = FoeGuardFits[num2];
		}
		else if (foeSwinging && foeAtkReel != null && FoeAtkFits.Length != 0)
		{
			int num3 = Mathf.Clamp(foeAtkReel.Index, 0, FoeAtkFits.Length - 1);
			vector = FoeAtkFits[num3];
		}
		RectTransform rectTransform = foe.rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), Mathf.Clamp01(ground)));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(vector.x, vector.y);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.localScale = Vector3.one;
		rectTransform.sizeDelta = new Vector2(actorH * vector.z, actorH);
		foe.preserveAspect = true;
		foe.color = Color.white;
		int num4 = ((actor != null) ? actor.transform.GetSiblingIndex() : rectTransform.GetSiblingIndex());
		if (actor != null && rectTransform.GetSiblingIndex() > num4)
		{
			rectTransform.SetSiblingIndex(num4);
		}
	}

	private void HideFoe()
	{
		if (!(foe == null))
		{
			foe.color = new Color(1f, 1f, 1f, 0f);
		}
	}

	private static void PlaceFeet(RectTransform rt, float x, float y, float height)
	{
		Vector2 anchorMin = (rt.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y)));
		rt.anchorMin = anchorMin;
		rt.pivot = new Vector2(0.5f, 0f);
		rt.anchoredPosition = Vector2.zero;
		rt.sizeDelta = new Vector2(height * 0.72f, height);
	}

	private static void PlaceSceneProp(Image image, float x, float anchorY, float height, bool hanging)
	{
		if (!(image == null))
		{
			if (image.sprite == null)
			{
				image.color = new Color(1f, 1f, 1f, 0f);
				return;
			}
			RectTransform rectTransform = image.rectTransform;
			Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(anchorY)));
			rectTransform.anchorMin = anchorMin;
			rectTransform.pivot = new Vector2(0.5f, hanging ? 1f : 0f);
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = new Vector2(height * (hanging ? 0.45f : 1.6f), height);
		}
	}

	private static float KnownAspect(string name)
	{
		return name switch
		{
			"ruins" => 3.432f, 
			"bridge" => 3.1111112f, 
			"hearth" => 3.4408603f, 
			"alchemy" => 1.7777778f, 
			_ => 0f, 
		};
	}

	private Rect StageOf(string loop)
	{
		if (TryStage(loop, out var norm))
		{
			return norm;
		}
		return EstimateStage(KnownAspect(loop));
	}

	private bool TryStage(string loop, out Rect norm)
	{
		norm = default;
		float num = KnownAspect(loop);
		if (num <= 0.01f || picture == null || backdrop == null)
		{
			return false;
		}
		RectTransform rectTransform = backdrop.rectTransform.parent as RectTransform;
		if (rectTransform == null)
		{
			return false;
		}
		float width = rectTransform.rect.width;
		float height = rectTransform.rect.height;
		if (width < 8f || height < 8f || picture.rect.width < 8f || picture.rect.height < 8f)
		{
			return false;
		}
		float num2;
		float num3;
		if (width / height > num)
		{
			num3 = width;
			num2 = width / num;
		}
		else
		{
			num2 = height;
			num3 = height * num;
		}
		Vector2 vector = PictureNorm(rectTransform, new Vector2((0f - num3) * 0.5f, (0f - num2) * 0.5f));
		Vector2 vector2 = PictureNorm(rectTransform, new Vector2(num3 * 0.5f, num2 * 0.5f));
		norm = Rect.MinMaxRect(vector.x, vector.y, vector2.x, vector2.y);
		if (norm.width > 0.05f)
		{
			return norm.height > 0.02f;
		}
		return false;
	}

	private Vector2 PictureNorm(RectTransform space, Vector2 local)
	{
		Vector3 position = space.TransformPoint(new Vector3(local.x, local.y, 0f));
		Vector3 vector = picture.InverseTransformPoint(position);
		Rect rect = picture.rect;
		return new Vector2((vector.x - rect.xMin) / rect.width, (vector.y - rect.yMin) / rect.height);
	}

	private static Rect EstimateStage(float aspect)
	{
		if (aspect <= 0.01f)
		{
			aspect = 1.7777778f;
		}
		float num = Mathf.Max(1f, Screen.width);
		float num2 = Mathf.Max(1f, Screen.height);
		float num3 = 1080f;
		float num4 = 1080f * num / num2;
		float num5;
		float num6;
		if (num4 / num3 > aspect)
		{
			num6 = num4;
			num5 = num4 / aspect;
		}
		else
		{
			num5 = num3;
			num6 = num3 * aspect;
		}
		float num7 = (num4 - num6) * 0.5f;
		float num8 = (num3 - num5) * 0.5f;
		float num9 = Mathf.Max(8f, num4 - 32f);
		float num10 = Mathf.Max(8f, num3 - 32f);
		return new Rect((num7 - 16f) / num9, (num8 - 16f) / num10, num6 / num9, num5 / num10);
	}

	private void LoadReels()
	{
		FrameReel frameReel = FrameReel.Load("alchemy_pose_", 13, 8f, loop: false);
		alchemySplit = frameReel.Frames != null && frameReel.Frames.Length >= 4;
		brewReel = (alchemySplit ? frameReel : FrameReel.Load("brew_", 4, 3.2f, loop: false));
		guardReel = FrameReel.Load("guard_", 8, 10f, loop: false);
		castReel = FrameReel.Load("cast_", 8, 12f, loop: false);
		if (castReel.Frames == null || castReel.Frames.Length < 4)
		{
			castReel = new FrameReel
			{
				Frames = new Sprite[3]
				{
					Biggest("mage_2"),
					Biggest("mage_3"),
					Biggest("mage_4")
				},
				Fps = 8f,
				Loop = false
			};
		}
		foeGuardReel = FrameReel.Load("foe_guard_", 7, 10f, loop: false);
		foeAtkReel = FrameReel.Load("foe_atk_", 8, 12f, loop: false);
		jumpReel = FrameReel.Load("jump_", 8, 11f, loop: false);
		fallReel = FrameReel.Load("fall_", 6, 8f, loop: true);
		sparkReel = FrameReel.Load("fire_", 4, 4f, loop: false);
		dustReel = FrameReel.Load("glitter_", 4, 4f, loop: false);
		poisonReel = FrameReel.Load("poison_", 4, 4f, loop: false);
		FrameReel[] array = new FrameReel[3]
		{
			sparkReel,
			FrameReel.Load("violet_", 4, 4f, loop: false),
			FrameReel.Load("poison_", 4, 4f, loop: false)
		};
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null && array[i].Frames != null && array[i].Frames.Length != 0)
			{
				num++;
			}
		}
		spellbook = new FrameReel[num];
		int num2 = 0;
		for (int j = 0; j < array.Length; j++)
		{
			if (array[j] != null && array[j].Frames != null && array[j].Frames.Length != 0)
			{
				spellbook[num2++] = array[j];
			}
		}
	}

	private void PlayLoop(string name)
	{
		if (canyonMist != null)
		{
			canyonMist.gameObject.SetActive(false);
		}
		if (plate != null)
		{
			plate.color = PlateOf(name);
		}
		if (fitter != null)
		{
			fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
			if (name == "ruins" || name == "bridge")
			{
				float num = KnownAspect(name);
				if (num > 0.01f)
				{
					fitter.aspectRatio = num;
				}
			}
		}
		if (player == null || backdrop == null || (currentLoop == name && player.isPlaying && player.frame > 0))
		{
			return;
		}
		VideoClip videoClip = Resources.Load<VideoClip>("Loops/" + name);
		backdrop.color = new Color(1f, 1f, 1f, 0f);
		if (videoClip == null)
		{
			currentLoop = name;
			return;
		}
		currentLoop = name;
		if (rt != null)
		{
			player.targetTexture = null;
			rt.Release();
			UnityEngine.Object.Destroy(rt);
		}
		int width = Mathf.Max(16, (int)videoClip.width);
		int height = Mathf.Max(16, (int)videoClip.height);
		rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
		rt.useMipMap = false;
		rt.autoGenerateMips = false;
		rt.filterMode = FilterMode.Bilinear;
		rt.wrapMode = TextureWrapMode.Clamp;
		rt.Create();
		fitter.aspectRatio = (float)videoClip.width / Mathf.Max(1f, videoClip.height);
		fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		backdrop.uvRect = new Rect(0f, 0f, 1f, 1f);
		backdrop.texture = rt;
		player.Stop();
		player.clip = videoClip;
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

	private void OnLoopPrepared(VideoPlayer source)
	{
		source.isLooping = true;
		source.playbackSpeed = 1f;
		source.Play();
		if (backdrop != null)
		{
			backdrop.color = Color.white;
		}
	}

	private void OnLoopPoint(VideoPlayer source)
	{
		if (!(source == null))
		{
			source.isLooping = true;
			source.time = 0.0;
			source.Play();
		}
	}

	private void ShowMenuBack()
	{
		Texture2D texture2D = Resources.Load<Texture2D>("Art/courtyard");
		if (texture2D == null)
		{
			PlayLoop("hearth");
			return;
		}
		if (currentLoop == "courtyard" && backdrop != null && backdrop.texture == texture2D)
		{
			return;
		}
		if (canyonMist != null)
		{
			canyonMist.gameObject.SetActive(false);
		}
		if (player != null)
		{
			player.Stop();
			player.clip = null;
			player.targetTexture = null;
		}
		if (rt != null)
		{
			rt.Release();
			UnityEngine.Object.Destroy(rt);
			rt = null;
		}
		currentLoop = "courtyard";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Bilinear;
		backdrop.texture = texture2D;
		backdrop.color = Color.white;
		backdrop.uvRect = new Rect(0f, 0f, 1f, 1f);
		if (fitter != null)
		{
			fitter.aspectRatio = (float)texture2D.width / Mathf.Max(1, texture2D.height);
			fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		}
		if (plate != null)
		{
			plate.color = PlateOf("hearth");
		}
		TickMenuBack();
	}

	private void TickMenuBack()
	{
		if (currentLoop != "courtyard" || backdrop == null)
		{
			return;
		}
		float t = Time.unscaledTime;
		float zoom = 0.86f + Mathf.Sin(t * 0.09f) * 0.03f;
		float x = (1f - zoom) * (0.5f + 0.45f * Mathf.Sin(t * 0.055f));
		float y = (1f - zoom) * (0.5f + 0.32f * Mathf.Sin(t * 0.07f + 1.1f));
		backdrop.uvRect = new Rect(x, y, zoom, zoom);
		backdrop.color = Color.white;
	}

	private void ShowCanyon()
	{
		Texture2D texture2D = Resources.Load<Texture2D>("Art/agility_canyon");
		if (texture2D == null || backdrop == null)
		{
			PlayLoop("bridge");
			return;
		}
		if (player != null)
		{
			player.Stop();
			player.clip = null;
		}
		currentLoop = "canyon";
		texture2D.wrapMode = TextureWrapMode.Repeat;
		texture2D.filterMode = FilterMode.Bilinear;
		backdrop.texture = texture2D;
		backdrop.color = Color.white;
		backdrop.uvRect = new Rect(0.04f, 0.02f, 0.92f, 0.92f);
		if (fitter != null)
		{
			fitter.aspectRatio = (float)texture2D.width / Mathf.Max(1, texture2D.height);
			fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		}
		if (plate != null)
		{
			plate.color = new Color(0.93f, 0.62f, 0.48f, 1f);
		}
		if (canyonMist == null)
		{
			canyonMist = MakeRaw(backdrop.transform.parent, "Canyon Mist");
			UiKit.Stretch(canyonMist.rectTransform);
			canyonMist.raycastTarget = false;
		}
		canyonMist.texture = texture2D;
		canyonMist.gameObject.SetActive(true);
		TickCanyon();
	}

	private void TickCanyon()
	{
		if (currentLoop != "canyon" || backdrop == null)
		{
			return;
		}
		float num = Time.unscaledTime;
		float num2 = 0.04f + Mathf.Sin(num * 0.12f) * 0.035f;
		float num3 = 0.025f + Mathf.Sin(num * 0.08f) * 0.02f;
		float num4 = 0.9f + Mathf.Sin(num * 0.17f) * 0.02f;
		if (agilityRun != null && agilityRun.Active)
		{
			num2 += Mathf.Clamp(agilityRun.CameraX * 0.0035f, -0.04f, 0.08f);
		}
		backdrop.uvRect = new Rect(num2, num3, num4, num4);
		backdrop.color = Color.white;
		if (canyonMist == null)
		{
			return;
		}
		canyonMist.uvRect = new Rect(num * 0.018f, 0.05f + Mathf.Sin(num * 0.2f) * 0.02f, 0.62f, 0.34f);
		float num5 = 0.16f + Mathf.Sin(num * 0.45f) * 0.04f;
		canyonMist.color = new Color(1f, 0.84f, 0.74f, num5);
		RectTransform rectTransform = canyonMist.rectTransform;
		rectTransform.anchorMin = new Vector2(0f, 0.08f);
		rectTransform.anchorMax = new Vector2(1f, 0.62f);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
	}

	private void TickLoop()
	{
		if (currentLoop == "canyon")
		{
			TickCanyon();
			return;
		}
		if (currentLoop == "courtyard")
		{
			TickMenuBack();
			return;
		}
		if (!(player == null) && !(player.clip == null) && !(backdrop == null))
		{
			player.isLooping = true;
			if (player.isPrepared && !player.isPlaying)
			{
				player.Play();
			}
			if (player.isPlaying || player.frame > 0)
			{
				backdrop.color = Color.white;
			}
		}
	}

	private static Color PlateOf(string name)
	{
		return name switch
		{
			"bridge" => new Color(0.4f, 0.27f, 0.2f, 1f), 
			"ruins" => new Color(0.34f, 0.3f, 0.28f, 1f), 
			"alchemy" => new Color(0.37f, 0.24f, 0.2f, 1f), 
			_ => new Color(0.37f, 0.23f, 0.19f, 1f), 
		};
	}

	private void ApplyPose(float dt)
	{
		if (actor == null || !IsPlay(mode))
		{
			if (!IsPlay(mode))
			{
				PoseKey(null, aspect: true);
			}
			return;
		}
		if (mode == Mode.Alchemy)
		{
			PoseAlchemy(GameLocked ? 0f : dt);
			if (fx != null && !shotLive)
			{
				fx.color = new Color(1f, 1f, 1f, 0f);
			}
			return;
		}
		if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
		{
			if (guardHeld && guardReel != null && guardReel.Frames != null && guardReel.Frames.Length != 0)
			{
				bool flag = sense.B.Value >= 0.7f && sense.B.Value < 0.9f;
				if (!guardReel.Finished)
				{
					Sprite sprite = guardReel.Tick(GameLocked ? 0f : dt);
					if (sprite != null)
					{
						PoseActor(sprite, aspect: true, cut: false);
					}
				}
				else if (flag && beatRest > 0f)
				{
					PoseActor(guardReel.Frames[guardReel.Frames.Length - 1], aspect: true, cut: false);
				}
				else
				{
					guardHeld = false;
					PoseKey("mage_right", aspect: true);
				}
			}
			else if (castHeld && castReel != null && castReel.Frames != null && castReel.Frames.Length != 0 && castReel.Frames[0] != null)
			{
				guardHeld = false;
				if (!castReel.Finished)
				{
					castReel.Tick(GameLocked ? 0f : dt);
					int attack = AttackPose(castReel);
					Sprite sprite2 = castReel.Frames[attack];
					if (sprite2 != null)
					{
						PoseActor(sprite2, aspect: true, cut: false);
					}
				}
				else
				{
					castHeld = false;
					PoseKey("mage_right", aspect: true);
				}
			}
			else
			{
				guardHeld = false;
				PoseKey("mage_right", aspect: true);
			}
			if (foeGuarding && foeGuardReel != null && foeGuardReel.Frames != null && foeGuardReel.Frames.Length != 0)
			{
				if (!foeGuardReel.Finished)
				{
					Sprite sprite3 = foeGuardReel.Tick(GameLocked ? 0f : dt * Mathf.Max(0.05f, foeGuardRate));
					if (sprite3 != null && foe != null)
					{
						foe.sprite = sprite3;
						foe.preserveAspect = true;
						foe.color = Color.white;
					}
				}
				else if (foeGuardHold > 0f)
				{
					if (!GameLocked)
					{
						foeGuardHold -= dt;
					}
					if (foe != null)
					{
						foe.sprite = foeGuardReel.Frames[foeGuardReel.Frames.Length - 1];
						foe.preserveAspect = true;
						foe.color = Color.white;
					}
				}
				else
				{
					foeGuarding = false;
					SetSprite(foe, "foe_idle");
				}
			}
			else if (foeSwinging && foeAtkReel != null && foeAtkReel.Frames != null && foeAtkReel.Frames.Length != 0)
			{
				if (foeAtkReel.Finished)
				{
					foeSwinging = false;
					SetSprite(foe, "foe_idle");
				}
				else if (foe != null)
				{
					Sprite sprite4 = foeAtkReel.Tick(GameLocked ? 0f : dt);
					if (sprite4 != null)
					{
						foe.sprite = sprite4;
						foe.preserveAspect = true;
						foe.color = Color.white;
					}
				}
			}
			if (fx != null && !shotLive)
			{
				fx.color = new Color(1f, 1f, 1f, 0f);
				if (fxGhost != null)
				{
					fxGhost.color = new Color(1f, 1f, 1f, 0f);
				}
			}
			return;
		}
		if (mode == Mode.Jumps || mode == Mode.Rope || mode == Mode.Vine)
		{
			Sprite sprite5 = null;
			if (mode == Mode.Jumps && agilityRun != null && agilityRun.Active)
			{
				if (agilityRun.Pose == 1 && jumpReel != null)
				{
					sprite5 = jumpReel.FrameAt(agilityRun.PoseU);
				}
				else if (agilityRun.Pose == 2 && fallReel != null)
				{
					sprite5 = fallReel.FrameAt(agilityRun.PoseU);
				}
				if (sprite5 != null)
				{
					PoseActor(sprite5, aspect: true, cut: false);
					if (fx != null)
					{
						fx.color = new Color(1f, 1f, 1f, 0f);
					}
					return;
				}
			}
			else if (air == Air.Rise && jumpReel != null)
			{
				sprite5 = jumpReel.FrameAt(airTime / 0.72f);
			}
			else if (air == Air.Fall && fallReel != null)
			{
				sprite5 = fallReel.FrameAt(airTime / 0.8f);
			}
			if (sprite5 != null)
			{
				PoseActor(sprite5, aspect: true, cut: true);
			}
			else
			{
				PoseKey("jump_1", aspect: true);
			}
			if (fx != null)
			{
				fx.color = new Color(1f, 1f, 1f, 0f);
			}
			return;
		}
		Body body = ChooseBody();
		if (body != this.body)
		{
			if (body == Body.Jump && jumpReel != null)
			{
				jumpReel.Restart();
			}
			if (body == Body.Fall && fallReel != null)
			{
				fallReel.Restart();
			}
			this.body = body;
		}
		if (!GameLocked)
		{
			Sprite sprite6 = null;
			if (this.body == Body.Jump && jumpReel != null)
			{
				sprite6 = jumpReel.Tick(dt);
			}
			else if (this.body == Body.Fall && fallReel != null)
			{
				sprite6 = fallReel.Tick(dt);
			}
			if (sprite6 != null)
			{
				PoseActor(sprite6, aspect: true, cut: true);
			}
			else if (this.body == Body.Idle)
			{
				PoseKey(IdleKey(), aspect: true);
			}
			if (fx != null)
			{
				fx.color = new Color(1f, 1f, 1f, 0f);
			}
		}
	}

	private Body ChooseBody()
	{
		if (mode == Mode.Rope)
		{
			if (phase != 1)
			{
				return Body.Idle;
			}
			return Body.Fall;
		}
		if (mode == Mode.Jumps)
		{
			if (tripped)
			{
				return Body.Fall;
			}
			if (phase == 2 || phase == 3)
			{
				return Body.Jump;
			}
			return Body.Idle;
		}
		if (mode == Mode.Vine)
		{
			if (phase < 2)
			{
				return Body.Fall;
			}
			return Body.Jump;
		}
		if (mode == Mode.Alchemy)
		{
			return Body.Brew;
		}
		if (mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel)
		{
			return Body.Cast;
		}
		return Body.Idle;
	}

	private void BeginAlchemyStir()
	{
		if (brewReel != null && brewReel.Frames != null && brewReel.Frames.Length != 0)
		{
			brewReel.Restart();
			alchemyPlaying = true;
		}
	}

	private void PoseAlchemy(float dt)
	{
		if (brewReel == null || brewReel.Frames == null || brewReel.Frames.Length == 0)
		{
			PoseKey("alchemy_pose_1", alchemySplit);
		}
		else if (!alchemyPlaying || brewReel.Finished)
		{
			alchemyPlaying = false;
			brewReel.Restart();
			PoseActor(brewReel.Frames[0], alchemySplit, cut: true);
		}
		else
		{
			PoseActor(brewReel.Tick(dt), alchemySplit, cut: true);
		}
	}

	private string IdleKey()
	{
		if (mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine)
		{
			return "jump_1";
		}
		if (mode == Mode.Alchemy)
		{
			return "brew_1";
		}
		if (mode != Mode.Spar && mode != Mode.Parry)
		{
			_ = mode;
			_ = 10;
		}
		return "mage_1";
	}

	private void BuildUi()
	{
		if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
		{
			new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
		}
		GameObject gameObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		Canvas component = gameObject.GetComponent<Canvas>();
		component.renderMode = RenderMode.ScreenSpaceOverlay;
		component.sortingOrder = 10;
		component.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
		scaler = gameObject.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		scaler.dynamicPixelsPerUnit = 1f;
		RectTransform parent = UiKit.Stretch(gameObject.transform, "Bleed");
		plate = UiKit.Image(parent, "Plate", PlateOf("hearth"));
		UiKit.Stretch(plate.rectTransform);
		backdrop = MakeRaw(parent, "Backdrop");
		UiKit.Stretch(backdrop.rectTransform);
		backdrop.color = new Color(1f, 1f, 1f, 0f);
		backdrop.uvRect = new Rect(0f, 0f, 1f, 1f);
		fitter = backdrop.gameObject.AddComponent<AspectRatioFitter>();
		fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		fitter.aspectRatio = 1.7777778f;
		safe = UiKit.Stretch(gameObject.transform, "Safe");
		picture = UiKit.Stretch(safe, "Picture");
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
		alchemyTable = MakeSprite(picture, "AlchemyTable");
		foe = MakeSprite(picture, "Foe");
		actor = MakeSprite(picture, "Actor");
		actorGhost = MakeSprite(picture, "ActorGhost");
		GameObject gameObject2 = new GameObject("CastPoint", typeof(RectTransform));
		gameObject2.transform.SetParent(actor.transform, worldPositionStays: false);
		castPoint = gameObject2.GetComponent<RectTransform>();
		RectTransform rectTransform = castPoint;
		Vector2 anchorMin = (castPoint.anchorMax = new Vector2(0.54f, 0.63f));
		rectTransform.anchorMin = anchorMin;
		castPoint.pivot = new Vector2(0.5f, 0.5f);
		castPoint.anchoredPosition = Vector2.zero;
		castPoint.sizeDelta = Vector2.zero;
		fx = MakeSprite(picture, "Fx");
		fxGhost = MakeSprite(picture, "FxGhost");
		stage = UiKit.Stretch(safe, "Stage");
		Image image = UiKit.Image(stage, "Banner", UiKit.PlateInk);
		image.raycastTarget = false;
		UiKit.DressPlate(image, 3f);
		title = UiKit.Label(image.transform, "", 28, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f), singleLine: true);
		StretchZone(title.rectTransform, 0.03f, 0.62f, 0.74f, 0.96f);
		title.rectTransform.localScale = Vector3.one;
		GameObject gameObject3 = new GameObject("Life", typeof(RectTransform), typeof(HorizontalLayoutGroup));
		gameObject3.transform.SetParent(actor.transform, worldPositionStays: false);
		lifeRoot = gameObject3.GetComponent<RectTransform>();
		lifeRoot.anchorMin = new Vector2(0.5f, 0f);
		lifeRoot.anchorMax = new Vector2(0.5f, 0f);
		lifeRoot.pivot = new Vector2(0.5f, 1f);
		lifeRoot.anchoredPosition = Vector2.zero;
		lifeRoot.sizeDelta = new Vector2(168f, 32f);
		lifeRoot.localScale = Vector3.one;
		HorizontalLayoutGroup lifeRow = gameObject3.GetComponent<HorizontalLayoutGroup>();
		lifeRow.spacing = 6f;
		lifeRow.childAlignment = TextAnchor.MiddleCenter;
		lifeRow.childControlWidth = false;
		lifeRow.childControlHeight = false;
		lifeRow.childForceExpandWidth = false;
		lifeRow.childForceExpandHeight = false;
		lifePips = new Image[5];
		for (int i = 0; i < lifePips.Length; i++)
		{
			Image image2 = UiKit.Image(gameObject3.transform, "Pip", new Color(0.86f, 0.12f, 0.14f, 0f));
			image2.sprite = UiKit.Heart;
			image2.preserveAspect = true;
			image2.raycastTarget = false;
			RectTransform rectTransform2 = image2.rectTransform;
			rectTransform2.sizeDelta = new Vector2(26f, 26f);
			rectTransform2.localScale = Vector3.one;
			lifePips[i] = image2;
		}
		lifeRoot.gameObject.SetActive(false);
		Image image3 = UiKit.Image(image.transform, "Rule", new Color(0.9f, 0.74f, 0.4f, 0.7f));
		StretchZone(image3.rectTransform, 0.03f, 0.56f, 0.97f, 0.6f);
		progressFill = UiKit.Image(image3.transform, "Fill", new Color(0.95f, 0.82f, 0.46f, 0.92f));
		StretchZone(progressFill.rectTransform, 0f, 0f, 1f, 1f);
		prompt = UiKit.Label(image.transform, "", 22, TextAnchor.MiddleLeft, new Color(0.97f, 0.92f, 0.82f, 0.94f));
		StretchZone(prompt.rectTransform, 0.03f, 0.06f, 0.97f, 0.54f);
		prompt.rectTransform.localScale = Vector3.one;
		prompt.overflowMode = TextOverflowModes.Overflow;
		GameObject gameObject4 = new GameObject("Meters", typeof(RectTransform), typeof(Image));
		gameObject4.transform.SetParent(stage, worldPositionStays: false);
		meterPanel = gameObject4.GetComponent<RectTransform>();
		Image component3 = gameObject4.GetComponent<Image>();
		component3.sprite = UiKit.Panel;
		component3.type = Image.Type.Simple;
		component3.color = UiKit.PlateInk;
		component3.raycastTarget = false;
		UiKit.DressPlate(component3, 2f);
		playMeters = UiKit.Label(gameObject4.transform, "", 18, TextAnchor.MiddleLeft, new Color(0.97f, 0.92f, 0.82f, 1f));
		playMeters.richText = true;
		playMeters.enableAutoSizing = true;
		playMeters.fontSizeMin = 16f;
		playMeters.fontSizeMax = 20f;
		playMeters.textWrappingMode = TextWrappingModes.Normal;
		playMeters.overflowMode = TextOverflowModes.Ellipsis;
		StretchZone(playMeters.rectTransform, 0f, 0f, 1f, 1f);
		playMeters.rectTransform.offsetMin = new Vector2(12f, 6f);
		playMeters.rectTransform.offsetMax = new Vector2(-16f, -6f);
		playMeters.rectTransform.localScale = Vector3.one;
		meterLineA = UiKit.Label(gameObject4.transform, "A 0%", 18, TextAnchor.MiddleLeft, new Color(0.97f, 0.92f, 0.82f, 1f), singleLine: true);
		meterLineA.richText = true;
		meterLineA.overflowMode = TextOverflowModes.Ellipsis;
		meterLineB = UiKit.Label(gameObject4.transform, "B 0%", 18, TextAnchor.MiddleLeft, new Color(0.97f, 0.92f, 0.82f, 1f), singleLine: true);
		meterLineB.richText = true;
		meterLineB.overflowMode = TextOverflowModes.Ellipsis;
		meterTrackA = MeterTrack(gameObject4.transform, "Track A", UiKit.Green, new Color(0.47f, 0.78f, 0.52f, 0.95f), 0.74f, 0.84f, out meterFillA);
		meterTrackB = MeterTrack(gameObject4.transform, "Track B", UiKit.Blue, new Color(0.55f, 0.72f, 0.82f, 0.95f), 0.4f, 0.5f, out meterFillB);
		meterTrackA.gameObject.SetActive(false);
		meterTrackB.gameObject.SetActive(false);
		TextBlock component4 = playMeters.GetComponent<TextBlock>();
		if (component4 != null)
		{
			component4.enabled = false;
		}
		linkDot = UiKit.Image(gameObject4.transform, "Link", new Color(0.45f, 0.28f, 0.14f, 0.4f));
		linkDot.sprite = UiKit.Circle;
		RectTransform rectTransform3 = linkDot.rectTransform;
		anchorMin = (rectTransform3.anchorMax = new Vector2(1f, 0.5f));
		rectTransform3.anchorMin = anchorMin;
		rectTransform3.pivot = new Vector2(1f, 1f);
		rectTransform3.anchoredPosition = new Vector2(-6f, -6f);
		rectTransform3.sizeDelta = new Vector2(8f, 8f);
		rectTransform3.localScale = Vector3.one;
		missPlate = UiKit.Image(stage, "MissPlate", new Color(0.22f, 0.12f, 0.05f, 0f));
		missPlate.raycastTarget = false;
		feedback = UiKit.Label(missPlate.transform, "", 22, TextAnchor.MiddleCenter, new Color(0.98f, 0.91f, 0.8f, 0f));
		StretchZone(feedback.rectTransform, 0f, 0f, 1f, 1f);
		feedback.rectTransform.offsetMin = new Vector2(14f, 6f);
		feedback.rectTransform.offsetMax = new Vector2(-14f, -6f);
		feedback.rectTransform.localScale = Vector3.one;
		rimTop = EdgeRim(stage, 0f, 0.984f, 1f, 1f);
		rimBottom = EdgeRim(stage, 0f, 0f, 1f, 0.016f);
		rimLeft = EdgeRim(stage, 0f, 0f, 0.012f, 1f);
		rimRight = EdgeRim(stage, 0.988f, 0f, 1f, 1f);
		controls = UiKit.Stretch(safe, "Controls");
		Image controlsInk = UiKit.Image(controls, "Ink", UiKit.PlateInk, raycast: false);
		UiKit.Stretch(controlsInk.rectTransform);
		UiKit.DressPlate(controlsInk, 2f);
		TMP_Text channelsHead = UiKit.Label(controls, "Каналы", 20, TextAnchor.MiddleCenter, new Color(0.95f, 0.84f, 0.58f, 1f), singleLine: true);
		StretchZone(channelsHead.rectTransform, 0.06f, 0.91f, 0.94f, 0.99f);
		Image channelsRule = UiKit.Image(controls, "Rule", new Color(0.9f, 0.74f, 0.4f, 0.7f));
		StretchZone(channelsRule.rectTransform, 0.12f, 0.895f, 0.88f, 0.905f);
		RectTransform rectTransform4 = UiKit.Stretch(controls, "Bars");
		StretchZone(rectTransform4, 0.03f, 0.24f, 0.97f, 0.9f);
		HorizontalLayoutGroup horizontalLayoutGroup = rectTransform4.gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 20f;
		horizontalLayoutGroup.padding = new RectOffset(10, 10, 8, 8);
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = true;
		Bar bar = UiKit.VerticalBar(rectTransform4, "A", UiKit.Green);
		Bar bar2 = UiKit.VerticalBar(rectTransform4, "B", UiKit.Blue);
		sliderA = bar.Slider;
		sliderB = bar2.Slider;
		dragA = bar.Drag;
		dragB = bar2.Drag;
		UiKit.Label(sliderA.transform, "A сжатие", 20, TextAnchor.UpperCenter, UiKit.Cream, singleLine: true);
		UiKit.Label(sliderB.transform, "B раскрытие", 20, TextAnchor.UpperCenter, UiKit.Cream, singleLine: true);
		SetMark(bar.Mark, 0.5f);
		SetMark(bar2.Mark, 0.5f);
		channelReadout = UiKit.Label(controls, "", 18, TextAnchor.MiddleCenter, UiKit.Cream, singleLine: true);
		channelReadout.richText = true;
		StretchZone(channelReadout.rectTransform, 0.06f, 0.14f, 0.94f, 0.24f);
		status = UiKit.Label(controls, "", 16, TextAnchor.MiddleCenter, new Color(0.97f, 0.92f, 0.82f, 0.92f), singleLine: true);
		StretchZone(status.rectTransform, 0.06f, 0.04f, 0.94f, 0.13f);
		GameObject gameObject5 = new GameObject("HudButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
		gameObject5.transform.SetParent(stage, worldPositionStays: false);
		hudButtons = gameObject5.GetComponent<RectTransform>();
		hudButtons.localScale = Vector3.one;
		HorizontalLayoutGroup component5 = gameObject5.GetComponent<HorizontalLayoutGroup>();
		component5.spacing = 12f;
		component5.childAlignment = TextAnchor.MiddleLeft;
		component5.childControlWidth = false;
		component5.childControlHeight = false;
		component5.childForceExpandWidth = false;
		component5.childForceExpandHeight = false;
		pauseSprite = UiKit.PauseGlyph;
		playSprite = UiKit.PlayGlyph;
		Button button = UiKit.RoundIcon(hudButtons, pauseSprite, TogglePause, 88f);
		pauseGlyph = button.transform.Find("Glyph") != null ? button.transform.Find("Glyph").GetComponent<Image>() : button.GetComponentInChildren<Image>();
		pauseLabel = null;
		sliderToggle = UiKit.RoundIcon(hudButtons, UiKit.SlidersGlyph, ToggleSliders, 88f);
		backButton = UiKit.RoundIcon(hudButtons, UiKit.BackGlyph, () =>
		{
			Show(Mode.Map);
		}, 88f);
		handbookButton = UiKit.RoundIcon(hudButtons, UiKit.HelpGlyph, OpenHandbookHere, 88f);
		sliderToggle.transform.SetAsFirstSibling();
		menuPage = Page("Menu");
		DressMenu(menuPage);
		Color color = new Color(0.95f, 0.84f, 0.58f, 1f);
		Color color2 = new Color(0.97f, 0.92f, 0.82f, 0.94f);
		PinMenuLine(UiKit.Label(menuPage.transform, "—  ·  —", 22, TextAnchor.MiddleCenter, color), 1);
		TMP_Text menuTitle = UiKit.Label(menuPage.transform, "Aetheria", 56, TextAnchor.MiddleCenter, color);
		PinMenuLine(menuTitle, 1);
		Outline titleGlow = menuTitle.gameObject.AddComponent<Outline>();
		titleGlow.effectColor = new Color(0.95f, 0.84f, 0.52f, 0.55f);
		titleGlow.effectDistance = new Vector2(2.5f, -2.5f);
		Shadow titleBloom = menuTitle.gameObject.AddComponent<Shadow>();
		titleBloom.effectColor = new Color(0.89f, 0.7f, 0.28f, 0.4f);
		titleBloom.effectDistance = new Vector2(0f, 0f);
		GameObject titleGap = new GameObject("TitleGap", typeof(RectTransform), typeof(LayoutElement));
		titleGap.transform.SetParent(menuPage.transform, worldPositionStays: false);
		LayoutElement gap = titleGap.GetComponent<LayoutElement>();
		gap.minHeight = 88f;
		gap.preferredHeight = 88f;
		gap.flexibleHeight = 0f;
		MenuRule(menuPage.transform);
		Button button4 = UiKit.Button(menuPage.transform, "Играть", StartNew, 28, 72f);
		playLabel = button4.GetComponentInChildren<TMP_Text>();
		menuContinue = null;
		Button button6 = UiKit.Button(menuPage.transform, "Настройки", () =>
		{
			Show(Mode.Settings);
		}, 26, 50f);
		Button button7 = UiKit.Button(menuPage.transform, "Справочник", () =>
		{
			if (shell != null && shell.Ready)
			{
				shell.OpenHandbook(0);
			}
			else
			{
				Show(Mode.Help);
			}
		}, 26, 50f);
		StyleMenuButton(button4, primary: true);
		StyleMenuButton(button6, primary: false);
		StyleMenuButton(button7, primary: false);
		FrameMenuButtons(menuPage, button4);
		mapPage = Page("Map");
		DressMenu(mapPage, pulse: false);
		VerticalLayoutGroup component6 = mapPage.GetComponent<VerticalLayoutGroup>();
		if (component6 != null)
		{
			component6.spacing = 10f;
		}
		PinMenuLine(UiKit.Label(mapPage.transform, "Выбор испытания", 40, TextAnchor.MiddleCenter, color), 1);
		MenuRule(mapPage.transform);
		Button button8 = UiKit.Button(mapPage.transform, "Алхимический зал", OpenAlchemyPick, 26, 64f);
		Button button9 = UiKit.Button(mapPage.transform, "Испытание ловкости", OpenAgilityTrack, 26, 64f);
		agilityLock = button9.GetComponentInChildren<TMP_Text>();
		Button button10 = UiKit.Button(mapPage.transform, "Тренировочный бой", OpenFightTrack, 26, 64f);
		fightLock = button10.GetComponentInChildren<TMP_Text>();
		Button button11 = UiKit.Button(mapPage.transform, "Назад", () =>
		{
			Show(Mode.Menu);
		}, 26, 64f);
		StyleCourtButton(button8, new Color(0.64f, 0.42f, 0.16f, 0.9f), new Color(0.95f, 0.8f, 0.46f, 0.95f), new Color(0.24f, 0.1f, 0.04f, 1f));
		StyleCourtButton(button9, new Color(0.24f, 0.18f, 0.09f, 0.8f), new Color(0.5f, 0.66f, 0.42f, 0.9f), new Color(0.96f, 0.9f, 0.78f, 0.94f));
		StyleCourtButton(button10, new Color(0.42f, 0.16f, 0.08f, 0.88f), new Color(0.82f, 0.48f, 0.24f, 0.92f), new Color(0.98f, 0.9f, 0.78f, 0.96f));
		StyleMenuButton(button11, primary: false);
		QuietFrame(button11.transform);
		briefPage = Page("Brief");
		DressMenu(briefPage, pulse: false);
		Color color3 = new Color(0.95f, 0.84f, 0.58f, 1f);
		Color color4 = new Color(0.97f, 0.92f, 0.82f, 0.94f);
		briefTitle = UiKit.Label(briefPage.transform, "", 36, TextAnchor.MiddleCenter, color3);
		briefTitle.overflowMode = TextOverflowModes.Overflow;
		briefSituation = UiKit.Label(briefPage.transform, "", 22, TextAnchor.MiddleCenter, color4);
		briefSituation.overflowMode = TextOverflowModes.Overflow;
		briefTask = UiKit.Label(briefPage.transform, "", 22, TextAnchor.MiddleCenter, color4);
		briefTask.overflowMode = TextOverflowModes.Overflow;
		MenuRule(briefPage.transform);
		Button button12 = UiKit.Button(briefPage.transform, "Начать", ConfirmBrief, 26, 64f);
		Button button13 = UiKit.Button(briefPage.transform, "Назад", () =>
		{
			Show(Mode.Map);
		}, 26, 50f);
		StyleMenuButton(button12, primary: true);
		StyleMenuButton(button13, primary: false);
		QuietFrame(button13.transform);
		briefPage.SetActive(value: false);
		settingsPage = Page("Settings");
		DressMenu(settingsPage, pulse: false);
		VerticalLayoutGroup component7 = settingsPage.GetComponent<VerticalLayoutGroup>();
		if (component7 != null)
		{
			component7.spacing = 10f;
		}
		PinMenuLine(UiKit.Label(settingsPage.transform, "Здоровая рука", 42, TextAnchor.MiddleCenter, color), 1);
		UiKit.Label(settingsPage.transform, "Меню и ползунки переезжают к рабочей руке.\nИгрой по-прежнему командуют каналы A и B.", 22, TextAnchor.MiddleCenter, color2).rectTransform.localScale = Vector3.one;
		leftHand = UiKit.Button(settingsPage.transform, "Левая рука", () =>
		{
			SetHand(right: false);
		}, 26, 64f);
		rightHand = UiKit.Button(settingsPage.transform, "Правая рука", () =>
		{
			SetHand(right: true);
		}, 26, 64f);
		Button button14 = UiKit.Button(settingsPage.transform, "Назад", () =>
		{
			Show(Mode.Menu);
		}, 26, 64f);
		QuietFrame(leftHand.transform);
		QuietFrame(rightHand.transform);
		StyleMenuButton(button14, primary: false);
		QuietFrame(button14.transform);
		TintHand();
		helpPage = Page("Help");
		DressMenu(helpPage, pulse: false);
		PinMenuLine(UiKit.Label(helpPage.transform, "Как управлять", 40, TextAnchor.MiddleCenter, color), 1);
		RectTransform content = MenuScroll(helpPage.transform, 720f).content;
		HelpHead(content, "Основные каналы");
		HelpBody(content, "Канал A — сжатие.\nКанал B — раскрытие.\nОба канала от 0 до 100%. Канал для шага написан в подсказке.");
		MenuRule(content);
		HelpHead(content, "Алхимия");
		HelpBody(content, "Десять уровней, по одному зелью. Следующий открывается после удачной варки.\nРецепт стоит под номером уровня: название зелья и три ингредиента.\nИнгредиент не выбирается на экране. Жест выполняется каналами A и B так, как написано в книге, и сам попадает в котёл.\nНужны ровно три. Если состав не совпал, варка начинается заново.");
		MenuRule(content);
		HelpHead(content, "Испытание ловкости");
		HelpBody(content, "Канал A, сжатие. Прыжок берётся после порога 40%, когда канал отпущен. Чем сильнее сжатие, тем выше и дальше прыжок.\nВ воздухе второй прыжок не начинается.\nСледующий — после приземления и отпускания канала. Стандартный порог 12%, его можно поднять в доступности, если датчик не отпускает до нуля.");
		MenuRule(content);
		HelpHead(content, "Тренировочный бой");
		HelpBody(content, "Атака. Коротко сожмите A в диапазоне 35–70% и отпустите.\nЗащита. Сильно сожмите B в диапазоне 70–90%.\nСтупени 1–7 пошаговые: знак ждёт без таймера.\nСтупени 8–10 дают на жест 8, 7 и 6 секунд.\nНа экране написаны знак, канал, полоса A2 и, если таймер есть, сколько времени осталось. Причину промаха видно над ареной.");
		MenuRule(content);
		HelpHead(content, "Как начать");
		HelpBody(content, "Три двора открыты с экрана выбора. В алхимии уровни идут по очереди.\nПолосы справа сверху только показывают каналы A и B, перетащить их нельзя.\nКомандуют рука, клавиши, геймпад или UDP на 127.0.0.1:5005.");
		Button button15 = UiKit.Button(helpPage.transform, "Назад", () =>
		{
			Show(Mode.Menu);
		}, 26, 64f);
		StyleMenuButton(button15, primary: false);
		QuietFrame(button15.transform);
		victoryPage = Page("Victory");
		victoryBody = UiKit.Label(victoryPage.transform, "", 26, TextAnchor.MiddleCenter, UiKit.Cream);
		victoryBody.GetComponent<LayoutElement>().minHeight = 88f;
		victoryNext = UiKit.Button(victoryPage.transform, "Следующий уровень", ContinueFight, 26, 64f);
		StyleMenuButton(victoryNext, primary: true);
		victoryNext.gameObject.SetActive(false);
		UiKit.Button(victoryPage.transform, "К дворам", () =>
		{
			Show(Mode.Map);
		});
		BuildAgilityFinish();
		BuildFightDefeat();
		dialogue = new DialogueReel();
		dialogue.Build();
		OrderBars();
		built = true;
	}

	private void BuildAgilityFinish()
	{
		RectTransform root = UiKit.Stretch(safe, "AgilityFinish");
		Image veil = root.gameObject.AddComponent<Image>();
		veil.color = new Color(0.05f, 0.03f, 0.02f, 0.45f);
		veil.raycastTarget = true;
		GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		card.transform.SetParent(root, worldPositionStays: false);
		RectTransform rect = card.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(0.5f, 0.5f);
		rect.anchorMax = new Vector2(0.5f, 0.5f);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.sizeDelta = new Vector2(560f, 0f);
		Image plate = card.GetComponent<Image>();
		plate.sprite = UiKit.Panel;
		plate.type = Image.Type.Simple;
		plate.color = new Color(0.16f, 0.08f, 0.04f, 0.94f);
		plate.raycastTarget = true;
		VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
		layout.spacing = 12f;
		layout.padding = new RectOffset(32, 32, 28, 24);
		layout.childAlignment = TextAnchor.MiddleCenter;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		ContentSizeFitter fit = card.GetComponent<ContentSizeFitter>();
		fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		Outline outline = card.AddComponent<Outline>();
		outline.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.55f);
		outline.effectDistance = new Vector2(2.5f, -2.5f);
		Shadow shadow = card.AddComponent<Shadow>();
		shadow.effectColor = new Color(0.04f, 0.015f, 0.01f, 0.7f);
		shadow.effectDistance = new Vector2(0f, -8f);
		QuietFrame(card.transform);
		TMP_Text heading = UiKit.Label(card.transform, "Испытание завершено!", 32, TextAnchor.MiddleCenter, new Color(0.95f, 0.84f, 0.58f, 1f), singleLine: true);
		heading.overflowMode = TextOverflowModes.Overflow;
		UiKit.Label(card.transform, "Уровень пройден", 22, TextAnchor.MiddleCenter, new Color(0.97f, 0.92f, 0.82f, 0.94f), singleLine: true);
		agilityNext = UiKit.Button(card.transform, "Следующий уровень", ContinueAgility, 24, 56f);
		agilityAgain = UiKit.Button(card.transform, "Повторить", StartAgility, 24, 56f);
		Button back = UiKit.Button(card.transform, "Вернуться во двор", () =>
		{
			Show(Mode.Map);
		}, 24, 56f);
		StyleMenuButton(agilityNext, primary: true);
		StyleMenuButton(agilityAgain, primary: false);
		StyleMenuButton(back, primary: false);
		QuietFrame(back.transform);
		agilityFinish = root.gameObject;
		agilityFinish.SetActive(false);
	}

	private void BuildFightDefeat()
	{
		RectTransform root = UiKit.Stretch(safe, "FightDefeat");
		Image veil = root.gameObject.AddComponent<Image>();
		veil.color = new Color(0.05f, 0.03f, 0.02f, 0.45f);
		veil.raycastTarget = true;
		GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		card.transform.SetParent(root, worldPositionStays: false);
		RectTransform rect = card.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(0.5f, 0.5f);
		rect.anchorMax = new Vector2(0.5f, 0.5f);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.sizeDelta = new Vector2(560f, 0f);
		Image plate = card.GetComponent<Image>();
		plate.sprite = UiKit.Panel;
		plate.type = Image.Type.Simple;
		plate.color = new Color(0.16f, 0.08f, 0.04f, 0.94f);
		plate.raycastTarget = true;
		UiKit.DressPlate(plate, 2f);
		VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
		layout.spacing = 12f;
		layout.padding = new RectOffset(40, 40, 30, 28);
		layout.childAlignment = TextAnchor.MiddleCenter;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		ContentSizeFitter fit = card.GetComponent<ContentSizeFitter>();
		fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		Outline outline = card.AddComponent<Outline>();
		outline.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.55f);
		outline.effectDistance = new Vector2(2.5f, -2.5f);
		Shadow shadow = card.AddComponent<Shadow>();
		shadow.effectColor = new Color(0.04f, 0.015f, 0.01f, 0.7f);
		shadow.effectDistance = new Vector2(0f, -8f);
		QuietFrame(card.transform);
		MenuCorners(card.transform);
		TMP_Text heading = UiKit.Label(card.transform, "Поражение", 32, TextAnchor.MiddleCenter, new Color(0.95f, 0.84f, 0.58f, 1f), singleLine: true);
		heading.overflowMode = TextOverflowModes.Overflow;
		PinMenuLine(heading, 1);
		UiKit.Label(card.transform, "Жизни кончились.", 22, TextAnchor.MiddleCenter, new Color(0.97f, 0.92f, 0.82f, 0.94f), singleLine: true);
		MenuRule(card.transform);
		Button again = UiKit.Button(card.transform, "Попробовать заново", RestartBout, 26, 64f);
		Button back = UiKit.Button(card.transform, "К выбору режима", () =>
		{
			Show(Mode.Map);
		}, 26, 64f);
		StyleMenuButton(again, primary: true);
		StyleMenuButton(back, primary: false);
		QuietFrame(again.transform);
		QuietFrame(back.transform);
		fightDefeat = root.gameObject;
		fightDefeat.SetActive(false);
	}

	private static void DressMenu(GameObject column, bool pulse = true)
	{
		Image component = column.GetComponent<Image>();
		if (component != null)
		{
			component.color = new Color(0.16f, 0.08f, 0.04f, 0.62f);
		}
		VerticalLayoutGroup component2 = column.GetComponent<VerticalLayoutGroup>();
		if (component2 != null)
		{
			component2.spacing = 8f;
			component2.padding = new RectOffset(40, 40, 30, 28);
			component2.childAlignment = TextAnchor.MiddleCenter;
			component2.childControlWidth = true;
			component2.childControlHeight = true;
			component2.childForceExpandWidth = true;
			component2.childForceExpandHeight = false;
		}
		Outline outline = column.AddComponent<Outline>();
		outline.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.55f);
		outline.effectDistance = new Vector2(2.5f, -2.5f);
		Shadow shadow = column.AddComponent<Shadow>();
		shadow.effectColor = new Color(0.04f, 0.015f, 0.01f, 0.7f);
		shadow.effectDistance = new Vector2(0f, -8f);
		MenuGlow(column.transform);
		Image[] goldEdges = MenuFrame(column.transform, new Color(0.9f, 0.74f, 0.4f, 0.72f), 18f, 2f);
		MenuFrame(column.transform, new Color(0.42f, 0.58f, 0.4f, 0.28f), 26f, 1.5f);
		MenuCorners(column.transform);
		if (pulse)
		{
			MenuBreath menuBreath = column.AddComponent<MenuBreath>();
			menuBreath.Border = outline;
			menuBreath.GoldEdges = goldEdges;
		}
	}

	private static void FrameMenuButtons(GameObject column, Button primary)
	{
		MenuBreath component = column.GetComponent<MenuBreath>();
		if (component == null)
		{
			return;
		}
		Button[] componentsInChildren = column.GetComponentsInChildren<Button>(includeInactive: true);
		Color color = new Color(0.9f, 0.74f, 0.4f, 0.48f);
		Color color2 = new Color(0.98f, 0.86f, 0.52f, 0.55f);
		Image[] array = new Image[Mathf.Max(0, componentsInChildren.Length - 1) * 4];
		Image[] array2 = new Image[4];
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			bool flag = componentsInChildren[i] == primary;
			Image[] array3 = MenuFrame(componentsInChildren[i].transform, flag ? color2 : color, 0f, flag ? 3f : 1.5f);
			for (int j = 0; j < array3.Length; j++)
			{
				array3[j].transform.SetAsFirstSibling();
				if (flag)
				{
					array2[num2++] = array3[j];
				}
				else if (num < array.Length)
				{
					array[num++] = array3[j];
				}
			}
		}
		component.PrimaryEdges = array2;
		component.ButtonEdges = array;
	}

	private static void PinMenuLine(TMP_Text text, int lines)
	{
		if (!(text == null))
		{
			TextBlock component = text.GetComponent<TextBlock>();
			if (component != null)
			{
				component.enabled = false;
			}
			text.rectTransform.localScale = Vector3.one;
			text.overflowMode = TextOverflowModes.Overflow;
			LayoutElement component2 = text.GetComponent<LayoutElement>();
			if (!(component2 == null))
			{
				float preferredHeight = (component2.minHeight = text.fontSize * 1.28f * (float)Mathf.Max(1, lines) + 4f);
				component2.preferredHeight = preferredHeight;
				component2.flexibleHeight = 0f;
			}
		}
	}

	private static void StyleCourtButton(Button button, Color fill, Color accent, Color labelColor)
	{
		if (!(button == null))
		{
			ColorBlock colors = button.colors;
			colors.normalColor = fill;
			colors.highlightedColor = new Color(Mathf.Min(1f, fill.r + 0.12f), Mathf.Min(1f, fill.g + 0.1f), Mathf.Min(1f, fill.b + 0.06f), Mathf.Min(1f, fill.a + 0.06f));
			colors.pressedColor = new Color(fill.r * 0.72f, fill.g * 0.72f, fill.b * 0.72f, fill.a);
			colors.selectedColor = colors.highlightedColor;
			button.colors = colors;
			LayoutElement component = button.GetComponent<LayoutElement>();
			if (component != null)
			{
				component.minHeight = component.preferredHeight;
				component.flexibleHeight = 0f;
				component.flexibleWidth = 1f;
			}
			TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
			if (componentInChildren != null)
			{
				componentInChildren.rectTransform.localScale = Vector3.one;
				componentInChildren.color = labelColor;
			}
			Image[] array = MenuFrame(button.transform, accent, 0f, 2f);
			for (int i = 0; i < array.Length; i++)
			{
				array[i].transform.SetAsFirstSibling();
			}
		}
	}

	private static void QuietFrame(Transform parent)
	{
		Image[] array = MenuFrame(parent, new Color(0.9f, 0.74f, 0.4f, 0.55f), 0f, 1.5f);
		for (int i = 0; i < array.Length; i++)
		{
			array[i].transform.SetAsFirstSibling();
		}
	}

	private static void HelpHead(Transform parent, string value)
	{
		PinMenuLine(UiKit.Label(parent, value, 24, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f)), 1);
	}

	private static void HelpBody(Transform parent, string value)
	{
		TMP_Text tMP_Text = UiKit.Label(parent, value, 22, TextAnchor.UpperLeft, new Color(0.97f, 0.92f, 0.82f, 0.94f));
		tMP_Text.rectTransform.localScale = Vector3.one;
		tMP_Text.overflowMode = TextOverflowModes.Overflow;
		tMP_Text.alignment = TextAlignmentOptions.TopLeft;
	}

	private static ScrollRect MenuScroll(Transform parent, float maxHeight)
	{
		GameObject gameObject = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(LayoutElement));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LayoutElement component = gameObject.GetComponent<LayoutElement>();
		component.preferredHeight = 620f;
		component.minHeight = 80f;
		component.flexibleWidth = 1f;
		component.flexibleHeight = 0f;
		GameObject gameObject2 = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Image component2 = gameObject2.GetComponent<Image>();
		component2.color = new Color(0f, 0f, 0f, 0f);
		component2.raycastTarget = true;
		UiKit.Stretch(gameObject2.GetComponent<RectTransform>());
		GameObject gameObject3 = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		RectTransform component3 = gameObject3.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0f, 1f);
		component3.anchorMax = new Vector2(1f, 1f);
		component3.pivot = new Vector2(0.5f, 1f);
		component3.anchoredPosition = Vector2.zero;
		component3.sizeDelta = new Vector2(0f, 0f);
		component3.localScale = Vector3.one;
		VerticalLayoutGroup component4 = gameObject3.GetComponent<VerticalLayoutGroup>();
		component4.spacing = 6f;
		component4.padding = new RectOffset(0, 0, 2, 4);
		component4.childAlignment = TextAnchor.UpperLeft;
		component4.childControlWidth = true;
		component4.childControlHeight = true;
		component4.childForceExpandWidth = true;
		component4.childForceExpandHeight = false;
		ContentSizeFitter component5 = gameObject3.GetComponent<ContentSizeFitter>();
		component5.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		component5.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		ScrollRect component6 = gameObject.GetComponent<ScrollRect>();
		component6.viewport = gameObject2.GetComponent<RectTransform>();
		component6.content = component3;
		component6.horizontal = false;
		component6.vertical = true;
		component6.movementType = ScrollRect.MovementType.Clamped;
		component6.scrollSensitivity = 28f;
		component6.inertia = true;
		FitScroll fitScroll = gameObject.AddComponent<FitScroll>();
		fitScroll.Scroll = component6;
		fitScroll.Slot = component;
		fitScroll.MaxHeight = maxHeight;
		return component6;
	}

	private static Image MenuGlow(Transform column)
	{
		Image image = UiKit.Image(column, "TitleGlow", new Color(0.9f, 0.66f, 0.28f, 0.16f));
		image.sprite = UiKit.Circle;
		RectTransform rectTransform = image.rectTransform;
		rectTransform.anchorMin = new Vector2(0.16f, 1f);
		rectTransform.anchorMax = new Vector2(0.84f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, -6f);
		rectTransform.sizeDelta = new Vector2(0f, 72f);
		rectTransform.localScale = Vector3.one;
		IgnoreLayout(image.gameObject);
		return image;
	}

	private static Image[] MenuFrame(Transform column, Color color, float inset, float thickness)
	{
		return new Image[4]
		{
			MenuEdge(column, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(inset, 0f - thickness), new Vector2(0f - inset, 0f), color),
			MenuEdge(column, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(inset, 0f), new Vector2(0f - inset, thickness), color),
			MenuEdge(column, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, inset), new Vector2(thickness, 0f - inset), color),
			MenuEdge(column, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f - thickness, inset), new Vector2(0f, 0f - inset), color)
		};
	}

	private static Image MenuEdge(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
	{
		Image image = UiKit.Image(parent, "Edge", color);
		RectTransform rectTransform = image.rectTransform;
		rectTransform.anchorMin = anchorMin;
		rectTransform.anchorMax = anchorMax;
		rectTransform.offsetMin = offsetMin;
		rectTransform.offsetMax = offsetMax;
		rectTransform.localScale = Vector3.one;
		IgnoreLayout(image.gameObject);
		return image;
	}

	private static Image[] MenuCorners(Transform column)
	{
		Color color = new Color(0.92f, 0.76f, 0.42f, 0.92f);
		Color color2 = new Color(0.46f, 0.62f, 0.42f, 0.9f);
		Vector2[] array = new Vector2[4]
		{
			new Vector2(0f, 1f),
			new Vector2(1f, 1f),
			new Vector2(0f, 0f),
			new Vector2(1f, 0f)
		};
		Vector2[] array2 = new Vector2[4]
		{
			new Vector2(16f, -16f),
			new Vector2(-16f, -16f),
			new Vector2(16f, 16f),
			new Vector2(-16f, 16f)
		};
		Image[] array3 = new Image[4];
		for (int i = 0; i < 4; i++)
		{
			array3[i] = MenuGem(column, array[i], array2[i], 12f, color);
			MenuGem(array3[i].transform, new Vector2(0.5f, 0.5f), Vector2.zero, 5f, color2);
		}
		return array3;
	}

	private static Image MenuGem(Transform parent, Vector2 anchor, Vector2 place, float size, Color color)
	{
		Image image = UiKit.Image(parent, "Gem", color);
		RectTransform rectTransform = image.rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = anchor);
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = place;
		rectTransform.sizeDelta = new Vector2(size, size);
		rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
		rectTransform.localScale = Vector3.one;
		IgnoreLayout(image.gameObject);
		return image;
	}

	private static void IgnoreLayout(GameObject go)
	{
		LayoutElement layoutElement = go.GetComponent<LayoutElement>();
		if (layoutElement == null)
		{
			layoutElement = go.AddComponent<LayoutElement>();
		}
		layoutElement.ignoreLayout = true;
	}

	private static void MenuRule(Transform parent)
	{
		GameObject gameObject = new GameObject("Rule", typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = 18f;
		layoutElement.preferredHeight = 18f;
		layoutElement.flexibleWidth = 1f;
		Color color = new Color(0.9f, 0.76f, 0.46f, 0.92f);
		Image image = UiKit.Image(gameObject.transform, "Line", color);
		RectTransform rectTransform = image.rectTransform;
		rectTransform.anchorMin = new Vector2(0.06f, 0.5f);
		rectTransform.anchorMax = new Vector2(0.94f, 0.5f);
		rectTransform.sizeDelta = new Vector2(0f, 2f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.localScale = Vector3.one;
		IgnoreLayout(image.gameObject);
		MenuGem(gameObject.transform, new Vector2(0.5f, 0.5f), Vector2.zero, 9f, color);
		MenuGem(gameObject.transform, new Vector2(0.06f, 0.5f), Vector2.zero, 6f, color);
		MenuGem(gameObject.transform, new Vector2(0.94f, 0.5f), Vector2.zero, 6f, color);
	}

	private static void StyleMenuButton(Button button, bool primary)
	{
		if (!(button == null))
		{
			ColorBlock colors = button.colors;
			if (primary)
			{
				colors.normalColor = new Color(0.82f, 0.56f, 0.2f, 0.96f);
				colors.highlightedColor = new Color(0.94f, 0.72f, 0.32f, 1f);
				colors.pressedColor = new Color(0.58f, 0.36f, 0.12f, 0.98f);
			}
			else
			{
				colors.normalColor = new Color(0.26f, 0.12f, 0.06f, 0.55f);
				colors.highlightedColor = new Color(0.4f, 0.22f, 0.1f, 0.7f);
				colors.pressedColor = new Color(0.16f, 0.08f, 0.04f, 0.78f);
			}
			colors.selectedColor = colors.highlightedColor;
			button.colors = colors;
			LayoutElement component = button.GetComponent<LayoutElement>();
			if (component != null)
			{
				component.minHeight = component.preferredHeight;
				component.flexibleHeight = 0f;
				component.flexibleWidth = 1f;
			}
			TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
			if (!(componentInChildren == null))
			{
				componentInChildren.rectTransform.localScale = Vector3.one;
				componentInChildren.color = (primary ? new Color(0.24f, 0.1f, 0.04f, 1f) : new Color(0.96f, 0.9f, 0.78f, 0.92f));
			}
		}
	}

	private GameObject Page(string name)
	{
		RectTransform parent = UiKit.Stretch(safe, name);
		GameObject gameObject = new GameObject("Column", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0.5f, 0.5f);
		component.sizeDelta = new Vector2(720f, 0f);
		Image component2 = gameObject.GetComponent<Image>();
		component2.sprite = UiKit.Panel;
		component2.type = Image.Type.Simple;
		component2.color = new Color(0.1f, 0.06f, 0.04f, 0.9f);
		component2.raycastTarget = true;
		VerticalLayoutGroup component3 = gameObject.GetComponent<VerticalLayoutGroup>();
		component3.spacing = 12f;
		component3.padding = new RectOffset(32, 32, 20, 20);
		component3.childAlignment = TextAnchor.MiddleCenter;
		component3.childControlWidth = true;
		component3.childControlHeight = true;
		component3.childForceExpandWidth = true;
		component3.childForceExpandHeight = false;
		ContentSizeFitter component4 = gameObject.GetComponent<ContentSizeFitter>();
		component4.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
		component4.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		return gameObject;
	}

	private static RawImage MakeRaw(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(RawImage));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RawImage component = gameObject.GetComponent<RawImage>();
		component.raycastTarget = false;
		component.color = new Color(1f, 1f, 1f, 0f);
		return component;
	}

	private static Image MakeSprite(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Image component = gameObject.GetComponent<Image>();
		component.raycastTarget = false;
		component.preserveAspect = true;
		component.color = new Color(1f, 1f, 1f, 0f);
		return component;
	}

	private void SmoothStand(ref float x, ref float feet, ref float scale)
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
			float t = 1f - Mathf.Exp((0f - Mathf.Max(frameDt, 0.0001f)) * 7f);
			shownX = Mathf.Lerp(shownX, x, t);
			shownFeet = Mathf.Lerp(shownFeet, feet, t);
			shownScale = Mathf.Lerp(shownScale, scale, t);
		}
		x = shownX;
		feet = shownFeet;
		scale = shownScale;
	}

	private void PoseKey(string key, bool aspect)
	{
		PoseActor(string.IsNullOrEmpty(key) ? null : Biggest(key), aspect);
	}

	private void PoseActor(Sprite sprite, bool aspect, bool cut = false)
	{
		if (actor == null)
		{
			return;
		}
		if (sprite == null)
		{
			actor.sprite = null;
			actor.color = new Color(1f, 1f, 1f, 0f);
			if (actorGhost != null)
			{
				actorGhost.color = new Color(1f, 1f, 1f, 0f);
			}
		}
		else if (cut)
		{
			actorBlend = 1f;
			actor.sprite = sprite;
			actor.preserveAspect = aspect;
			actor.color = Color.white;
			if (actorGhost != null)
			{
				actorGhost.color = new Color(1f, 1f, 1f, 0f);
			}
		}
		else if (actor.sprite == sprite)
		{
			actor.preserveAspect = aspect;
		}
		else
		{
			if (actorGhost != null && actor.sprite != null)
			{
				actorGhost.sprite = actor.sprite;
				actorGhost.preserveAspect = actor.preserveAspect;
				actorBlend = 0f;
			}
			else
			{
				actorBlend = 0f;
			}
			actor.sprite = sprite;
			actor.preserveAspect = aspect;
		}
	}

	private void TickActorFade()
	{
		if (actor == null)
		{
			return;
		}
		if (mode == Mode.Alchemy && alchemySplit)
		{
			actorBlend = 1f;
			if (actor.sprite != null)
			{
				actor.color = Color.white;
			}
			if (actorGhost != null)
			{
				actorGhost.color = new Color(1f, 1f, 1f, 0f);
			}
			return;
		}
		float blendSpan = (mode == Mode.Jumps || mode == Mode.Spar || mode == Mode.Parry || mode == Mode.Duel) ? 0.08f : 0.14f;
		actorBlend = Mathf.MoveTowards(actorBlend, 1f, frameDt / blendSpan);
		float num = Mathf.SmoothStep(0f, 1f, actorBlend);
		bool flag = actorGhost != null && actorGhost.sprite != null && actorGhost.sprite != actor.sprite && actor.sprite != null;
		float a = (flag ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(actorBlend / 0.45f)) : num);
		if (actor.sprite != null)
		{
			actor.color = new Color(1f, 1f, 1f, a);
		}
		if (!(actorGhost == null))
		{
			CopyRect(actor.rectTransform, actorGhost.rectTransform);
			if (mode == Mode.Jumps && actorGhost.sprite != null && actorGhost.sprite.name.StartsWith("jump_"))
			{
				int sole = 0;
				int.TryParse(actorGhost.sprite.name.Substring(5), out sole);
				sole--;
				if (sole >= 0 && sole < AgilityJumpSole.Length)
				{
					actorGhost.rectTransform.pivot = AgilityJumpSole[sole];
				}
			}
			actorGhost.color = new Color(1f, 1f, 1f, flag ? (1f - num) : 0f);
		}
	}

	private static void CopyRect(RectTransform from, RectTransform to)
	{
		if (!(from == null) && !(to == null))
		{
			to.anchorMin = from.anchorMin;
			to.anchorMax = from.anchorMax;
			to.pivot = from.pivot;
			to.sizeDelta = from.sizeDelta;
			to.anchoredPosition = from.anchoredPosition;
		}
	}

	private static Image EdgeRim(Transform parent, float x0, float y0, float x1, float y1)
	{
		Image image = UiKit.Image(parent, "Rim", new Color(1f, 0.28f, 0.12f, 0f));
		StretchZone(image.rectTransform, x0, y0, x1, y1);
		return image;
	}

	private static void SetSprite(Image image, string key)
	{
		if (!(image == null))
		{
			if (string.IsNullOrEmpty(key))
			{
				image.sprite = null;
				image.color = new Color(1f, 1f, 1f, 0f);
			}
			else
			{
				Sprite sprite = (image.sprite = Biggest(key));
				image.preserveAspect = true;
				image.color = ((sprite == null) ? new Color(1f, 1f, 1f, 0f) : Color.white);
			}
		}
	}

	private static Sprite Biggest(string key)
	{
		Sprite[] array = Resources.LoadAll<Sprite>("Art/" + key);
		Sprite sprite = null;
		float num = 0f;
		if (array != null)
		{
			foreach (Sprite sprite2 in array)
			{
				if (!(sprite2 == null))
				{
					float num2 = sprite2.rect.width * sprite2.rect.height;
					if (!(num2 <= num))
					{
						num = num2;
						sprite = sprite2;
					}
				}
			}
		}
		if (sprite == null)
		{
			sprite = Resources.Load<Sprite>("Art/" + key);
		}
		if (sprite != null && sprite.texture != null)
		{
			sprite.texture.filterMode = FilterMode.Bilinear;
			sprite.texture.anisoLevel = 0;
		}
		return sprite;
	}

	private static RectTransform MeterTrack(Transform parent, string name, Color fill, Color rim, float y0, float y1, out Image fillImage)
	{
		Color trough = new Color(fill.r * 0.28f, fill.g * 0.28f, fill.b * 0.28f, 0.96f);
		Image image = UiKit.Image(parent, name, trough);
		image.raycastTarget = false;
		fillImage = UiKit.Image(image.transform, "Fill", fill);
		fillImage.raycastTarget = false;
		fillImage.type = Image.Type.Simple;
		fillImage.preserveAspect = false;
		RectTransform fillRect = fillImage.rectTransform;
		fillRect.pivot = new Vector2(0f, 0.5f);
		fillRect.anchorMin = new Vector2(0f, 0f);
		fillRect.anchorMax = new Vector2(0f, 1f);
		fillRect.anchoredPosition = Vector2.zero;
		fillRect.sizeDelta = Vector2.zero;
		RectTransform rect = image.rectTransform;
		rect.anchorMin = new Vector2(0.7f, y0);
		rect.anchorMax = new Vector2(0.96f, y1);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		rect.localScale = Vector3.one;
		return rect;
	}

	private static void PaintMeter(Image fill, float value)
	{
		if (fill == null)
		{
			return;
		}
		RectTransform rect = fill.rectTransform;
		RectTransform parent = rect.parent as RectTransform;
		float width = parent != null ? parent.rect.width : 0f;
		float shown = Mathf.Clamp01(value);
		fill.type = Image.Type.Simple;
		fill.preserveAspect = false;
		rect.pivot = new Vector2(0f, 0.5f);
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = new Vector2(0f, 1f);
		rect.anchoredPosition = Vector2.zero;
		rect.sizeDelta = new Vector2(width * shown, 0f);
		rect.localScale = Vector3.one;
	}

	private static void StretchZone(RectTransform rt, float x0, float y0, float x1, float y1)
	{
		rt.anchorMin = new Vector2(x0, y0);
		rt.anchorMax = new Vector2(x1, y1);
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
		rt.pivot = new Vector2(0.5f, 0.5f);
	}

	private static void SetMark(RectTransform mark, float t)
	{
		mark.anchorMin = new Vector2(0f, t);
		mark.anchorMax = new Vector2(1f, t);
		mark.sizeDelta = new Vector2(8f, 6f);
		mark.anchoredPosition = Vector2.zero;
	}

	private static Lesson[] Alchemy()
	{
		return new Lesson[7]
		{
			new Lesson
			{
				Title = "Алхимия · помешать",
				Backdrop = "alchemy_workshop",
				Fx = "bubbles",
				Beats = new Beat[1] { Beat.Steady(channelB: false, 2f, resetOnLeave: true, "У стола помешивайте зелье. Держите сжатие A в полосе.") }
			},
			new Lesson
			{
				Title = "Алхимия · влить",
				Backdrop = "alchemy_workshop",
				Fx = "sparks",
				Beats = new Beat[2]
				{
					Beat.Lift(channelB: false, "Влейте плавно примерно до отметки."),
					Beat.Surge(channelB: false, "Теперь от нуля резко поднимите канал.")
				}
			},
			new Lesson
			{
				Title = "Алхимия · пламя",
				Backdrop = "alchemy_workshop",
				Fx = "dust",
				Beats = new Beat[2]
				{
					Beat.Lift(channelB: false, "Поднимите огонь плавно до отметки."),
					Beat.Surge(channelB: false, "От нуля резко разожгите пламя.")
				}
			},
			new Lesson
			{
				Title = "Алхимия · капля",
				Backdrop = "alchemy_workshop",
				Fx = "fire",
				Beats = new Beat[2]
				{
					Beat.Lift(channelB: true, "Капля: плавно поднимите раскрытие."),
					Beat.Surge(channelB: true, "От нуля резко поднимите раскрытие.")
				}
			},
			new Lesson
			{
				Title = "Алхимия · раскрыть",
				Backdrop = "alchemy_workshop",
				Fx = "frost",
				Beats = new Beat[1] { Beat.Steady(channelB: true, 2f, resetOnLeave: false, "Раскройте ладонь и удерживайте канал B в полосе.") }
			},
			new Lesson
			{
				Title = "Алхимия · рецепт",
				Backdrop = "alchemy_workshop",
				Fx = "spell_1",
				Beats = new Beat[6]
				{
					Beat.Steady(channelB: false, 1.5f, resetOnLeave: false, "Рецепт. Удержите сжатие A."),
					Beat.Lift(channelB: false, "Рецепт. Плавно поднимите A."),
					Beat.Surge(channelB: false, "Рецепт. Резко поднимите A."),
					Beat.Steady(channelB: true, 1.5f, resetOnLeave: false, "Рецепт. Удержите раскрытие B."),
					Beat.Lift(channelB: true, "Рецепт. Плавно поднимите B."),
					Beat.Surge(channelB: true, "Рецепт. Резко поднимите B.")
				}
			},
			new Lesson
			{
				Title = "Алхимия · варка",
				Backdrop = "alchemy_workshop",
				Fx = "cloud",
				Beats = new Beat[6]
				{
					Beat.Lift(channelB: false, "Варка. Плавно поднимите A."),
					Beat.Surge(channelB: false, "Варка. Резко поднимите A."),
					Beat.Steady(channelB: false, 2.5f, resetOnLeave: true, "Варка. Держите сжатие A."),
					Beat.Lift(channelB: false, "Варка. Ещё раз плавно поднимите A."),
					Beat.Surge(channelB: false, "Варка. Ещё раз резко поднимите A."),
					Beat.Steady(channelB: false, 2f, resetOnLeave: false, "Варка. Снова удержите A.")
				}
			}
		};
	}

	private static string FightName(int level)
	{
		switch (Mathf.Clamp(level, 0, 9))
		{
		case 0: return "Знакомство с боем";
		case 1: return "Первые столкновения";
		case 2: return "Контроль действий";
		case 3: return "Реакция";
		case 4: return "Уверенная подготовка";
		case 5: return "Тактическая подготовка";
		case 6: return "Продвинутый бой";
		case 7: return "Проверка мастерства";
		case 8: return "Предэкзаменационная подготовка";
		default: return "Экзамен боевой подготовки";
		}
	}

	private static string FightNote(int level)
	{
		switch (Mathf.Clamp(level, 0, 9))
		{
		case 0: return "Четыре последовательных удара A1.";
		case 1: return "Чередование атак и защиты от удара.";
		case 2: return "Слабые и сильные удары каналом A.";
		case 3: return "Атаки и блоки с использованием обоих каналов.";
		case 4: return "Удары A и B, а также удержание защиты.";
		case 5: return "Выбор между атакой и блоком в нужный момент.";
		case 6: return "Длинная последовательность знакомых боевых знаков.";
		case 7: return "Все освоенные знаки. На выполнение каждого даётся 8 секунд.";
		case 8: return "Продолжительный спарринг. На каждый знак даётся 7 секунд.";
		default: return "Финальная проверка навыков. На каждый знак даётся 6 секунд.";
		}
	}

	private static Lesson FightCourse(int level)
	{
		level = Mathf.Clamp(level, 0, 9);
		Beat[] beats;
		switch (level)
		{
		case 0:
			beats = new Beat[4]
			{
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: false, strong: false, "Снова A1."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: false, strong: false, "Последний A1.")
			};
			break;
		case 1:
			beats = new Beat[6]
			{
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.BlockCue("Блок B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.BlockCue("Блок B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.BlockCue("Блок B3.")
			};
			break;
		case 2:
			beats = new Beat[8]
			{
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.BlockCue("Блок B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.BlockCue("Блок B3.")
			};
			break;
		case 3:
			beats = new Beat[8]
			{
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: true, strong: false, "B1."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.BlockCue("Блок B3."),
				Beat.Cue(channelB: true, strong: true, "B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Cue(channelB: true, strong: false, "B1."),
				Beat.BlockCue("Блок B3.")
			};
			break;
		case 4:
			beats = new Beat[8]
			{
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Band(2.2f, "Защита A2."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.Cue(channelB: true, strong: false, "B1."),
				Beat.Band(2.2f, "Снова A2."),
				Beat.Cue(channelB: true, strong: true, "B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.BlockCue("Блок B3.")
			};
			break;
		case 5:
			beats = new Beat[9]
			{
				Beat.Cue(channelB: true, strong: true, "B3."),
				Beat.Cue(channelB: false, strong: false, "A1."),
				Beat.Band(2.4f, "Защита A2."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.BlockCue("Блок B3."),
				Beat.Cue(channelB: true, strong: false, "B1."),
				Beat.Cue(channelB: false, strong: true, "A3."),
				Beat.Band(2.2f, "A2."),
				Beat.Cue(channelB: false, strong: false, "A1.")
			};
			break;
		default:
			int count = 8 + (level - 5);
			beats = new Beat[count];
			for (int i = 0; i < count; i++)
			{
				int kind = (i + level) % 5;
				if (kind == 0)
				{
					beats[i] = Beat.Cue(channelB: false, strong: false, "A1.");
				}
				else if (kind == 1)
				{
					beats[i] = Beat.Cue(channelB: false, strong: true, "A3.");
				}
				else if (kind == 2)
				{
					beats[i] = Beat.Cue(channelB: true, strong: false, "B1.");
				}
				else if (kind == 3)
				{
					beats[i] = Beat.BlockCue("Блок B3.");
				}
				else
				{
					beats[i] = Beat.Band(2f + (level - 6) * 0.15f, "Защита A2.");
				}
			}
			break;
		}
		return new Lesson
		{
			Title = FightName(level),
			Backdrop = (level >= 8) ? "library" : "corridor",
			Actor = "mage_2",
			Fx = "fire",
			Mortal = true,
			Beats = beats
		};
	}

	private static Lesson Spar()
	{
		Beat[] array = new Beat[8];
		for (int i = 0; i < array.Length; i++)
		{
			bool flag = i % 2 == 1;
			array[i] = (flag ? Beat.BlockCue("Искра. Блок B3.") : Beat.Cue(channelB: false, strong: false, "Искра. Удар A1."));
		}
		return new Lesson
		{
			Title = "Искры",
			Backdrop = "corridor",
			Actor = "mage_2",
			Fx = "fire",
			Mortal = true,
			Beats = array
		};
	}

	private static Lesson Parry()
	{
		Beat[] array = new Beat[4]
		{
			Beat.Cue(channelB: false, strong: false, "Оттолкни! A1."),
			Beat.Cue(channelB: false, strong: true, "Оттолкни! A3."),
			Beat.Cue(channelB: true, strong: false, "Оттолкни! B1."),
			Beat.Cue(channelB: true, strong: true, "Оттолкни! B3. Не в максимум.")
		};
		Beat[] array2 = new Beat[8];
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i] = array[i % 4];
		}
		return new Lesson
		{
			Title = "Оттолкни",
			Backdrop = "star_hall",
			Actor = "mage_3",
			Fx = "spell_2",
			Mortal = true,
			Beats = array2
		};
	}

	private static Lesson Duel(int index)
	{
		Beat[] beats = index switch
		{
			0 => new Beat[7]
			{
				Beat.Cue(channelB: false, strong: false, "Тень 1. A1."),
				Beat.Cue(channelB: false, strong: true, "Тень 1. A3."),
				Beat.Band(2.6f, "Тень 1. Защита A2."),
				Beat.Cue(channelB: false, strong: true, "Тень 1. A3."),
				Beat.Cue(channelB: true, strong: false, "Тень 1. B1."),
				Beat.Band(2.4f, "Тень 1. Снова A2."),
				Beat.Cue(channelB: true, strong: true, "Тень 1. B3.")
			}, 
			1 => new Beat[8]
			{
				Beat.Cue(channelB: true, strong: true, "Тень 2. B3."),
				Beat.Cue(channelB: false, strong: false, "Тень 2. A1."),
				Beat.Cue(channelB: false, strong: true, "Тень 2. A3."),
				Beat.Band(3f, "Тень 2. Держите A2."),
				Beat.Cue(channelB: false, strong: false, "Тень 2. A1."),
				Beat.Cue(channelB: true, strong: false, "Тень 2. B1."),
				Beat.Band(2.5f, "Тень 2. A2."),
				Beat.Cue(channelB: false, strong: true, "Тень 2. A3.")
			}, 
			_ => new Beat[9]
			{
				Beat.Cue(channelB: false, strong: false, "Тень 3. A1."),
				Beat.Cue(channelB: true, strong: false, "Тень 3. B1."),
				Beat.Cue(channelB: false, strong: true, "Тень 3. A3."),
				Beat.Band(3f, "Тень 3. Защита A2."),
				Beat.Cue(channelB: true, strong: true, "Тень 3. B3."),
				Beat.Cue(channelB: false, strong: true, "Тень 3. A3."),
				Beat.Band(3f, "Тень 3. Ещё A2."),
				Beat.Cue(channelB: false, strong: false, "Тень 3. A1."),
				Beat.Cue(channelB: true, strong: true, "Тень 3. Последний B3.")
			}, 
		};
		return new Lesson
		{
			Title = "Теневая схватка " + (index + 1),
			Backdrop = ((index == 2) ? "library" : "star_hall"),
			Actor = "mage_4",
			Prop = null,
			Fx = "shadow",
			Mortal = true,
			Beats = beats
		};
	}
}
