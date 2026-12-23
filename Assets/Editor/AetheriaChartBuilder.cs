using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class AetheriaChartBuilder
{
    private const string DataFolder = "Logs/MusicAnalysis/charts";
    private const string MusicFolder = "Assets/Audio/Music";
    private const string TrackFolder = "Assets/Resources/Rhythm/Tracks";
    private const string ThemeFolder = "Assets/Resources/Rhythm/Themes";
    private const string AudioFolder = "Assets/Resources/Audio";
    private const string LibraryPath = AudioFolder + "/MusicLibrary.asset";

    [Serializable] private sealed class LibraryJson
    {
        public BackgroundJson[] backgrounds = Array.Empty<BackgroundJson>();
        public TrackJson[] tracks = Array.Empty<TrackJson>();
        public ThemeJson[] themes = Array.Empty<ThemeJson>();
    }

    [Serializable] private sealed class BackgroundJson
    {
        public string file; public string id; public string title;
        public float loopStart; public float loopEnd; public float crossfade;
    }

    [Serializable] private sealed class TrackJson
    {
        public string file; public string id; public string title; public int order;
        public float bpm; public float offset; public int notes; public string theme;
    }

    [Serializable] private sealed class ThemeJson
    {
        public string id; public string trackId; public string potionId;
        public float[] primary; public float[] secondary; public float[] glow; public float[] veil;
        public float noteAlpha; public float pulse; public int sparkles;
    }

    [Serializable] private sealed class ChartJson
    {
        public string file; public float bpm; public float offset; public float beat;
        public int source_onsets; public bool grid_locked; public float intro; public float outro;
        public NoteJson[] notes = Array.Empty<NoteJson>();
    }

    [Serializable] private sealed class NoteJson
    {
        public float time; public int lane; public float duration; public int level;
    }

    [MenuItem("Aetheria/Build Potion Charts And Music Library")]
    public static void BuildFromMenu()
    {
        Debug.Log(Build());
    }

    public static string Build()
    {
        if (!File.Exists(Path.Combine(DataFolder, "library.json")))
            return "Missing " + DataFolder + "/library.json - run the analysis scripts first. No assets changed.";
        var library = JsonUtility.FromJson<LibraryJson>(File.ReadAllText(Path.Combine(DataFolder, "library.json")));
        if (library == null) return "library.json could not be parsed. No assets changed.";
        EnsureFolder(AudioFolder);
        EnsureFolder(TrackFolder);
        EnsureFolder(ThemeFolder);
        var clips = LoadClips();
        var report = new List<string>();
        report.Add(BuildLibrary(library, clips));
        var themes = BuildThemes(library);
        report.Add(BuildTracks(library, clips, themes));
        report.Add(ReorderLegacyTracks(library));
        AssetDatabase.SaveAssets();
        return "Aetheria chart build: " + string.Join(" | ", report);
    }

    private static Dictionary<string, AudioClip> LoadClips()
    {
        var clips = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
        foreach (var handle in AssetDatabase.FindAssets("t:AudioClip", new[] { MusicFolder }))
        {
            var path = AssetDatabase.GUIDToAssetPath(handle);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null) clips[Path.GetFileNameWithoutExtension(path)] = clip;
        }
        return clips;
    }

    private static string BuildLibrary(LibraryJson library, Dictionary<string, AudioClip> clips)
    {
        var libraryAsset = AssetDatabase.LoadAssetAtPath<MusicLibrary>(LibraryPath) ?? CreateAsset<MusicLibrary>(LibraryPath);
        var contexts = new List<MusicContext>();
        var missing = 0;
        foreach (var background in library.backgrounds)
        {
            if (!clips.TryGetValue(background.file, out var clip)) { missing++; continue; }
            contexts.Add(new MusicContext
            {
                Id = background.id,
                DisplayName = background.title,
                Clip = clip,
                LoopStart = Mathf.Clamp(background.loopStart, 0f, Mathf.Max(0f, clip.length - 2f)),
                LoopEnd = background.loopEnd <= 0f ? clip.length : Mathf.Min(background.loopEnd, clip.length),
                CrossfadeSeconds = Mathf.Clamp(background.crossfade, 0.1f, 4f)
            });
        }
        libraryAsset.Contexts = contexts.ToArray();
        EditorUtility.SetDirty(libraryAsset);
        return "MusicLibrary " + contexts.Count + " contexts" + (missing > 0 ? " (" + missing + " missing clips)" : "");
    }

    private static Dictionary<string, PotionTheme> BuildThemes(LibraryJson library)
    {
        var themes = new Dictionary<string, PotionTheme>(StringComparer.Ordinal);
        foreach (var entry in library.themes)
        {
            var path = ThemeFolder + "/" + entry.id + ".asset";
            var theme = AssetDatabase.LoadAssetAtPath<PotionTheme>(path) ?? CreateAsset<PotionTheme>(path);
            theme.TrackId = entry.trackId;
            theme.PotionId = entry.potionId;
            theme.Primary = ToColor(entry.primary, AcademyUi.Violet);
            theme.Secondary = ToColor(entry.secondary, AcademyUi.Cyan);
            theme.Glow = ToColor(entry.glow, Color.white);
            theme.Veil = ToColor(entry.veil, new Color(0.035f, 0.02f, 0.08f, 0.66f));
            theme.NoteAlpha = Mathf.Clamp(entry.noteAlpha, 0.25f, 1f);
            theme.Pulse = Mathf.Clamp01(entry.pulse);
            theme.Sparkles = Mathf.Clamp(entry.sparkles, 0, 14);
            EditorUtility.SetDirty(theme);
            themes[entry.id] = theme;
        }
        return themes;
    }

    private static string BuildTracks(LibraryJson library, Dictionary<string, AudioClip> clips,
        Dictionary<string, PotionTheme> themes)
    {
        int built = 0, skipped = 0;
        foreach (var entry in library.tracks)
        {
            var chartPath = Path.Combine(DataFolder, entry.file + ".json");
            if (!File.Exists(chartPath) || !clips.TryGetValue(entry.file, out var clip)) { skipped++; continue; }
            var chart = JsonUtility.FromJson<ChartJson>(File.ReadAllText(chartPath));
            if (chart == null || chart.notes == null || chart.notes.Length == 0) { skipped++; continue; }
            float secondsPerBeat = chart.beat > 0.01f ? chart.beat : 60f / Mathf.Max(1f, chart.bpm);
            var notes = new List<RhythmNote>(chart.notes.Length);
            foreach (var note in chart.notes)
                notes.Add(new RhythmNote((note.time - chart.offset) / secondsPerBeat, note.lane,
                    note.duration > 0.01f ? note.duration / secondsPerBeat : 0f, note.level));
            notes.Sort((a, b) => a.Beat != b.Beat ? a.Beat.CompareTo(b.Beat) : a.Lane.CompareTo(b.Lane));
            var path = TrackFolder + "/" + entry.id + ".asset";
            var track = AssetDatabase.LoadAssetAtPath<RhythmTrack>(path) ?? CreateAsset<RhythmTrack>(path);
            track.Id = entry.id;
            track.Title = entry.title;
            track.Order = entry.order;
            track.Clip = clip;
            track.Bpm = chart.bpm > 1f ? chart.bpm : Mathf.Max(1f, entry.bpm);
            track.Offset = chart.offset;
            track.Theme = themes.TryGetValue(entry.theme ?? "", out var theme) ? theme : null;
            track.Notes = notes.ToArray();
            EditorUtility.SetDirty(track);
            if (!track.TryGetChart(2, out var playable, out var error))
                skipped++;
            else
                built++;
            if (error != null) Debug.LogWarning("Chart " + entry.id + ": " + error);
            else if (playable.Length != notes.Count)
                Debug.Log("Chart " + entry.id + " master variant exposes " + playable.Length + " of " + notes.Count + " notes.");
        }
        return built + " potion charts (" + skipped + " skipped)";
    }

    private static string ReorderLegacyTracks(LibraryJson library)
    {
        var authored = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in library.tracks) authored.Add(entry.id);
        var tracks = new List<RhythmTrack>(Resources.LoadAll<RhythmTrack>("Rhythm/Tracks"));
        tracks.Sort((a, b) => a.Order.CompareTo(b.Order));
        int order = library.tracks.Length;
        int moved = 0;
        foreach (var track in tracks)
        {
            if (track.Id == null || authored.Contains(track.Id) || track.Order == order) continue;
            track.Order = order++;
            EditorUtility.SetDirty(track);
            moved++;
        }
        return moved + " legacy tracks repositioned";
    }

    private static Color ToColor(float[] values, Color fallback)
    {
        if (values == null || values.Length < 3) return fallback;
        return new Color(values[0], values[1], values[2], values.Length > 3 ? values[3] : 1f);
    }

    private static T CreateAsset<T>(string path) where T : ScriptableObject
    {
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var name = Path.GetFileName(path);
        if (parent != null && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
