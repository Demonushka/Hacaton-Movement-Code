using UnityEngine;

public enum GestureKind
{
    None,
    Impulse,
    Strong,
    TooLong,
    Pinned
}

/// <summary>
/// Turns one EMG channel (0..1) into the brief's shapes:
/// 1 impulse, 2 the 40–60% band, 3 a strong 70–90% signal.
/// Sitting at or above 90% is a pinned maximum and fails a strong gesture.
/// </summary>
public sealed class ChannelWatch
{
    public float Value;
    public float Delta;
    public GestureKind Ready;

    float previous;
    float armedFor;
    float peak;
    bool armed;
    bool sawPin;
    float strongDwell;

    public bool InBand => Value >= 0.40f && Value <= 0.60f;
    public bool AtRest => Value < 0.22f;

    public void Tick(float value, float dt)
    {
        value = Mathf.Clamp01(value);
        Delta = value - previous;
        previous = Value;
        Value = value;

        if (value >= 0.90f)
        {
            Ready = GestureKind.Pinned;
            armed = false;
            strongDwell = 0f;
            return;
        }

        if (value >= 0.70f) strongDwell += dt;
        else strongDwell = 0f;
        if (strongDwell >= 0.30f && Ready == GestureKind.None)
        {
            Ready = GestureKind.Strong;
            strongDwell = 0f;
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
        if (value > peak) peak = value;
        bool released = value < 0.25f;
        bool stuck = armedFor > 0.80f && value >= 0.25f;
        if (!released && !stuck) return;

        if (Ready == GestureKind.None)
        {
            if (sawPin || peak >= 0.90f) Ready = GestureKind.Pinned;
            else if (stuck) Ready = GestureKind.TooLong;
            else if (peak >= 0.70f && armedFor <= 0.72f) Ready = GestureKind.Strong;
            else if (peak >= 0.35f && peak < 0.70f && armedFor <= 0.55f) Ready = GestureKind.Impulse;
            else Ready = GestureKind.TooLong;
        }
        armed = false;
        sawPin = false;
    }

    public GestureKind Consume()
    {
        GestureKind kind = Ready;
        Ready = GestureKind.None;
        return kind;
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

public sealed class GestureSense
{
    public readonly ChannelWatch A = new ChannelWatch();
    public readonly ChannelWatch B = new ChannelWatch();

    public void Tick(float a, float b, float dt)
    {
        A.Tick(a, dt);
        B.Tick(b, dt);
    }

    public void Clear()
    {
        A.Clear();
        B.Clear();
    }

    public bool Resting => A.AtRest && B.AtRest;
}
