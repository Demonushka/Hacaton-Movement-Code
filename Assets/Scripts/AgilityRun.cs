using UnityEngine;
using UnityEngine.UI;

public sealed class AgilityRun
{
	private struct Pad
	{
		public float X;

		public float Y;

		public float W;

		public bool Goal;

		public bool Decor;

		public float Drift;
	}

	public bool Active;

	public bool JumpReady => Active && grounded && armed && !charging && !finished;

	public bool JumpClosed => Active && grounded && !armed && !finished;

	public bool JumpCharging => Active && charging;

	public float ScreenX;

	public float ScreenY;

	public bool Rising;

	public bool Falling;

	public float AirTime;

	public int Pose;

	public float PoseU;

	public string Hint = "";

	public int Level;

	public string Title = "Первые шаги";

	public bool Cleared;

	private Pad[] pads = Course(0);

	private readonly Pad[] far =
	{
		new Pad { X = 1.2f, Y = 3.6f, W = 2.2f, Decor = true, Drift = 0.14f },
		new Pad { X = 12f, Y = 4f, W = 2.4f, Decor = true, Drift = 0.14f },
		new Pad { X = 24f, Y = 3.7f, W = 2.2f, Decor = true, Drift = 0.14f },
		new Pad { X = 8f, Y = 2.6f, W = 1.7f, Decor = true, Drift = 0.36f },
		new Pad { X = 19f, Y = 2.8f, W = 1.8f, Decor = true, Drift = 0.36f },
		new Pad { X = 31f, Y = 2.5f, W = 1.7f, Decor = true, Drift = 0.36f }
	};

	private RectTransform root;

	private Image[] stones;

	private Image[] haze;

	private float threshold = 0.4f;

	private float rest = 0.12f;

	private float smooth = 8f;

	private float vyMin = 6.8f;

	private float vyMax = 12.2f;

	private float vxMin = 3.4f;

	private float vxMax = 8.4f;

	private float gravity = 18f;

	private float x;

	private float y;

	private float vx;

	private float vy;

	private float signal;

	private float peak;

	private float charge;

	private float camX;

	public float CameraX => camX;

	private float camY;

	private float power;

	private bool armed;

	private bool charging;

	private bool grounded;

	private bool finished;

	private bool fell;

	private bool snap;

	private int pad;

	private int leftPad;

	private float launchedVy;

	private float fallClock;

	private bool guide;

	private bool edgeMiss;

	private float missHold;

	private string missNote = "";

	private Image[] arc;

	private Image[] lips;

	public bool ConsumeSnap()
	{
		bool flag = snap;
		snap = false;
		return flag;
	}

	public void Tune(float threshold, float rest, float smooth, float vyMin, float vyMax, float vxMin, float vxMax, float gravity)
	{
		this.threshold = Mathf.Clamp(threshold, 0.05f, 0.95f);
		this.rest = Mathf.Clamp(rest, 0f, this.threshold);
		this.smooth = Mathf.Max(0.1f, smooth);
		this.vyMin = Mathf.Max(0.5f, vyMin);
		this.vyMax = Mathf.Max(this.vyMin, vyMax);
		this.vxMin = Mathf.Max(0.2f, vxMin);
		this.vxMax = Mathf.Max(this.vxMin, vxMax);
		this.gravity = Mathf.Max(1f, gravity);
	}

	public void Begin(Transform picture, int level)
	{
		Level = Mathf.Clamp(level, 0, 9);
		pads = Course(Level);
		Title = CourseName(Level);
		Cleared = false;
		if (root == null)
		{
			Build(picture);
		}
		root.gameObject.SetActive(true);
		root.SetAsFirstSibling();
		Active = true;
		finished = false;
		charging = false;
		armed = false;
		grounded = true;
		Rising = false;
		Falling = false;
		AirTime = 0f;
		vx = 0f;
		vy = 0f;
		power = 0f;
		signal = 0f;
		peak = 0f;
		charge = 0f;
		pad = 0;
		leftPad = 0;
		fell = false;
		Pose = 0;
		PoseU = 0f;
		x = pads[0].X + 1.55f;
		y = pads[0].Y;
		camX = pads[0].X - 0.35f;
		camY = 0f;
		Hint = WaitText();
	}

