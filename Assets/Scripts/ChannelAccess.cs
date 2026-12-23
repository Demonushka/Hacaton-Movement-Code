#if false
using UnityEngine;

public sealed class ChannelAccess
{
	public enum Phase
	{
		Idle,
		Rest,
		Move,
		Review
	}

	public float SensA = 1f;

	public float SensB = 1f;

	public float RestA;

	public float RestB;

	public float PeakA = 1f;

	public float PeakB = 1f;

	public float Floor;

	public float Smooth;

	public float Release = 0.12f;

	public bool JumpGuide;

	public bool FightHints = true;

	public bool ErrorDetail = true;

	public float A { get; private set; }

	public float B { get; private set; }

	public float RawA { get; private set; }

	public float RawB { get; private set; }

	public float DeltaA { get; private set; }

	public float DeltaB { get; private set; }

	public Phase Step { get; private set; }

	public string Line { get; private set; } = "Калибровка не меняет датчик. Игра читает отдельный слой поверх каналов A и B.";

	public bool CanConfirm => Step == Phase.Review;

	private float draftRestA;

	private float draftRestB;

	private float draftPeakA = 1f;

	private float draftPeakB = 1f;

	private float restTime;

	private float moveTime;

	private float restSumA;

	private float restSumB;

	private int restCount;

	private int peaksA;

	private int peaksB;

	private bool wasHighA;

	private bool wasHighB;

	private float seenA;

	private float seenB;

	private bool openA;

	private bool openB;

	private float prevA;

	private float prevB;

	public void Load()
	{
		SensA = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_sa", 1f), 0.6f, 1.8f);
		SensB = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_sb", 1f), 0.6f, 1.8f);
		RestA = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_ra", 0f), 0f, 0.45f);
		RestB = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_rb", 0f), 0f, 0.45f);
		PeakA = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_pa", 1f), 0.35f, 1f);
		PeakB = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_pb", 1f), 0.35f, 1f);
		Floor = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_floor", 0f), 0f, 0.2f);
		Smooth = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_smooth", 0f), 0f, 12f);
		Release = Mathf.Clamp(PlayerPrefs.GetFloat("tt_ax_release", 0.12f), 0.05f, 0.32f);
		JumpGuide = PlayerPrefs.GetInt("tt_ax_guide", 0) == 1;
		FightHints = PlayerPrefs.GetInt("tt_ax_hints", 1) == 1;
		ErrorDetail = PlayerPrefs.GetInt("tt_ax_errors", 1) == 1;
		A = 0f;
		B = 0f;
	}

	public void Save()
	{
		PlayerPrefs.SetFloat("tt_ax_sa", SensA);
		PlayerPrefs.SetFloat("tt_ax_sb", SensB);
		PlayerPrefs.SetFloat("tt_ax_ra", RestA);
		PlayerPrefs.SetFloat("tt_ax_rb", RestB);
		PlayerPrefs.SetFloat("tt_ax_pa", PeakA);
		PlayerPrefs.SetFloat("tt_ax_pb", PeakB);
		PlayerPrefs.SetFloat("tt_ax_floor", Floor);
		PlayerPrefs.SetFloat("tt_ax_smooth", Smooth);
		PlayerPrefs.SetFloat("tt_ax_release", Release);
		PlayerPrefs.SetInt("tt_ax_guide", JumpGuide ? 1 : 0);
		PlayerPrefs.SetInt("tt_ax_hints", FightHints ? 1 : 0);
		PlayerPrefs.SetInt("tt_ax_errors", ErrorDetail ? 1 : 0);
		PlayerPrefs.Save();
	}

	public void ResetDefaults()
	{
		SensA = 1f;
		SensB = 1f;
		RestA = 0f;
		RestB = 0f;
		PeakA = 1f;
		PeakB = 1f;
		Floor = 0f;
		Smooth = 0f;
		Release = 0.12f;
		JumpGuide = false;
		FightHints = true;
		ErrorDetail = true;
		Step = Phase.Idle;
		Line = "Стандарт восстановлен. Прогресс игры не менялся.";
		Save();
	}

	public void Begin()
	{
		Step = Phase.Rest;
		restTime = 1.5f;
		moveTime = 6f;
		restSumA = 0f;
		restSumB = 0f;
		restCount = 0;
		peaksA = 0;
		peaksB = 0;
		wasHighA = false;
		wasHighB = false;
		seenA = 0f;
		seenB = 0f;
		draftRestA = 0f;
		draftRestB = 0f;
		draftPeakA = PeakA;
		draftPeakB = PeakB;
		Line = "Оставьте руку в покое. Снимаем исходные значения.";
	}

