using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct RhythmNote
{
    [Min(0)] public float Beat;
    [Range(0, 1)] public int Lane;
    [Min(0)] public float DurationBeats;
    [Min(0)] public int MinimumDifficulty;

    public RhythmNote(float beat, int lane, float durationBeats = 0, int minimumDifficulty = 0)
    {
        Beat = beat;
        Lane = lane;
        DurationBeats = durationBeats;
        MinimumDifficulty = minimumDifficulty;
    }

    public bool IsHold => DurationBeats > 0;
}

[CreateAssetMenu(menuName = "Aetheria/Rhythm Track")]
public sealed class RhythmTrack : ScriptableObject
{
    public string Id;
    public string Title;
    public int Order;
    public AudioClip Clip;
    [Min(1)] public float Bpm = 110;
    public float Offset = 0.35f;
    public PotionTheme Theme;
    public RhythmNote[] Notes = Array.Empty<RhythmNote>();

    public double SecondsAtBeat(float beat) => Offset + beat * (60.0 / Bpm);
    public string PreferenceId => string.IsNullOrWhiteSpace(Id) ? name : Id;

    public bool TryGetChart(int difficulty, out RhythmNote[] chart, out string error)
    {
        chart = Array.Empty<RhythmNote>();
        error = null;
        if (Clip == null || Clip.length <= 0 || Clip.frequency <= 0)
            error = "The track needs a valid AudioClip.";
        else if (!Finite(Bpm) || Bpm < 1 || !Finite(Offset))
            error = "BPM must be positive and the song offset must be finite.";
        else if (difficulty < 0)
            error = "Difficulty must be non-negative.";
        else if (Notes == null || Notes.Length == 0)
            error = "The track has no authored notes.";
        if (error != null) return false;

        var selected = new List<RhythmNote>();
        foreach (var note in Notes)
        {
            if (!Finite(note.Beat) || !Finite(note.DurationBeats) || note.Beat < 0 ||
                note.DurationBeats < 0 || note.Lane < 0 || note.Lane > 1 ||
                note.MinimumDifficulty < 0)
            {
                error = "A chart note contains an invalid beat, lane, duration, or difficulty.";
                return false;
            }
            if (note.MinimumDifficulty > difficulty) continue;
            double start = SecondsAtBeat(note.Beat);
            double end = SecondsAtBeat(note.Beat + note.DurationBeats);
            if (start < 0 || end > Clip.length - 0.3)
            {
                error = "Notes must be inside the music, with at least 0.3 seconds after the last release.";
                return false;
            }
            selected.Add(note);
        }
        selected.Sort((a, b) => a.Beat != b.Beat ? a.Beat.CompareTo(b.Beat) : a.Lane.CompareTo(b.Lane));
        double[] previousStart = { double.NegativeInfinity, double.NegativeInfinity };
        double[] previousEnd = { double.NegativeInfinity, double.NegativeInfinity };
        foreach (var note in selected)
        {
            double start = SecondsAtBeat(note.Beat);
            if (start <= previousStart[note.Lane] + 0.0001 || start < previousEnd[note.Lane] + 0.0001)
            {
                error = "A lane contains duplicate notes or overlapping holds.";
                return false;
            }
            previousStart[note.Lane] = start;
            previousEnd[note.Lane] = SecondsAtBeat(note.Beat + note.DurationBeats);
        }
        if (selected.Count == 0)
        {
            error = "This difficulty has no playable notes.";
            return false;
        }
        chart = selected.ToArray();
        return true;
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