	public void SetGuide(bool enabled)
	{
		guide = enabled;
		if (!enabled)
		{
			HideMarks(arc);
			HideMarks(lips);
		}
	}

	public void Hide()
	{
		Active = false;
		if (root != null)
		{
			root.gameObject.SetActive(false);
		}
	}

	public void Tick(float dt, float channel)
	{
		if (!Active)
		{
			return;
		}
		dt = Mathf.Clamp(dt, 0f, 0.05f);
		float blend = 1f - Mathf.Exp((0f - dt) * smooth);
		signal = Mathf.Lerp(signal, Mathf.Clamp01(channel), blend);
		if (finished)
		{
			grounded = true;
			Rising = false;
			Falling = false;
			fell = false;
			vy = 0f;
			vx = 0f;
			Pose = 0;
			PoseU = 0f;
			Hint = "Уровень пройден";
			return;
		}
		if (grounded)
		{
			Rising = false;
			Falling = false;
			fell = false;
			AirTime = 0f;
			vx = 0f;
			vy = 0f;
			Pose = 0;
			PoseU = 0f;
			if (missHold > 0f)
			{
				missHold -= dt;
			}
			if (!armed)
			{
				Hint = "Прыжок закрыт: канал ещё " + Percent(signal) + ". Отпустите ниже " + Percent(rest) + ". Пока сжатие держится, новый прыжок не начнётся.";
				if (signal <= rest)
				{
					armed = true;
				}
			}
			else if (!charging)
			{
				Hint = "Можно прыгать. Сожмите от " + Percent(threshold) + ". Сильнее — дальше и выше.";
				if (signal >= threshold)
				{
					charging = true;
					peak = signal;
					charge = 0f;
				}
			}
			else
			{
				charge += dt;
				if (signal > peak)
				{
					peak = signal;
				}
				float left = Mathf.Max(0f, 0.5f - charge);
				Hint = "Сила " + Percent(peak) + ", прыжок " + ReachWord(peak) + ". Отпустите канал. Если держать, прыжок сам через " + left.ToString("0.0") + " с.";
				bool released = signal <= peak - 0.07f || signal < threshold;
				bool held = charge >= 0.5f;
				if (released || held)
				{
					Launch(peak);
				}
			}
			if (missHold > 0f && missNote.Length > 0)
			{
				Hint = missNote + "\n" + Hint;
			}
			return;
		}
		float previous = y;
		vy -= gravity * dt;
		x += vx * dt;
		y += vy * dt;
		AirTime += dt;
		if (BelowPlatform())
		{
			if (!fell)
			{
				fell = true;
				fallClock = 0f;
			}
			fallClock += dt;
			Rising = false;
			Falling = true;
			Pose = 2;
			int fallFrame = Mathf.Min(5, Mathf.FloorToInt(fallClock * 10f));
			PoseU = (fallFrame + 0.5f) / 6f;
		}
		else
		{
			fell = false;
			Rising = vy >= 0f;
			Falling = false;
			Pose = 1;
			PoseU = JumpPoseU();
		}
		Hint = "Прыжок " + Percent(power) + ", " + ReachWord(power) + ". Следующий — после приземления.";
		if (vy < 0f)
		{
			NoteEdge(previous);
		}
		if (vy < 0f && TryLand(previous))
		{
			return;
		}
		if (y < -3.5f)
		{
			x = pads[0].X + 1.55f;
			y = pads[0].Y;
			vx = 0f;
			vy = 0f;
			grounded = true;
			charging = false;
			armed = false;
			Rising = false;
			Falling = false;
			fell = false;
			AirTime = 0f;
			Pose = 0;
			pad = 0;
			leftPad = 0;
			snap = true;
			missNote = ExplainMiss();
			missHold = 2.8f;
			Hint = missNote;
		}
	}

