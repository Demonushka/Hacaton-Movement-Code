using UnityEngine;

public struct AlchemyActState
{
	public int Id;

	public int Phase;

	public float Hold;

	public float Press;

	public bool Armed;
}

public static class AlchemyActs
{
	public static bool Tick(int id, ref AlchemyActState state, float channelA, float channelB, float dt, out string note, out float progress)
	{
		note = "";
		progress = 0f;
		if (id < 1 || id > 10)
		{
			return false;
		}
		if (state.Id != id)
		{
			state = default(AlchemyActState);
			state.Id = id;
		}
		dt = Mathf.Max(0f, dt);
		switch (id)
		{
		case 1:
			return Hold(ref state, channelA, 2f, dt, out note, out progress);
		case 2:
			return Hold(ref state, channelB, 1f, dt, out note, out progress);
		case 3:
			return Strong(ref state, channelA, 0.2f, dt, out note, out progress);
		case 4:
			return Hold(ref state, channelB, 2f, dt, out note, out progress);
		case 5:
			return Pulse(ref state, channelA, dt, out note, out progress);
		case 6:
			return HoldThen(ref state, channelA, channelB, 1f, dt, out note, out progress);
		case 7:
			return PulseThen(ref state, channelA, channelB, dt, out note, out progress);
		case 8:
			return Hold(ref state, channelB, 3f, dt, out note, out progress);
		case 9:
			return Strong(ref state, channelB, 0.2f, dt, out note, out progress);
		default:
			return StrongChain(ref state, channelA, channelB, dt, out note, out progress);
		}
	}

	private static bool Hold(ref AlchemyActState state, float value, float need, float dt, out string note, out float progress)
	{
		note = "";
		if (value >= 0.4f)
		{
			state.Hold += dt;
		}
		else if (value < 0.25f)
		{
			state.Hold = 0f;
		}
		progress = Mathf.Clamp01(state.Hold / need);
		return state.Hold >= need;
	}

	private static bool Strong(ref AlchemyActState state, float value, float need, float dt, out string note, out float progress)
	{
		note = "";
		if (value >= 0.8f)
		{
			state.Hold += dt;
		}
		else
		{
			state.Hold = 0f;
		}
		progress = Mathf.Clamp01(state.Hold / need);
		return state.Hold >= need;
	}

	private static bool Pulse(ref AlchemyActState state, float value, float dt, out string note, out float progress)
	{
		note = "";
		progress = 0f;
		if (!state.Armed)
		{
			if (value >= 0.35f)
			{
				state.Armed = true;
				state.Press = 0f;
			}
			return false;
		}
		state.Press += dt;
		progress = Mathf.Clamp01(state.Press / 0.5f);
		if (value < 0.22f)
		{
			bool flag = state.Press >= 0.2f && state.Press <= 0.5f;
			state.Armed = false;
			state.Press = 0f;
			if (!flag)
			{
				note = "Короткое сжатие не попало в нужное окно. Сверьтесь с книгой.";
			}
			return flag;
		}
		if (state.Press > 0.5f)
		{
			state.Armed = false;
			state.Press = 0f;
			note = "Сжатие слишком долгое. Сверьтесь с книгой.";
		}
		return false;
	}

	private static bool HoldThen(ref AlchemyActState state, float first, float second, float need, float dt, out string note, out float progress)
	{
		float num = ((state.Phase == 0) ? first : second);
		bool flag = Hold(ref state, num, need, dt, out note, out progress);
		progress = ((state.Phase == 0) ? (progress * 0.5f) : (0.5f + progress * 0.5f));
		if (!flag)
		{
			return false;
		}
		if (state.Phase == 0)
		{
			state.Phase = 1;
			state.Hold = 0f;
			return false;
		}
		return true;
	}

	private static bool PulseThen(ref AlchemyActState state, float first, float second, float dt, out string note, out float progress)
	{
		float num = ((state.Phase == 0) ? first : second);
		bool flag = Pulse(ref state, num, dt, out note, out progress);
		progress = ((state.Phase == 0) ? (progress * 0.5f) : (0.5f + progress * 0.5f));
		if (!flag)
		{
			return false;
		}
		if (state.Phase == 0)
		{
			state.Phase = 1;
			state.Armed = false;
			state.Press = 0f;
			return false;
		}
		return true;
	}

	public struct ListenState
	{
		public float HoldA;

		public float StrongA;

		public float ArmA;

		public float PeakA;

		public float HoldB;

		public float StrongB;

		public float ArmB;

		public float PeakB;

		public bool HotA;

