using System;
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
		Alchemy,
		Rope,
		Jumps,
		Vine,
		Spar,
		Parry,
		Duel,
		Victory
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

	private Image actor;

	private Image actorGhost;

	private Image alchemyTable;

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

	private Image linkDot;

	private RectTransform meterPanel;

	private TMP_Text pauseLabel;

	private Image[] lifePips;

	private Image progressFill;

	private RectTransform hudButtons;

	private Image debugMark;

	private bool debugHud = true;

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

	private TMP_Text agilityLock;

	private TMP_Text fightLock;

	private TMP_Text victoryBody;

	private TMP_Text playLabel;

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

	private FrameReel[] spellbook;

	private FrameReel shotReel;

	private Body body;

	private bool tripped;

	private const float JumpRise = 0.72f;

	private const float JumpFall = 0.8f;

	private const float JumpLand = 0.36f;

	private const float JumpHeight = 0.48f;

	private static readonly Vector4[] JumpFits = new Vector4[4]
	{
		new Vector4(0.4073f, 0.0618f, 1f, 1f),
		new Vector4(0.3342f, 0.0892f, 1f, 1f),
		new Vector4(0.4795f, 0.2244f, 1.16f, 1.0311f),
		new Vector4(0.3822f, 0.0658f, 1f, 1f)
	};

	private static readonly Vector4[] FallFits = new Vector4[2]
	{
		new Vector4(0.4507f, 0.0207f, 1f, 1f),
		new Vector4(0.7356f, 0.1133f, 1f, 1f)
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

	private static readonly Vector3[] CastFits = new Vector3[3]
	{
		new Vector3(0.3078f, 0.0051f, 0.7341125f),
		new Vector3(0.344f, 0.1109f, 0.6780227f),
		new Vector3(0.371f, 0.0315f, 0.6833448f)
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

	private static readonly Vector3[] FoeAtkFits = new Vector3[4]
	{
		new Vector3(0.5892f, 0.0646f, 0.75f),
		new Vector3(0.5306f, 0.1199f, 0.7512094f),
		new Vector3(0.6015f, 0.0714f, 0.75f),
		new Vector3(0.6111f, 0.0666f, 0.75f)
	};

	private bool Unlocked => true;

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
		PlayerPrefs.DeleteKey("tt_courtyards");
		PlayerPrefs.DeleteKey("tt_clear");
		PlayerPrefs.Save();
		BuildUi();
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
			Keyboard current = Keyboard.current;
			if (current != null && current[Key.F8].wasPressedThisFrame)
			{
				SetDebugHud(!debugHud);
			}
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
		if (lesson != null && beat < lesson.Beats.Length)
		{
			Beat step = lesson.Beats[beat];
			if (step.Kind == BeatKind.Cue)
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
	}

	private string Describe(Beat step)
	{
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
		string text3 = (IsFight(mode) ? "2,4 с" : "1,35 с");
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
			prompt.text = CueLine(step, wait: false);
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
				prompt.text = "Сначала отпустите оба канала ниже 22%.";
				return;
			}
			sense.Clear();
			gate = true;
			phase = 1;
			clock = 0f;
			return;
		}
		if (phase == 1)
		{
			prompt.text = CueLine(step, wait: true);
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
		prompt.text = CueLine(step, wait: false);
		if (phase == 3)
		{
			if (step.Block)
			{
				EndShot();
				Pass("Чисто");
			}
			else if (!shotLive)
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
			float num2 = (IsFight(mode) ? 2.4f : 1.35f);
			if (clock >= num2)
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
		else if (!(actor == null) && !(fx == null))
		{
			Vector2 vector = CastNorm();
			Vector2 to = ((foe != null) ? BodyNorm(foe.rectTransform, 0.44f, 0.58f) : (vector + new Vector2(0.4f, 0f)));
			if (to.x < vector.x + 0.08f)
			{
				to.x = vector.x + 0.08f;
			}
			StartShot(outward: true, vector, to, TakeSpell());
			BeginCast();
			BeginFoeGuard();
		}
	}

	private void BeginFoeGuard()
	{
		foeSwinging = false;
		foeGuardHold = 0.3f;
		if (foeGuardReel == null || foeGuardReel.Frames == null || foeGuardReel.Frames.Length == 0)
		{
			foeGuarding = false;
			return;
		}
		foeGuardReel.Restart();
		foeGuarding = true;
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
			Vector2 to = ((actor != null) ? BodyNorm(actor.rectTransform, 0.48f, 0.58f) : new Vector2(num7 - 0.4f, y));
			if (to.x > num7 - 0.08f)
			{
				to.x = num7 - 0.08f;
			}
			StartShot(outward: false, new Vector2(num7, y), to, TakeSpell());
		}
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
		if (IsBlocking() && shotOut)
		{
			EndShot();
		}
		else if (shotLive && !(fx == null) && !paused)
		{
			shotTime += dt;
			float num = (IsFight(mode) ? 1.15f : 0.64f);
			float num2 = Mathf.Clamp01(shotTime / num);
			TrackShotToHand();
			PlaceShot(num2);
			Sprite frame = shotReel?.FrameAt(num2);
			float alpha = ShotAlpha(num2);
			PresentFx(frame, alpha);
			if (num2 >= 1f)
			{
				EndShot();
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
		float t = (shotOut ? (1f - (1f - u) * (1f - u)) : Mathf.SmoothStep(0f, 1f, u));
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
		prompt.text = BandLine(step);
		if (sense.A.Value >= 0.9f)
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
		else if ((accum > 0.12f) & failOnLeave)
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
			}
			MoveVine(vine, 0f);
		}
		else if (phase == 1)
		{
			prompt.text = (vine ? "Канал A: держите 40–60%. Уход из полосы дольше 0,2 с — падение." : ("Канал A: теперь держите 40–60% " + Seconds(step.Hold) + " с. 90% или уход дольше 0,2 с — промах."));
			if (sense.A.Value >= 0.9f)
			{
				Miss("Максимум — провал");
				return;
			}
			if (!sense.A.InBand)
			{
				outside += dt;
				if (outside > 0.2f)
				{
					Miss(vine ? "Упали с лозы" : "Вышли из полосы");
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
		title.text = "Двор ловкости";
		SetSprite(prop, null);
		SetSprite(propB, null);
		if (air == Air.Ground)
		{
			hop = 0f;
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
			prompt.text = "Приземление. Новый прыжок — когда оба канала снова ниже 22%.";
			hop = 0f;
			if (airTime >= 0.36f)
			{
				air = Air.Ground;
				airTime = 0f;
				jumpArmed = sense.Resting;
			}
		}
	}

	private void Miss(string why)
	{
		Flash(why, bad: true);
		if (lesson != null && lesson.Mortal)
		{
			hp--;
			if (hp <= 0)
			{
				hp = 5;
				beat = 0;
				Flash(why + ". Удар прошёл, схватка сначала.", bad: true);
			}
		}
		BeginBeat();
	}

	private void Pass(string why)
	{
		bool flag = mode == Mode.Alchemy;
		Flash(why, bad: false);
		beat++;
		if (flag)
		{
			BeginAlchemyStir();
		}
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
		sense.Clear();
		if (!keepGuard)
		{
			guardHeld = false;
		}
		keepGuard = false;
		foeSwinging = false;
		foeGuarding = false;
		foeGuardHold = 0f;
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
				prompt.text = Describe(lesson.Beats[beat]);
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
				victoryBody.text = "Зелье готово.\nДвор ловкости и двор боя открыты.";
				Show(Mode.Victory);
			}
		}
		else if (mode == Mode.Vine)
		{
			victoryBody.text = "Лоза бросила вверх.\nДвор ловкости пройден.";
			Show(Mode.Victory);
		}
		else if (mode == Mode.Spar)
		{
			OpenBrief(4);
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
			victoryBody.text = "Тень отступила.\nДвор боя пройден.";
			Show(Mode.Victory);
		}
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
		if (pauseLabel != null)
		{
			pauseLabel.text = "Пауза";
		}
		menuPage.SetActive(next == Mode.Menu);
		mapPage.SetActive(next == Mode.Map);
		settingsPage.SetActive(next == Mode.Settings);
		helpPage.SetActive(next == Mode.Help);
		victoryPage.SetActive(next == Mode.Victory);
		if (briefPage != null)
		{
			briefPage.SetActive(value: false);
		}
		bool flag = IsPlay(next);
		controls.gameObject.SetActive(flag && debugHud);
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
		case Mode.Victory:
			PlayLoop("hearth");
			break;
		case Mode.Rope:
		case Mode.Jumps:
		case Mode.Vine:
			PlayLoop("bridge");
			break;
		default:
			PlayLoop("ruins");
			break;
		}
		if (next == Mode.Map || !flag)
		{
			PoseKey((next == Mode.Map || next == Mode.Menu) ? null : "mage_1", aspect: true);
			SetSprite(prop, null);
			SetSprite(propB, null);
			HideFx();
		}
		ApplyStand();
		if (next == Mode.Settings)
		{
			TintHand();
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
			text = "Двор ловкости";
			text2 = "Впереди мост. Прыжок берётся коротким импульсом, не силой.";
			text3 = "Канал A: оба канала ниже 22%, затем импульс от 35% и ниже 70%, сразу отпустите. Сильный жест не прыгает.";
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
			text2 = "Котёл ждёт у стола. Первое задание — помешать зелье, не пролив его.";
			text3 = "Канал A, сжатие: держите 40–60% две секунды. Выше 90% или долгий уход из полосы — промах.";
			break;
		}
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
		if (briefPage != null)
		{
			briefPage.SetActive(value: true);
		}
		pageBlend = 0f;
	}

	private void ConfirmBrief()
	{
		int num = briefKind;
		briefKind = 0;
		if (briefPage != null)
		{
			briefPage.SetActive(value: false);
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
			StartAlchemy();
			break;
		}
	}

	private void StartAlchemy()
	{
		hp = 5;
		lesson = Alchemy()[0];
		beat = 0;
		Show(Mode.Alchemy);
		BeginBeat();
	}

	private void StartAgility()
	{
		lesson = null;
		air = Air.Ground;
		airTime = 0f;
		hop = 0f;
		jumpArmed = false;
		Show(Mode.Jumps);
		title.text = "Двор ловкости";
		prompt.text = "Канал A, сжатие: импульс от 35% и ниже 70%, сразу отпустите. Сильный жест не прыгает.";
		PoseKey("jump_1", aspect: true);
		SetSprite(prop, null);
		SetSprite(propB, null);
		HideFx();
		ApplyStand();
	}

	private void StartFight()
	{
		hp = 5;
		lesson = Spar();
		beat = 0;
		Show(Mode.Spar);
		BeginBeat();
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

	private void TogglePause()
	{
		if (IsPlay(mode))
		{
			paused = !paused;
			if (pauseLabel != null)
			{
				pauseLabel.text = (paused ? "Продолжить" : "Пауза");
			}
			if (!paused)
			{
				sense.Clear();
			}
		}
	}

	private void RefreshLocks()
	{
		agilityLock.text = "Двор ловкости";
		fightLock.text = "Двор боя";
	}

	private void RefreshMenu()
	{
		if (playLabel != null)
		{
			playLabel.text = (Unlocked ? "Продолжить" : "Играть");
		}
	}

	private void PlayOrContinue()
	{
		if (Unlocked)
		{
			Show(Mode.Map);
		}
		else
		{
			OpenBrief(1);
		}
	}

	private void SetHand(bool right)
	{
		rig.RightHand = right;
		rig.Save();
		TintHand();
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
			channelReadout.text = "A " + Pct(rig.A) + "    B " + Pct(rig.B);
			channelReadout.color = ((rig.A >= 0.4f && rig.A <= 0.6f) ? UiKit.Gold : UiKit.Cream);
		}
		if (playMeters != null)
		{
			playMeters.text = "Канал A: " + Pct(rig.A) + "\nКанал B: " + Pct(rig.B);
			playMeters.rectTransform.localScale = Vector3.one;
		}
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
			picture.anchorMin = Vector2.zero;
			picture.anchorMax = Vector2.one;
			stage.anchorMin = Vector2.zero;
			stage.anchorMax = Vector2.one;
			float num = safe.rect.width;
			if (num < 32f)
			{
				num = 1920f;
			}
			float num2 = (dockNorm = Mathf.Clamp(Mathf.Clamp(num * 0.155f, 280f, 340f) / num, 0.12f, 0.22f));
			bool flag = rig.RightHand;
			if (flag)
			{
				controls.anchorMin = new Vector2(1f - num2, 0f);
				controls.anchorMax = Vector2.one;
			}
			else
			{
				controls.anchorMin = Vector2.zero;
				controls.anchorMax = new Vector2(num2, 1f);
			}
			picture.offsetMin = Vector2.zero;
			picture.offsetMax = Vector2.zero;
			stage.offsetMin = Vector2.zero;
			stage.offsetMax = Vector2.zero;
			controls.offsetMin = Vector2.zero;
			controls.offsetMax = Vector2.zero;
			float b = 244f / Mathf.Max(num, 32f);
			float x = ((debugHud && !flag) ? (num2 + 0.012f) : 0.018f);
			float x2 = ((debugHud & flag) ? (1f - num2 - 0.012f) : (1f - Mathf.Max(0.02f, b)));
			RectTransform rectTransform = ((title != null) ? (title.transform.parent as RectTransform) : null);
			if (rectTransform != null)
			{
				rectTransform.anchorMin = new Vector2(x, 1f);
				rectTransform.anchorMax = new Vector2(x2, 1f);
				rectTransform.pivot = new Vector2(0.5f, 1f);
				rectTransform.anchoredPosition = new Vector2(0f, -8f);
				rectTransform.sizeDelta = new Vector2(0f, 128f);
				rectTransform.localScale = Vector3.one;
			}
			PlaceMessage();
			PlaceMeters();
			PlaceHudButtons(flag);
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
				y = Mathf.Clamp(preferredValues.y + 18f, 40f, 88f);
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
			meterPanel.sizeDelta = new Vector2(228f, 72f);
			meterPanel.localScale = Vector3.one;
		}
	}

	private void PlaceHudButtons(bool dockRight)
	{
		if (hudButtons != null)
		{
			RectTransform rectTransform = hudButtons;
			Vector2 anchorMin = (hudButtons.anchorMax = (dockRight ? new Vector2(1f, 0f) : Vector2.zero));
			rectTransform.anchorMin = anchorMin;
			hudButtons.pivot = (dockRight ? new Vector2(1f, 0f) : Vector2.zero);
			hudButtons.anchoredPosition = (dockRight ? new Vector2(-16f, 14f) : new Vector2(16f, 14f));
			hudButtons.sizeDelta = new Vector2(392f, 56f);
			hudButtons.localScale = Vector3.one;
		}
		if (!(debugMark == null))
		{
			RectTransform rectTransform2 = debugMark.rectTransform;
			Vector2 anchorMin = (rectTransform2.anchorMax = (dockRight ? new Vector2(1f, 0f) : Vector2.zero));
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.pivot = (dockRight ? new Vector2(1f, 0f) : Vector2.zero);
			rectTransform2.sizeDelta = new Vector2(64f, 28f);
			rectTransform2.anchoredPosition = (dockRight ? new Vector2(-416f, 28f) : new Vector2(416f, 28f));
			rectTransform2.localScale = Vector3.one;
		}
	}

	private void PaintHud()
	{
		bool flag = IsPlay(mode) && lesson != null && lesson.Mortal;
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
						lifePips[i].color = new Color(0.95f, 0.8f, 0.42f, 0.95f);
					}
					else
					{
						lifePips[i].color = new Color(0.42f, 0.24f, 0.12f, 0.35f);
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

	private void ToggleDebug()
	{
		SetDebugHud(!debugHud);
	}

	private void SetDebugHud(bool on)
	{
		debugHud = on;
		if (controls != null)
		{
			controls.gameObject.SetActive(IsPlay(mode) && debugHud);
		}
		if (debugMark == null)
		{
			return;
		}
		Button component = debugMark.GetComponent<Button>();
		if (!(component == null))
		{
			ColorBlock colors = component.colors;
			colors.normalColor = (on ? new Color(0.72f, 0.48f, 0.16f, 0.88f) : new Color(0.36f, 0.2f, 0.08f, 0.3f));
			colors.selectedColor = colors.highlightedColor;
			component.colors = colors;
			TMP_Text componentInChildren = component.GetComponentInChildren<TMP_Text>();
			if (componentInChildren != null)
			{
				componentInChildren.color = new Color(0.95f, 0.84f, 0.58f, on ? 1f : 0.55f);
			}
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
		bool flag3 = mode == Mode.Menu || mode == Mode.Settings || mode == Mode.Help || mode == Mode.Victory;
		bool flag4 = mode == Mode.Rope || mode == Mode.Jumps || mode == Mode.Vine;
		stageWorldLive = false;
		float num3 = (flag ? 0.504f : 0.588f);
		float x;
		float scale;
		float feet;
		if (flag2)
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
			scale = 0.48f * rect2.height;
			feet = rect2.yMin + 0.08f * rect2.height;
			float num6 = rect2.yMax - scale - rect2.height * 0.04f;
			if (feet > num6)
			{
				feet = num6;
			}
			x = rect2.xMin + 0.24f * rect2.width;
			if (!rig.RightHand)
			{
				float num7 = ((picture.rect.width > 8f) ? (num * scale * 0.68f / picture.rect.width) : 0.1f);
				float num8 = dockNorm + num7 * 0.55f;
				if (x < num8)
				{
					x = Mathf.Min(num8, rect2.xMin + 0.24f * rect2.width);
				}
			}
		}
		if ((Screen.width > Screen.height && !rig.RightHand) & flag4)
		{
			x = 1f - x;
		}
		if (stageWorldLive)
		{
			float num9 = stageWorld.width * 0.06f;
			x = Mathf.Clamp(x, stageWorld.xMin + num9, stageWorld.xMax - num9);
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
				int num16 = Mathf.Clamp(castReel.Index, 0, CastFits.Length - 1);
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
		float value = world.xMin + 0.8f * world.width;
		float num = world.width * 0.08f;
		value = Mathf.Clamp(value, world.xMin + num, world.xMax - num);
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
			num2 = height;
			num3 = height * num;
		}
		else
		{
			num3 = width;
			num2 = width / num;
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
			num5 = num3;
			num6 = num3 * aspect;
		}
		else
		{
			num6 = num4;
			num5 = num4 / aspect;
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
		if (castReel.Frames[0] == null || castReel.Frames[1] == null || castReel.Frames[2] == null)
		{
			castReel.Frames = new Sprite[3]
			{
				Biggest("mage_1"),
				Biggest("mage_2"),
				Biggest("mage_1")
			};
		}
		foeGuardReel = FrameReel.Load("foe_guard_", 7, 10f, loop: false);
		foeAtkReel = FrameReel.Load("foe_atk_", 4, 8f, loop: false);
		jumpReel = FrameReel.Load("jump_", 4, 5f, loop: false);
		fallReel = FrameReel.Load("fall_", 2, 5f, loop: true);
		sparkReel = FrameReel.Load("fire_", 4, 4f, loop: false);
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
		if (plate != null)
		{
			plate.color = PlateOf(name);
		}
		if (fitter != null)
		{
			fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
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
		fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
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

	private void TickLoop()
	{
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
			PoseAlchemy(paused ? 0f : dt);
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
					Sprite sprite = guardReel.Tick(paused ? 0f : dt);
					if (sprite != null)
					{
						PoseActor(sprite, aspect: true, cut: true);
					}
				}
				else if (flag && beatRest > 0f)
				{
					PoseActor(guardReel.Frames[guardReel.Frames.Length - 1], aspect: true, cut: true);
				}
				else
				{
					guardHeld = false;
					PoseKey("mage_1", aspect: true);
				}
			}
			else if (castHeld && castReel != null && castReel.Frames != null && castReel.Frames.Length != 0 && castReel.Frames[0] != null)
			{
				guardHeld = false;
				if (!castReel.Finished)
				{
					Sprite sprite2 = castReel.Tick(paused ? 0f : dt);
					if (sprite2 != null)
					{
						PoseActor(sprite2, aspect: true, cut: true);
					}
				}
				else
				{
					castHeld = false;
					PoseKey("mage_1", aspect: true);
				}
			}
			else
			{
				guardHeld = false;
				PoseKey("mage_1", aspect: true);
			}
			if (foeGuarding && foeGuardReel != null && foeGuardReel.Frames != null && foeGuardReel.Frames.Length != 0)
			{
				if (!foeGuardReel.Finished)
				{
					Sprite sprite3 = foeGuardReel.Tick(paused ? 0f : dt);
					if (sprite3 != null && foe != null)
					{
						foe.sprite = sprite3;
						foe.preserveAspect = true;
						foe.color = Color.white;
					}
				}
				else if (foeGuardHold > 0f)
				{
					if (!paused)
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
					Sprite sprite4 = foeAtkReel.Tick(paused ? 0f : dt);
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
			if (air == Air.Rise && jumpReel != null)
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
		if (!paused)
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
		fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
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
		Image image = UiKit.Image(stage, "Banner", new Color(0.16f, 0.08f, 0.04f, 0.72f));
		image.raycastTarget = false;
		title = UiKit.Label(image.transform, "Три двора", 28, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f), singleLine: true);
		StretchZone(title.rectTransform, 0.03f, 0.62f, 0.74f, 0.96f);
		title.rectTransform.localScale = Vector3.one;
		GameObject gameObject3 = new GameObject("Life", typeof(RectTransform));
		gameObject3.transform.SetParent(image.transform, worldPositionStays: false);
		RectTransform component2 = gameObject3.GetComponent<RectTransform>();
		anchorMin = (component2.anchorMax = new Vector2(1f, 1f));
		component2.anchorMin = anchorMin;
		component2.pivot = new Vector2(1f, 1f);
		component2.anchoredPosition = new Vector2(-14f, -12f);
		component2.sizeDelta = new Vector2(86f, 12f);
		component2.localScale = Vector3.one;
		lifePips = new Image[5];
		for (int i = 0; i < lifePips.Length; i++)
		{
			Image image2 = UiKit.Image(gameObject3.transform, "Pip", new Color(0.9f, 0.74f, 0.4f, 0f));
			RectTransform rectTransform2 = image2.rectTransform;
			anchorMin = (rectTransform2.anchorMax = new Vector2(0f, 0.5f));
			rectTransform2.anchorMin = anchorMin;
			rectTransform2.pivot = new Vector2(0f, 0.5f);
			rectTransform2.anchoredPosition = new Vector2((float)i * 17f, 0f);
			rectTransform2.sizeDelta = new Vector2(13f, 8f);
			rectTransform2.localScale = Vector3.one;
			lifePips[i] = image2;
		}
		Image image3 = UiKit.Image(image.transform, "Rule", new Color(0.9f, 0.74f, 0.4f, 0.28f));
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
		component3.color = new Color(0.12f, 0.06f, 0.03f, 0.78f);
		component3.raycastTarget = false;
		playMeters = UiKit.Label(gameObject4.transform, "Канал A: 0%\nКанал B: 0%", 20, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f));
		StretchZone(playMeters.rectTransform, 0f, 0f, 1f, 1f);
		playMeters.rectTransform.offsetMin = new Vector2(12f, 6f);
		playMeters.rectTransform.offsetMax = new Vector2(-22f, -6f);
		playMeters.rectTransform.localScale = Vector3.one;
		playMeters.overflowMode = TextOverflowModes.Overflow;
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
		rectTransform3.pivot = new Vector2(1f, 0.5f);
		rectTransform3.anchoredPosition = new Vector2(-8f, 0f);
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
		UiKit.Stretch(UiKit.Image(controls, "Ink", new Color(0.08f, 0.05f, 0.04f, 0.88f), raycast: true).rectTransform);
		RectTransform rectTransform4 = UiKit.Stretch(controls, "Bars");
		StretchZone(rectTransform4, 0f, 0.3f, 1f, 0.98f);
		HorizontalLayoutGroup horizontalLayoutGroup = rectTransform4.gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.spacing = 16f;
		horizontalLayoutGroup.padding = new RectOffset(16, 16, 12, 12);
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup.childControlWidth = true;
		horizontalLayoutGroup.childControlHeight = true;
		horizontalLayoutGroup.childForceExpandWidth = true;
		horizontalLayoutGroup.childForceExpandHeight = true;
		Bar bar = UiKit.VerticalBar(rectTransform4, "A", UiKit.Gold);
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
		StretchZone(channelReadout.rectTransform, 0.04f, 0.16f, 0.96f, 0.24f);
		status = UiKit.Label(controls, "", 16, TextAnchor.MiddleCenter, UiKit.Cream, singleLine: true);
		StretchZone(status.rectTransform, 0.04f, 0.08f, 0.96f, 0.15f);
		GameObject gameObject5 = new GameObject("HudButtons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
		gameObject5.transform.SetParent(stage, worldPositionStays: false);
		hudButtons = gameObject5.GetComponent<RectTransform>();
		hudButtons.localScale = Vector3.one;
		HorizontalLayoutGroup component5 = gameObject5.GetComponent<HorizontalLayoutGroup>();
		component5.spacing = 8f;
		component5.childAlignment = TextAnchor.MiddleCenter;
		component5.childControlWidth = true;
		component5.childControlHeight = true;
		component5.childForceExpandWidth = true;
		component5.childForceExpandHeight = true;
		Button button = UiKit.Button(hudButtons, "Пауза", TogglePause, 22, 56f);
		pauseLabel = button.GetComponentInChildren<TMP_Text>();
		Button button2 = UiKit.Button(hudButtons, "К дворам", () =>
		{
			Show(Mode.Map);
		}, 22, 56f);
		StyleMenuButton(button, primary: false);
		StyleMenuButton(button2, primary: false);
		QuietFrame(button.transform);
		QuietFrame(button2.transform);
		Button button3 = UiKit.Button(stage, "A B", ToggleDebug, 14, 28f);
		debugMark = button3.GetComponent<Image>();
		ColorBlock colors = button3.colors;
		colors.normalColor = new Color(0.36f, 0.2f, 0.08f, 0.3f);
		colors.highlightedColor = new Color(0.55f, 0.34f, 0.14f, 0.55f);
		colors.pressedColor = new Color(0.22f, 0.12f, 0.05f, 0.7f);
		colors.selectedColor = colors.highlightedColor;
		button3.colors = colors;
		TMP_Text componentInChildren = button3.GetComponentInChildren<TMP_Text>();
		if (componentInChildren != null)
		{
			componentInChildren.fontSize = 14f;
			componentInChildren.color = new Color(0.95f, 0.84f, 0.58f, 0.55f);
			componentInChildren.rectTransform.localScale = Vector3.one;
		}
		menuPage = Page("Menu");
		DressMenu(menuPage);
		Color color = new Color(0.95f, 0.84f, 0.58f, 1f);
		Color color2 = new Color(0.97f, 0.92f, 0.82f, 0.94f);
		PinMenuLine(UiKit.Label(menuPage.transform, "—  ·  —", 22, TextAnchor.MiddleCenter, color), 1);
		PinMenuLine(UiKit.Label(menuPage.transform, "Три тропы", 40, TextAnchor.MiddleCenter, color), 1);
		PinMenuLine(UiKit.Label(menuPage.transform, "Одна здоровая рука\nи два канала протеза", 22, TextAnchor.MiddleCenter, color2), 2);
		MenuRule(menuPage.transform);
		Button button4 = UiKit.Button(menuPage.transform, "Играть", PlayOrContinue, 26, 64f);
		playLabel = button4.GetComponentInChildren<TMP_Text>();
		Button button5 = UiKit.Button(menuPage.transform, "Выбор двора", () =>
		{
			Show(Mode.Map);
		}, 26, 50f);
		Button button6 = UiKit.Button(menuPage.transform, "Настройки", () =>
		{
			Show(Mode.Settings);
		}, 26, 50f);
		Button button7 = UiKit.Button(menuPage.transform, "Как управлять", () =>
		{
			Show(Mode.Help);
		}, 26, 50f);
		StyleMenuButton(button4, primary: true);
		StyleMenuButton(button5, primary: false);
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
		PinMenuLine(UiKit.Label(mapPage.transform, "Выбор двора", 40, TextAnchor.MiddleCenter, color), 1);
		MenuRule(mapPage.transform);
		Button button8 = UiKit.Button(mapPage.transform, "Алхимический зал", () =>
		{
			OpenBrief(1);
		}, 26, 64f);
		Button button9 = UiKit.Button(mapPage.transform, "Двор ловкости", () =>
		{
			OpenBrief(2);
		}, 26, 64f);
		agilityLock = button9.GetComponentInChildren<TMP_Text>();
		Button button10 = UiKit.Button(mapPage.transform, "Двор боя", () =>
		{
			OpenBrief(3);
		}, 26, 64f);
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
		HelpBody(content, "Канал A — сжатие, emg1.\nКанал B — раскрытие, emg2.");
		MenuRule(content);
		HelpHead(content, "Интенсивность");
		HelpBody(content, "Короткий импульс. Переступите порог и сразу отпустите. Долго держать нельзя.\nСреднее усилие. Держите ровно 40–60%. Вышли из полосы или упёрлись в максимум — провал.\nСильное усилие. Примерно 70–90%. Максимум ломает жест.");
		MenuRule(content);
		HelpHead(content, "Знаки");
		HelpBody(content, "A1, A2, A3, B1, B3.");
		MenuRule(content);
		HelpHead(content, "Как начать");
		HelpBody(content, "Сначала открыт алхимический зал. Зелье проходит все эти жесты и открывает два других двора.\nНа телефоне тяните ползунки. Рядом с игрой на компьютере EmgEmulator шлёт UDP на 127.0.0.1:5005.");
		Button button15 = UiKit.Button(helpPage.transform, "Назад", () =>
		{
			Show(Mode.Menu);
		}, 26, 64f);
		StyleMenuButton(button15, primary: false);
		QuietFrame(button15.transform);
		victoryPage = Page("Victory");
		victoryBody = UiKit.Label(victoryPage.transform, "", 26, TextAnchor.MiddleCenter, UiKit.Cream);
		victoryBody.GetComponent<LayoutElement>().minHeight = 88f;
		UiKit.Button(victoryPage.transform, "К дворам", () =>
		{
			Show(Mode.Map);
		});
		OrderBars();
		built = true;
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
		actorBlend = Mathf.MoveTowards(actorBlend, 1f, frameDt / 0.14f);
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
				Beats = new Beat[1] { Beat.Band(2f, "У стола помешивайте зелье. Держите сжатие A в полосе 40–60%.") }
			},
			new Lesson
			{
				Title = "Алхимия · влить",
				Backdrop = "alchemy_workshop",
				Fx = "sparks",
				Beats = new Beat[1] { Beat.Cue(channelB: false, strong: false, "Короткий плеск A в окне знака. Долго держать нельзя — прольёте.") }
			},
			new Lesson
			{
				Title = "Алхимия · пламя",
				Backdrop = "alchemy_workshop",
				Fx = "dust",
				Beats = new Beat[1] { Beat.Rise(3.2f, 1.6f, "Поднимите огонь плавно: A с 20% до 55%, затем держите 40–60%. Рывок гасит пламя.") }
			},
			new Lesson
			{
				Title = "Алхимия · капля",
				Backdrop = "alchemy_workshop",
				Fx = "fire",
				Beats = new Beat[1] { Beat.Cue(channelB: false, strong: false, "Капля в сосуд. Короткий импульс A1.") }
			},
			new Lesson
			{
				Title = "Алхимия · раскрыть",
				Backdrop = "alchemy_workshop",
				Fx = "frost",
				Beats = new Beat[1] { Beat.Cue(channelB: true, strong: true, "Раскройте ладонь сильно, B3, около 70–90%. Максимум проливает зелье.") }
			},
			new Lesson
			{
				Title = "Алхимия · рецепт",
				Backdrop = "alchemy_workshop",
				Fx = "spell_1",
				Beats = new Beat[4]
				{
					Beat.Cue(channelB: false, strong: false, "Рецепт. Короткий A1 — щепотка."),
					Beat.Cue(channelB: false, strong: true, "Рецепт. Сильнее, A3 — жар."),
					Beat.Cue(channelB: true, strong: false, "Рецепт. Раскрытие B1."),
					Beat.Cue(channelB: true, strong: true, "Рецепт. Сильное B3. Максимум — провал.")
				}
			},
			new Lesson
			{
				Title = "Алхимия · варка",
				Backdrop = "alchemy_workshop",
				Fx = "cloud",
				Beats = new Beat[4]
				{
					Beat.Cue(channelB: false, strong: false, "Варка. Короткий A1."),
					Beat.Cue(channelB: false, strong: true, "Варка. Сильнее, A3."),
					Beat.Band(2.5f, "Варка. Держите помешивание A2 две-три секунды."),
					Beat.Cue(channelB: false, strong: true, "Варка. Завершающий A3.")
				}
			}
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