	public void Layout(RectTransform picture)
	{
		if (!Active || picture == null || root == null)
		{
			return;
		}
		float width = picture.rect.width;
		float height = picture.rect.height;
		if (width < 8f || height < 8f)
		{
			return;
		}
		float viewW = 16f;
		float viewH = viewW * height / width;
		float lead = (vx > 0.2f) ? 0.22f : 0.28f;
		float levelStart = pads[0].X - 0.35f;
		float levelEnd = pads[pads.Length - 1].X + pads[pads.Length - 1].W + 0.6f;
		float maxCam = Mathf.Max(levelStart, levelEnd - viewW);
		float targetX = Mathf.Clamp(x - lead * viewW, levelStart, maxCam);
		float follow = 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * 4f);
		camX = Mathf.Lerp(camX, targetX, follow);
		camY = 0f;
		ScreenX = (x - camX) / viewW;
		ScreenY = 0.16f + (y - camY) / viewH;
		PlaceRow(stones, pads, 1f, viewW, viewH, 1.15f);
		PlaceRow(haze, far, 1f, viewW, viewH, 0.9f);
		PlaceGuide(viewW, viewH);
	}

	private void Launch(float sample)
	{
		float span = Mathf.Max(0.05f, 1f - threshold);
		float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sample - threshold) / span));
		power = Mathf.Lerp(threshold, 1f, amount);
		vy = Mathf.Lerp(vyMin, vyMax, amount);
		vx = Mathf.Lerp(vxMin, vxMax, amount);
		launchedVy = vy;
		grounded = false;
		charging = false;
		armed = false;
		fell = false;
		edgeMiss = false;
		leftPad = pad;
		Rising = true;
		Falling = false;
		AirTime = 0f;
		fallClock = 0f;
		Pose = 1;
		PoseU = 0f;
	}

	private float JumpPoseU()
	{
		int takeoff = Mathf.Clamp(leftPad, 0, pads.Length - 1);
		float rise = y - pads[takeoff].Y;
		float apex = (launchedVy * launchedVy) / (2f * gravity);
		float pushHeight = Mathf.Max(0.25f, apex * 0.22f);
		if (vy >= 0f && rise < pushHeight)
		{
			return 1.5f / 8f;
		}
		if (vy < 0f && CloseToPad())
		{
			return 7.5f / 8f;
		}
		return 2.5f / 8f;
	}

	private bool CloseToPad()
	{
		float nearest = float.MaxValue;
		for (int i = 0; i < pads.Length; i++)
		{
			Pad item = pads[i];
			if (x < item.X + 0.2f || x > item.X + item.W - 0.2f)
			{
				continue;
			}
			float gap = y - item.Y;
			if (gap >= -0.05f && gap < nearest)
			{
				nearest = gap;
			}
		}
		return nearest < 0.85f;
	}

	private bool BelowPlatform()
	{
		float floor = pads[0].Y;
		for (int i = 1; i < pads.Length; i++)
		{
			if (pads[i].Y < floor)
			{
				floor = pads[i].Y;
			}
		}
		return y < floor - 0.05f;
	}

	private bool TryLand(float previous)
	{
		int found = -1;
		for (int i = 0; i < pads.Length; i++)
		{
			if (i == leftPad && x < pads[i].X + pads[i].W - 0.05f)
			{
				continue;
			}
			Pad item = pads[i];
			if (previous >= item.Y - 0.05f && y <= item.Y + 0.02f && x >= item.X + 0.28f && x <= item.X + item.W - 0.28f)
			{
				found = i;
			}
		}
		if (found < 0)
		{
			return false;
		}
		Pad landed = pads[found];
		y = landed.Y;
		x = Mathf.Clamp(x, landed.X + 0.32f, landed.X + landed.W - 0.32f);
		vx = 0f;
		vy = 0f;
		grounded = true;
		charging = false;
		armed = false;
		Rising = false;
		Falling = false;
		fell = false;
		AirTime = 0f;
		Pose = 0;
		PoseU = 0f;
		pad = found;
		if (found == pads.Length - 1 && landed.Goal)
		{
			finished = true;
			Cleared = true;
			Hint = "Уровень пройден";
		}
		return true;
	}

	private void PlaceRow(Image[] images, Pad[] row, float driftScale, float viewW, float viewH, float depth)
	{
		if (images == null)
		{
			return;
		}
		for (int i = 0; i < images.Length; i++)
		{
			if (i >= row.Length)
			{
				images[i].enabled = false;
				continue;
			}
			images[i].enabled = true;
			Pad pad = row[i];
			float drift = pad.Decor ? pad.Drift : driftScale;
			float left = (pad.X - camX * drift) / viewW;
			float right = (pad.X + pad.W - camX * drift) / viewW;
			const float grass = 0.325f;
			float top = 0.16f + (pad.Y - camY * drift) / viewH + grass * depth / viewH;
			float bottom = top - depth / viewH;
			RectTransform rect = images[i].rectTransform;
			rect.anchorMin = new Vector2(left, bottom);
			rect.anchorMax = new Vector2(right, top);
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			rect.localScale = Vector3.one;
		}
	}

	private void Build(Transform picture)
	{
		GameObject host = new GameObject("Agility World", typeof(RectTransform));
		host.transform.SetParent(picture, false);
		root = host.GetComponent<RectTransform>();
		root.anchorMin = Vector2.zero;
		root.anchorMax = Vector2.one;
		root.offsetMin = Vector2.zero;
		root.offsetMax = Vector2.zero;
		Sprite sprite = Biggest("platform");
		stones = Make(root, 12, sprite, "Island", 1f);
		haze = Make(root, far.Length, sprite, "Far", 0.72f);
		arc = Make(root, 8, null, "Arc", 0.85f);
		lips = Make(root, 8, null, "Lip", 0.9f);
		HideMarks(arc);
		HideMarks(lips);
	}

	private static Image[] Make(RectTransform parent, int count, Sprite sprite, string name, float alpha)
	{
		Image[] images = new Image[count];
		for (int i = 0; i < count; i++)
		{
			GameObject stone = new GameObject(name, typeof(RectTransform), typeof(Image));
			stone.transform.SetParent(parent, false);
			Image image = stone.GetComponent<Image>();
			image.raycastTarget = false;
			image.preserveAspect = false;
			image.sprite = sprite;
			image.color = sprite != null ? new Color(1f, 1f, 1f, alpha) : new Color(0.45f, 0.38f, 0.24f, alpha);
			images[i] = image;
		}
		return images;
	}

	private static Sprite Biggest(string key)
	{
		Sprite[] all = Resources.LoadAll<Sprite>("Art/" + key);
		Sprite best = null;
		float area = 0f;
		if (all != null)
		{
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] == null)
				{
					continue;
				}
				float size = all[i].rect.width * all[i].rect.height;
				if (size > area)
				{
					area = size;
					best = all[i];
				}
			}
		}
		if (best == null)
		{
			best = Resources.Load<Sprite>("Art/" + key);
		}
		return best;
	}

	private string WaitText()
	{
		return "Канал A: сожмите от " + Percent(threshold) + " и отпустите. Сильнее — дальше прыжок.";
	}

	public static string CourseName(int level)
	{
		switch (Mathf.Clamp(level, 0, 9))
		{
		case 0: return "Первые шаги";
		case 1: return "Уверенное приземление";
		case 2: return "Контроль силы";
		case 3: return "Точность";
		case 4: return "Дальние дистанции";
		case 5: return "Смена высоты";
		case 6: return "Сложный маршрут";
		case 7: return "Выносливость";
		case 8: return "Мастерство";
		default: return "Экзамен на ловкость";
		}
	}

	public static string CourseNote(int level)
	{
		switch (Mathf.Clamp(level, 0, 9))
		{
		case 0: return "Широкие острова и короткие прыжки.";
		case 1: return "Острова разной ширины и увеличенные промежутки.";
		case 2: return "Чередование коротких и средних прыжков.";
		case 3: return "Узкие площадки и точные приземления.";
		case 4: return "Чередование дальних и коротких прыжков.";
		case 5: return "Острова на разных уровнях высоты.";
		case 6: return "Узкие острова, разные дистанции и высота.";
		case 7: return "Длинный маршрут с чередованием коротких и дальних прыжков.";
		case 8: return "Мало широких площадок. Важен точный расчёт силы.";
		default: return "Маршрут с прыжками разной дальности и высоты.";
		}
	}

	private static Pad P(float x, float y, float w, bool goal)
	{
		return new Pad { X = x, Y = y, W = w, Goal = goal };
	}

	private static Pad[] Course(int level)
	{
		switch (Mathf.Clamp(level, 0, 9))
		{
		case 0:
			return new Pad[5] { P(0f, 0f, 3.2f, false), P(3.75f, 0f, 3.1f, false), P(7.4f, 0f, 3.1f, false), P(11.05f, 0f, 3.1f, false), P(14.7f, 0f, 3.1f, true) };
		case 1:
			return new Pad[6] { P(0f, 0f, 3.2f, false), P(3.84f, 0f, 3.1f, false), P(7.49f, 0f, 3.1f, false), P(11.14f, 0f, 3.1f, false), P(14.79f, 0f, 3.1f, false), P(18.44f, 0f, 3.1f, true) };
		case 2:
			return new Pad[7] { P(0f, 0f, 3.2f, false), P(3.84f, 0f, 2.6f, false), P(8.26f, 0f, 2.6f, false), P(11.41f, 0f, 2.6f, false), P(15.71f, 0f, 2.6f, false), P(18.86f, 0f, 2.6f, false), P(23.17f, 0f, 2.6f, true) };
		case 3:
			return new Pad[7] { P(0f, 0f, 2.6f, false), P(4.08f, 0f, 2.6f, false), P(8.5f, 0f, 2.6f, false), P(11.78f, 0f, 2.6f, false), P(16.19f, 0f, 2.6f, false), P(19.47f, 0f, 2.6f, false), P(23.89f, 0f, 2.6f, true) };
		case 4:
			return new Pad[8] { P(0f, 0f, 2.6f, false), P(4.08f, 0f, 2.6f, false), P(8.5f, 0f, 2.6f, false), P(14.26f, 0f, 2.6f, false), P(18.67f, 0f, 2.6f, false), P(21.95f, 0f, 2.6f, false), P(27.72f, 0f, 2.6f, false), P(31f, 0f, 2.6f, true) };
		case 5:
			return new Pad[8] { P(0f, 0f, 2.6f, false), P(4f, 0.06f, 2.25f, false), P(8.75f, 0f, 2.25f, false), P(14.4f, 0.06f, 2.25f, false), P(19.14f, 0f, 2.25f, false), P(22.34f, 0.06f, 2.25f, false), P(27.09f, 0f, 2.25f, false), P(30.29f, 0.06f, 2.25f, true) };
		case 6:
			return new Pad[9] { P(0f, 0f, 2.6f, false), P(4f, 0.12f, 2.25f, false), P(9.1f, 0f, 2.25f, false), P(14.75f, 0.12f, 2.25f, false), P(19.84f, 0f, 2.25f, false), P(23.04f, 0.12f, 2.25f, false), P(28.14f, 0f, 2.25f, false), P(31.34f, 0.12f, 2.25f, false), P(36.43f, 0f, 2.25f, true) };
		case 7:
			return new Pad[10] { P(0f, 0f, 2.6f, false), P(3.92f, 0.18f, 2.25f, false), P(9.27f, 0f, 2.25f, false), P(16.42f, 0.18f, 2.25f, false), P(21.77f, 0f, 2.25f, false), P(24.89f, 0.18f, 2.25f, false), P(32.3f, 0f, 2.25f, false), P(35.42f, 0.18f, 2.25f, false), P(40.77f, 0f, 2.25f, false), P(47.92f, 0.18f, 2.25f, true) };
		case 8:
			return new Pad[11] { P(0f, 0f, 2.6f, false), P(3.92f, 0.24f, 2.05f, false), P(9.53f, 0f, 2.05f, false), P(16.68f, 0.24f, 2.05f, false), P(22.29f, 0f, 2.05f, false), P(25.41f, 0.24f, 2.05f, false), P(32.82f, 0f, 2.05f, false), P(35.94f, 0.24f, 2.05f, false), P(41.55f, 0f, 2.05f, false), P(48.7f, 0.24f, 2.05f, false), P(54.31f, 0f, 2.05f, true) };
		default:
			return new Pad[12] { P(0f, 0f, 2.6f, false), P(3.92f, 0.3f, 2.05f, false), P(9.8f, 0f, 2.05f, false), P(16.82f, 0.3f, 2.05f, false), P(25.22f, 0f, 2.05f, false), P(28.34f, 0.3f, 2.05f, false), P(35.75f, 0f, 2.05f, false), P(38.87f, 0.3f, 2.05f, false), P(47.27f, 0f, 2.05f, false), P(54.29f, 0.3f, 2.05f, false), P(60.16f, 0f, 2.05f, false), P(63.28f, 0.3f, 2.05f, true) };
		}
	}

	private void NoteEdge(float previous)
	{
		for (int i = 0; i < pads.Length; i++)
		{
			if (i == leftPad)
			{
				continue;
			}
			Pad item = pads[i];
			bool outer = x >= item.X && x <= item.X + item.W;
			bool inner = x >= item.X + 0.28f && x <= item.X + item.W - 0.28f;
			bool crossed = previous >= item.Y - 0.05f && y <= item.Y + 0.02f;
			if (crossed && outer && !inner)
			{
				edgeMiss = true;
			}
		}
	}

	private string ExplainMiss()
	{
		if (edgeMiss)
		{
			return "Посадка за краем безопасной зоны.";
		}
		int next = leftPad + 1;
		if (next >= 0 && next < pads.Length && x < pads[next].X + 0.28f)
		{
			return "Не долетели: силы прыжка не хватило.";
		}
		return "Остров не взят: прыжок прошёл мимо.";
	}

	private string ReachWord(float sample)
	{
		float span = Mathf.Max(0.05f, 1f - threshold);
		float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sample - threshold) / span));
		if (amount < 0.34f)
		{
			return "короткий";
		}
		if (amount < 0.67f)
		{
			return "средний";
		}
		return "дальний";
	}

	private void PlaceGuide(float viewW, float viewH)
	{
		if (arc == null || lips == null)
		{
			return;
		}
		if (!guide)
		{
			HideMarks(arc);
			HideMarks(lips);
			return;
		}
		float sample = charging ? peak : power;
		float span = Mathf.Max(0.05f, 1f - threshold);
		float amount = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Max(sample, threshold) - threshold) / span));
		float previewVy = grounded ? Mathf.Lerp(vyMin, vyMax, amount) : vy;
		float previewVx = grounded ? Mathf.Lerp(vxMin, vxMax, amount) : vx;
		if (!grounded && !charging)
		{
			previewVy = vy;
			previewVx = vx;
		}
		for (int i = 0; i < arc.Length; i++)
		{
			float t = 0.08f * (i + 1);
			float px = x + previewVx * t;
			float py = y + previewVy * t - 0.5f * gravity * t * t;
			Mark(arc[i], px, py, viewW, viewH, 0.012f, 0.02f, new Color(0.95f, 0.84f, 0.5f, 0.75f));
		}
		int shown = 0;
		int start = 0;
		for (int n = 0; n < pads.Length; n++)
		{
			if (pads[n].X + pads[n].W >= x - 0.2f)
			{
				start = n;
				break;
			}
		}
		for (int j = start; j < pads.Length && shown + 1 < lips.Length; j++)
		{
			Pad pad = pads[j];
			Mark(lips[shown], pad.X + 0.28f, pad.Y, viewW, viewH, 0.008f, 0.045f, new Color(0.95f, 0.82f, 0.4f, 0.9f));
			Mark(lips[shown + 1], pad.X + pad.W - 0.28f, pad.Y, viewW, viewH, 0.008f, 0.045f, new Color(0.95f, 0.82f, 0.4f, 0.9f));
			shown += 2;
		}
		for (int k = shown; k < lips.Length; k++)
		{
			lips[k].enabled = false;
		}
	}

	private void Mark(Image image, float worldX, float worldY, float viewW, float viewH, float w, float h, Color color)
	{
		if (image == null)
		{
			return;
		}
		float sx = (worldX - camX) / viewW;
		float sy = 0.16f + (worldY - camY) / viewH;
		image.enabled = sx > -0.05f && sx < 1.05f;
		image.color = color;
		RectTransform rect = image.rectTransform;
		rect.anchorMin = new Vector2(sx - w * 0.5f, sy);
		rect.anchorMax = new Vector2(sx + w * 0.5f, sy + h);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}

	private static void HideMarks(Image[] images)
	{
		if (images == null)
		{
			return;
		}
		for (int i = 0; i < images.Length; i++)
		{
			if (images[i] != null)
			{
				images[i].enabled = false;
			}
		}
	}

	private static string Percent(float value)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
	}
}