	public void Confirm()
	{
		if (Step != Phase.Review)
		{
			return;
		}
		RestA = draftRestA;
		RestB = draftRestB;
		PeakA = draftPeakA;
		PeakB = draftPeakB;
		Step = Phase.Idle;
		Line = "Диапазон сохранён. Датчик по-прежнему отдаёт свои числа, игра читает подогнанный слой.";
		Save();
	}

	public void Abort()
	{
		if (Step == Phase.Idle)
		{
			return;
		}
		Step = Phase.Idle;
		Line = "Калибровка закрыта без замены диапазона.";
	}

	public void Tick(float rawA, float rawB, float dt)
	{
		dt = Mathf.Clamp(dt, 0f, 0.05f);
		RawA = Mathf.Clamp01(rawA);
		RawB = Mathf.Clamp01(rawB);
		if (Step == Phase.Rest)
		{
			SampleRest(dt);
		}
		else if (Step == Phase.Move)
		{
			SampleMove(dt);
		}
		float nextA = Shape(RawA, RestA, PeakA, SensA, ref openA);
		float nextB = Shape(RawB, RestB, PeakB, SensB, ref openB);
		if (Smooth > 0.05f && Step == Phase.Idle)
		{
			float blend = 1f - Mathf.Exp((0f - dt) * Smooth);
			A = Mathf.Lerp(A, nextA, blend);
			B = Mathf.Lerp(B, nextB, blend);
		}
		else
		{
			A = nextA;
			B = nextB;
		}
		DeltaA = A - prevA;
		DeltaB = B - prevB;
		prevA = A;
		prevB = B;
	}

	private void SampleRest(float dt)
	{
		restSumA += RawA;
		restSumB += RawB;
		restCount++;
		restTime -= dt;
		Line = "Покой. Не сжимайте и не раскрывайте. Осталось " + restTime.ToString("0.0") + " с.";
		if (restTime > 0f)
		{
			return;
		}
		float count = Mathf.Max(1, restCount);
		draftRestA = Mathf.Clamp(restSumA / count, 0f, 0.45f);
		draftRestB = Mathf.Clamp(restSumB / count, 0f, 0.45f);
		Step = Phase.Move;
		moveTime = 6f;
		Line = "Несколько раз сожмите и раскройте так, как удобно играть.";
	}

	private void SampleMove(float dt)
	{
		seenA = Mathf.Max(seenA, RawA);
		seenB = Mathf.Max(seenB, RawB);
		NotePeak(RawA, draftRestA, ref wasHighA, ref peaksA);
		NotePeak(RawB, draftRestB, ref wasHighB, ref peaksB);
		moveTime -= dt;
		Line = "Сжатий " + peaksA + ", раскрытий " + peaksB + ". Осталось " + Mathf.Max(0f, moveTime).ToString("0.0") + " с.";
		if (moveTime > 0f && (peaksA < 3 || peaksB < 3))
		{
			return;
		}
		draftPeakA = peaksA > 0 ? Mathf.Clamp(Mathf.Max(seenA, draftRestA + 0.2f), 0.35f, 1f) : PeakA;
		draftPeakB = peaksB > 0 ? Mathf.Clamp(Mathf.Max(seenB, draftRestB + 0.2f), 0.35f, 1f) : PeakB;
		Step = Phase.Review;
		Line = "Покой A " + Percent(draftRestA) + ", полный A " + Percent(draftPeakA) + ". Покой B " + Percent(draftRestB) + ", полный B " + Percent(draftPeakB) + ". Подтвердите или повторите.";
	}

	private static void NotePeak(float value, float rest, ref bool high, ref int peaks)
	{
		float up = rest + 0.15f;
		float down = rest + 0.08f;
		if (!high && value >= up)
		{
			high = true;
		}
		else if (high && value <= down)
		{
			high = false;
			peaks++;
		}
	}

	private float Shape(float raw, float rest, float peak, float sens, ref bool open)
	{
		float span = Mathf.Max(0.2f, peak - rest);
		float shaped = Mathf.Clamp01(Mathf.Clamp01((raw - rest) / span) * sens);
		if (Floor <= 0.001f)
		{
			open = shaped > 0f;
			return shaped;
		}
		float exit = Floor * 0.65f;
		if (open)
		{
			if (shaped < exit)
			{
				open = false;
			}
		}
		else if (shaped >= Floor)
		{
			open = true;
		}
		return open ? shaped : 0f;
	}

	public static string Percent(float value)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
	}
}
#endif
