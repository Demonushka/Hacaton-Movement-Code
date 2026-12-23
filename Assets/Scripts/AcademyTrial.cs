using System;
using UnityEngine;

public readonly struct TrialResult
{
    public readonly bool Success;
    public readonly string Title;
    public readonly string Statistics;

    public TrialResult(bool success, string title, string statistics)
    {
        Success = success;
        Title = title;
        Statistics = statistics;
    }
}

public abstract class AcademyTrial : MonoBehaviour
{
    protected RectTransform Root;
    protected AetherInput Input;
    public Action<TrialResult> Completed;
    public bool Paused { get; private set; }
    public bool Running { get; protected set; }

    public virtual void Initialize(RectTransform root, AetherInput input)
    {
        Root = root;
        Input = input;
    }

    public abstract void Begin(int variant);

    public virtual void SetPaused(bool paused)
    {
        Paused = paused;
    }

    public virtual void End()
    {
        Running = false;
    }

    protected void Finish(bool success, string title, string statistics)
    {
        if (!Running) return;
        Running = false;
        Completed?.Invoke(new TrialResult(success, title, statistics));
    }
}