		public bool HotB;

		public int Wait;

		public float Gap;

		public float Pair;

		public float PairSlip;

		public int PairBand;

		public bool Swallow;
	}

	public static int Listen(ref ListenState state, float channelA, float channelB, float dt)
	{
		dt = Mathf.Max(0f, dt);
		if (state.Swallow)
		{
			Stroke(ref state.HotA, ref state.HoldA, ref state.StrongA, ref state.ArmA, ref state.PeakA, channelA, dt, true, ref state);
			Stroke(ref state.HotB, ref state.HoldB, ref state.StrongB, ref state.ArmB, ref state.PeakB, channelB, dt, false, ref state);
			if (channelA < 0.22f && channelB < 0.22f && !state.HotA && !state.HotB)
			{
				state.Swallow = false;
			}
			return 0;
		}
		int fromA = Stroke(ref state.HotA, ref state.HoldA, ref state.StrongA, ref state.ArmA, ref state.PeakA, channelA, dt, true, ref state);
		int fromB = Stroke(ref state.HotB, ref state.HoldB, ref state.StrongB, ref state.ArmB, ref state.PeakB, channelB, dt, false, ref state);
		int pair = Pair(ref state, channelA, channelB, dt);
		if (pair > 0)
		{
			state.Swallow = true;
			state.Wait = 0;
			state.Gap = 0f;
			return pair;
		}
		if (fromA > 0)
		{
			return fromA;
		}
		if (fromB > 0)
		{
			return fromB;
		}
		if (!state.HotA && !state.HotB && state.Wait != 0)
		{
			state.Gap += dt;
			if (state.Gap > 1.1f)
			{
				state.Wait = 0;
				state.Gap = 0f;
			}
		}
		return 0;
	}

	private static int Pair(ref ListenState state, float channelA, float channelB, float dt)
	{
		int band = MatchBand(channelA, channelB, state.PairBand);
		if (band == 0)
		{
			state.PairSlip += dt;
			if (state.PairSlip > 0.3f)
			{
				state.Pair = 0f;
				state.PairBand = 0;
			}
			return 0;
		}
		if (band != state.PairBand)
		{
			state.PairBand = band;
			state.Pair = 0f;
		}
		state.PairSlip = 0f;
		state.Pair += dt;
		if (state.Pair < 1f)
		{
			return 0;
		}
		state.Pair = 0f;
		state.PairBand = 0;
		return BandId(band);
	}

	private static int MatchBand(float channelA, float channelB, int current)
	{
		if (Inside(channelA, channelB, 0.3f, 0.48f, current == 1))
		{
			return 1;
		}
		if (Inside(channelA, channelB, 0.5f, 0.68f, current == 2))
		{
			return 2;
		}
		if (Inside(channelA, channelB, 0.7f, 0.88f, current == 3))
		{
			return 3;
		}
		if (Inside(channelA, channelB, 0.9f, 1f, current == 4))
		{
			return 4;
		}
		return 0;
	}

	private static bool Inside(float channelA, float channelB, float min, float max, bool widen)
	{
		float pad = (widen ? 0.03f : 0f);
		min -= pad;
		max += pad;
		return channelA >= min && channelA <= max && channelB >= min && channelB <= max;
	}

	private static int BandId(int band)
	{
		switch (band)
		{
		case 1:
			return 5;
		case 2:
			return 6;
		case 3:
			return 7;
		default:
			return 10;
		}
	}

	private static int Stroke(ref bool hot, ref float hold, ref float strong, ref float arm, ref float peak, float value, float dt, bool channelA, ref ListenState state)
	{
		if (value >= 0.35f)
		{
			if (!hot)
			{
				hot = true;
				hold = 0f;
				strong = 0f;
				arm = 0f;
				peak = 0f;
			}
			arm += dt;
			peak = Mathf.Max(peak, value);
			if (value >= 0.4f)
			{
				hold += dt;
			}
			if (value >= 0.8f)
			{
				strong += dt;
			}
			state.Gap = 0f;
			return 0;
		}
		if (!hot || value >= 0.22f)
		{
			return 0;
		}
		hot = false;
		int num = (channelA ? ReleaseA(hold, strong, arm, peak, ref state) : ReleaseB(hold, strong, arm, peak, ref state));
		hold = 0f;
		strong = 0f;
		arm = 0f;
		peak = 0f;
		return num;
	}

	private static int ReleaseA(float hold, float strong, float arm, float peak, ref ListenState state)
	{
		if (strong >= 0.2f && peak >= 0.8f)
		{
			state.Wait = 0;
			return 3;
		}
		if (hold >= 2f && peak < 0.8f)
		{
			state.Wait = 0;
			return 1;
		}
		state.Wait = 0;
		return 0;
	}

