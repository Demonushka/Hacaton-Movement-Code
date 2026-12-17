using UnityEngine;

/// <summary>
/// Распознаватель жеста на одном канале ввода: превращает непрерывное значение 0..1
/// в дискретный GestureKind. Ничего не знает о режимах игры, поэтому переиспользуется
/// любой подсистемой.
/// </summary>
/// <remarks>
/// Пороги: покой &lt; 0.22, вооружение &gt;= 0.35, полоса удержания 0.4-0.6,
/// сильный &gt;= 0.7 в течение 0.3 с, залипание &gt;= 0.9.
/// Жест выдаётся один раз и снимается методом Consume().
/// </remarks>
public sealed class ChannelWatch
{
	public float Value;

	public float Delta;

	public GestureKind Ready;

	private float previous;

	private float armedFor;

	private float peak;

	private bool armed;

	private bool sawPin;

	private float strongDwell;

	private bool settle;

	/// <summary>Канал в полосе удержания: 0.4 &lt;= Value &lt;= 0.6.</summary>
	public bool InBand
	{
		get
		{
			if (Value >= 0.4f)
			{
				return Value <= 0.6f;
			}
			return false;
		}
	}

	/// <summary>Канал в покое: Value &lt; 0.22.</summary>
	public bool AtRest => Value < 0.22f;

	/// <summary>Обновляет значение канала и распознаёт жест: Impulse, Strong, TooLong или Pinned.</summary>
	/// <param name="value">Калиброванное значение канала 0..1 (из ChannelAccess, не из EmgRig).</param>
	/// <param name="dt">Дельта времени в секундах; отрицательная заморозит длительности.</param>
	/// <remarks>Вызывать строго один раз за кадр. После Strong и Pinned распознавание приостановлено,
	/// пока канал не вернётся ниже 0.22 (защита от дребезга).</remarks>
	public void Tick(float value, float dt)
	{
		value = Mathf.Clamp01(value);
		Delta = value - previous;
		previous = Value;
		Value = value;
		if (settle)
		{
			if (value < 0.22f)
			{
				settle = false;
			}
			else
			{
				armed = false;
				strongDwell = 0f;
				return;
			}
		}
		if (value >= 0.9f)
		{
			Ready = GestureKind.Pinned;
			armed = false;
			strongDwell = 0f;
			settle = true;
			return;
		}
		if (value >= 0.7f)
		{
			strongDwell += dt;
		}
		else
		{
			strongDwell = 0f;
		}
		if (strongDwell >= 0.3f && Ready == GestureKind.None)
		{
			Ready = GestureKind.Strong;
			strongDwell = 0f;
			settle = true;
			return;
		}
		if (!armed)
		{
			if (value >= 0.35f)
			{
				armed = true;
				armedFor = 0f;
				peak = value;
				sawPin = false;
			}
			return;
		}
		armedFor += dt;
		if (value > peak)
		{
			peak = value;
		}
		bool flag = value < 0.25f;
		bool flag2 = armedFor > 0.8f && value >= 0.25f;
		if (!flag && !flag2)
		{
			return;
		}
		if (Ready == GestureKind.None)
		{
			if (sawPin || peak >= 0.9f)
			{
				Ready = GestureKind.Pinned;
			}
			else if (flag2)
			{
				Ready = GestureKind.TooLong;
			}
			else if (peak >= 0.7f && armedFor <= 0.72f)
			{
				Ready = GestureKind.Strong;
			}
			else if (peak >= 0.35f && peak < 0.7f && armedFor <= 0.55f)
			{
				Ready = GestureKind.Impulse;
			}
			else
			{
				Ready = GestureKind.TooLong;
			}
			settle = true;
		}
		armed = false;
		sawPin = false;
	}

	/// <summary>Забирает распознанный жест и сбрасывает Ready в None.</summary>
	/// <returns>Жест этого кадра или GestureKind.None.</returns>
	/// <remarks>Повторный вызов вернёт None: если жест нужен двум системам, сохраните результат у вызывающего.</remarks>
	public GestureKind Consume()
	{
		GestureKind ready = Ready;
		Ready = GestureKind.None;
		return ready;
	}

	/// <summary>Сбрасывает машину распознавания (Ready, armed, peak, strongDwell, Delta), сохраняя Value.</summary>
	/// <remarks>Обязателен после паузы и закрытия модальных окон, иначе «залипший» жест попадёт в следующий бит.</remarks>
	public void Clear()
	{
		Ready = GestureKind.None;
		armed = false;
		armedFor = 0f;
		peak = 0f;
		sawPin = false;
		strongDwell = 0f;
		Delta = 0f;
	}
}
