#if false
using UnityEngine;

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

	public bool AtRest => Value < 0.22f;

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

	public GestureKind Consume()
	{
		GestureKind ready = Ready;
		Ready = GestureKind.None;
		return ready;
	}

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
#endif