	private static int ReleaseB(float hold, float strong, float arm, float peak, ref ListenState state)
	{
		if (strong >= 0.2f && peak >= 0.8f)
		{
			state.Wait = 0;
			return 9;
		}
		if (hold >= 2.85f && peak < 0.8f)
		{
			state.Wait = 0;
			return 8;
		}
		if (hold >= 1.85f && peak < 0.8f)
		{
			state.Wait = 0;
			return 4;
		}
		if (hold >= 0.85f && peak < 0.8f)
		{
			state.Wait = 0;
			return 2;
		}
		state.Wait = 0;
		return 0;
	}

	public static string Describe(ListenState state, float channelA, float channelB)
	{
		if (state.PairBand != 0)
		{
			float left = Mathf.Max(0f, 1f - state.Pair);
			return "Оба канала вместе, " + BandWord(state.PairBand) + ". Ещё " + Sec(left) + " с — " + BandName(state.PairBand) + ".";
		}
		if (state.HotA)
		{
			return HotLine(channelA: true, state.HoldA, state.StrongA, state.ArmA, state.PeakA, channelA);
		}
		if (state.HotB)
		{
			return HotLine(channelA: false, state.HoldB, state.StrongB, state.ArmB, state.PeakB, channelB);
		}
		return "Покой. Жест начнётся от 35% и засчитается, когда канал опустится ниже 22%.";
	}

	private static string HotLine(bool channelA, float hold, float strong, float arm, float peak, float value)
	{
		string name = channelA ? "A, сжатие" : "B, раскрытие";
		if (peak >= 0.8f)
		{
			string ready = strong >= 0.2f ? " Уже можно отпустить ниже 22%." : " До нужной силы ещё " + Sec(0.2f - strong) + " с.";
			string bar = Bar(strong, 0.2f);
			if (channelA)
			{
				return name + " " + Pct(value) + ". Сила есть. " + bar + "." + ready + " Это огненный цветок.";
			}
			return name + " " + Pct(value) + ". Сила есть. " + bar + "." + ready + " Это солнечный лепесток.";
		}
		float need = channelA ? 2f : 2.85f;
		string barCalm = Bar(Mathf.Max(hold, arm), need);
		string done = hold >= need ? " Время набрано. Отпустите ниже 22%." : "";
		if (channelA)
		{
			return name + " " + Pct(value) + ". " + barCalm + "." + done + " От 2 с — лунный гриб. Вместе с B это другие ингредиенты.";
		}
		return name + " " + Pct(value) + ". " + barCalm + "." + done + " От 0,85 с — магическая пыль, от 1,85 с — ледяной кристалл, от 2,85 с — корень мандрагоры.";
	}

	private static string BandWord(int band)
	{
		switch (band)
		{
		case 1:
			return "около 40%";
		case 2:
			return "около 60%";
		case 3:
			return "около 80%";
		default:
			return "от 90%";
		}
	}

	private static string BandName(int band)
	{
		switch (band)
		{
		case 1:
			return "теневая трава";
		case 2:
			return "эфирная эссенция";
		case 3:
			return "звёздная пыль";
		default:
			return "кровь дракона";
		}
	}

	private static string Bar(float have, float need)
	{
		int filled = Mathf.Clamp(Mathf.RoundToInt(8f * Mathf.Clamp01(have / Mathf.Max(0.01f, need))), 0, 8);
		return new string('▰', filled) + new string('▱', 8 - filled) + " " + Sec(have) + "/" + Sec(need) + " с";
	}

	private static string Sec(float value)
	{
		int num = Mathf.RoundToInt(Mathf.Max(0f, value) * 10f);
		if (num % 10 == 0)
		{
			return (num / 10).ToString();
		}
		return num / 10 + "," + Mathf.Abs(num % 10);
	}

	private static string Pct(float value)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
	}

	private static bool StrongChain(ref AlchemyActState state, float channelA, float channelB, float dt, out string note, out float progress)
	{
		float num = ((state.Phase % 2 == 0) ? channelA : channelB);
		bool flag = Strong(ref state, num, 1f, dt, out note, out progress);
		progress = Mathf.Clamp01(((float)state.Phase + progress) / 3f);
		if (!flag)
		{
			return false;
		}
		if (state.Phase >= 2)
		{
			return true;
		}
		state.Phase++;
		state.Hold = 0f;
		return false;
	}
}
