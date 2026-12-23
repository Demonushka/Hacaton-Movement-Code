using System;
using UnityEngine;

public enum RhythmJudgement
{
    Perfect,
    Great,
    Good,
    Miss
}

[CreateAssetMenu(menuName = "Aetheria/Rhythm Difficulty")]
public sealed class RhythmDifficulty : ScriptableObject
{
    [Min(0)] public int Index;
    public string Id;
    public string DisplayName;
    [Min(0.001f)] public float PerfectWindow = 0.055f;
    [Min(0.001f)] public float GreatWindow = 0.1f;
    [Min(0.001f)] public float GoodWindow = 0.16f;
    [Min(0.5f)] public float ApproachSeconds = 2.2f;
    [Range(0, 1)] public float GreatWeight = 0.8f;
    [Range(0, 1)] public float GoodWeight = 0.5f;
    [Range(0, 1)] public float WrongInputPenalty = 0.25f;
    [Range(0, 1)] public float PassAccuracy = 0.6f;

    public string PreferenceId => string.IsNullOrWhiteSpace(Id) ? name : Id;

    public RhythmJudgement Grade(double errorSeconds)
    {
        double error = Math.Abs(errorSeconds);
        if (double.IsNaN(error)) return RhythmJudgement.Miss;
        if (error <= PerfectWindow + 0.000001) return RhythmJudgement.Perfect;
        if (error <= GreatWindow + 0.000001) return RhythmJudgement.Great;
        if (error <= GoodWindow + 0.000001) return RhythmJudgement.Good;
        return RhythmJudgement.Miss;
    }

    public double Weight(RhythmJudgement judgement)
    {
        switch (judgement)
        {
            case RhythmJudgement.Perfect: return 1;
            case RhythmJudgement.Great: return GreatWeight;
            case RhythmJudgement.Good: return GoodWeight;
            default: return 0;
        }
    }

    public bool Validate(out string error)
    {
        error = null;
        if (Index < 0 || !Finite(PerfectWindow) || !Finite(GreatWindow) ||
            !Finite(GoodWindow) || PerfectWindow <= 0 || GreatWindow < PerfectWindow ||
            GoodWindow < GreatWindow || GoodWindow > 0.3f)
            error = "Timing windows must satisfy 0 < Perfect <= Great <= Good <= 0.3 seconds.";
        else if (!Finite(ApproachSeconds) || ApproachSeconds < 0.5f || ApproachSeconds > 10)
            error = "Approach time must be between 0.5 and 10 seconds.";
        else if (!Unit(GreatWeight) || !Unit(GoodWeight) || GoodWeight > GreatWeight ||
            !Unit(WrongInputPenalty) || !Unit(PassAccuracy))
            error = "Accuracy weights, penalties, and the pass threshold must be between 0 and 1.";
        return error == null;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    private static bool Unit(float value) => Finite(value) && value >= 0 && value <= 1;
}
