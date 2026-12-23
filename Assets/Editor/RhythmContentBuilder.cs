using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class RhythmContentBuilder
{
    private const int SampleRate = 22050;
    private const double SongOffset = 0.35;
    private const string ContentRoot = "Assets/Resources/Rhythm";
    private static readonly string[] TrackIds = { "moonwell_reverie", "emberglass_garden", "starlight_tincture" };
    private static readonly string[] TrackTitles = { "Лунный настой", "Огненная эссенция", "Астральный эликсир" };
    private static readonly int[] Tempos = { 90, 110, 130 };
    private static readonly int[] BarCounts = { 20, 24, 28 };
    private static readonly string[] DifficultyIds = { "apprentice", "adept", "master" };
    private enum Voice { Harp, Flute, Choir, Bass, Bell }

    [MenuItem("Aetheria/Generate Rhythm Content")]
    public static void Generate()
    {
        EnsureFolder(ContentRoot + "/Music");
        EnsureFolder(ContentRoot + "/Tracks");
        EnsureFolder(ContentRoot + "/Difficulties");
        int created = 0;
        for (int song = 0; song < TrackIds.Length; song++)
        {
            string wavePath = ContentRoot + "/Music/" + TrackIds[song] + ".wav";
            string absolutePath = Absolute(wavePath);
            if (!File.Exists(absolutePath))
            {
                WriteWave(absolutePath, ComposeSong(song, Tempos[song], BarCounts[song]));
                AssetDatabase.ImportAsset(wavePath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(wavePath) as AudioImporter;
                if (importer == null) throw new InvalidOperationException("No AudioImporter for " + wavePath);
                importer.forceToMono = false;
                importer.loadInBackground = false;
                var settings = importer.defaultSampleSettings;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.quality = 1;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
                created++;
            }
            else if (AssetDatabase.LoadAssetAtPath<AudioClip>(wavePath) == null)
                AssetDatabase.ImportAsset(wavePath, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wavePath);
            if (clip == null) throw new InvalidOperationException("Music import failed: " + wavePath);

            string trackPath = ContentRoot + "/Tracks/" + TrackIds[song] + ".asset";
            if (!File.Exists(Absolute(trackPath)))
            {
                var track = ScriptableObject.CreateInstance<RhythmTrack>();
                track.Id = TrackIds[song];
                track.Title = TrackTitles[song];
                track.Order = song;
                track.Bpm = Tempos[song];
                track.Offset = (float)SongOffset;
                track.Clip = clip;
                track.Notes = CreateChart(song, BarCounts[song]);
                for (int level = 0; level < 3; level++)
                {
                    if (!track.TryGetChart(level, out _, out string error))
                    {
                        UnityEngine.Object.DestroyImmediate(track);
                        throw new InvalidOperationException(TrackTitles[song] + ": " + error);
                    }
                }
                AssetDatabase.CreateAsset(track, trackPath);
                created++;
            }
        }
        for (int level = 0; level < 3; level++)
        {
            string path = ContentRoot + "/Difficulties/" + DifficultyIds[level] + ".asset";
            if (File.Exists(Absolute(path))) continue;
            var difficulty = ScriptableObject.CreateInstance<RhythmDifficulty>();
            difficulty.Index = level;
            difficulty.Id = DifficultyIds[level];
            difficulty.DisplayName = level == 0 ? "Новичок" : level == 1 ? "Адепт" : "Мастер";
            difficulty.PerfectWindow = level == 0 ? 0.075f : level == 1 ? 0.055f : 0.04f;
            difficulty.GreatWindow = level == 0 ? 0.13f : level == 1 ? 0.095f : 0.075f;
            difficulty.GoodWindow = level == 0 ? 0.2f : level == 1 ? 0.15f : 0.11f;
            difficulty.ApproachSeconds = level == 0 ? 2.6f : level == 1 ? 2.15f : 1.8f;
            difficulty.GreatWeight = 0.8f;
            difficulty.GoodWeight = 0.5f;
            difficulty.WrongInputPenalty = level == 0 ? 0.2f : level == 1 ? 0.3f : 0.4f;
            difficulty.PassAccuracy = level == 0 ? 0.6f : level == 1 ? 0.65f : 0.7f;
            if (!difficulty.Validate(out string error)) throw new InvalidOperationException(error);
            AssetDatabase.CreateAsset(difficulty, path);
            created++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Aetheria rhythm content ready: 3 original stereo songs, 9 playable variants; created " + created + " missing assets.");
    }

    private static string Absolute(string path) => Path.Combine(Path.GetDirectoryName(Application.dataPath), path);

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }

    private static RhythmNote[] CreateChart(int song, int bars)
    {
        var chart = new List<RhythmNote>();
        for (int bar = 1; bar < bars - 1; bar++)
        {
            int pattern = (bar - 1 + song * 2) % 8;
            int swap = ((bar - 1) / 8 + song) % 2;
            float beat = bar * 4;
            Action<float, int, float, int> add = (at, lane, duration, level) =>
                chart.Add(new RhythmNote(beat + at, lane ^ swap, duration, level));
            switch (pattern)
            {
                case 0:
                    add(0, 0, 0, 0); add(2, 1, 0, 0);
                    add(1, 1, 0, 1); add(3, 0, 0, 1);
                    add(0.5f, 1, 0, 2); add(1.5f, 0, 0, 2); add(2.5f, 0, 0, 2); add(3.5f, 1, 0, 2);
                    break;
                case 1:
                    add(0, 0, 1.5f, 0); add(0, 1, 0, 0); add(2, 1, 0, 0);
                    add(2.5f, 0, 0, 1); add(3, 1, 0, 1);
                    add(1, 1, 0, 2); add(3.5f, 0, 0, 2);
                    break;
                case 2:
                    add(0, 0, 0, 0); add(0, 1, 0, 0); add(2, 1, 1, 0);
                    add(1, 0, 0, 1); add(2, 0, 0, 1);
                    add(0.5f, 1, 0, 2); add(1.5f, 0, 0, 2); add(3.5f, 0, 0, 2);
                    break;
                case 3:
                    add(0, 0, 0, 0); add(1, 1, 0, 0); add(2, 0, 0, 0); add(3, 1, 0, 0);
                    add(0.5f, 0, 0, 1); add(2.5f, 1, 0, 1);
                    add(1.5f, 1, 0, 2); add(3.5f, 0, 0, 2);
                    break;
                case 4:
                    add(0, 1, 2, 0); add(0, 0, 0, 0); add(3, 0, 0, 0);
                    add(1, 0, 0, 1); add(2, 0, 0, 1);
                    add(0.5f, 0, 0, 2); add(1.5f, 0, 0, 2); add(3.5f, 1, 0, 2);
                    break;
                case 5:
                    add(0, 0, 0, 0); add(0, 1, 0, 0); add(2, 0, 0, 0); add(2, 1, 0, 0);
                    add(1, 1, 0, 1); add(3, 0, 0, 1);
                    add(0.5f, 0, 0, 2); add(1.5f, 1, 0, 2); add(2.5f, 1, 0, 2); add(3.5f, 0, 0, 2);
                    break;
                case 6:
                    add(0, 0, 1, 0); add(2, 1, 1, 0);
                    add(0, 1, 0, 1); add(2, 0, 0, 1);
                    add(0.5f, 1, 0, 2); add(1.5f, 0, 0, 2); add(2.5f, 0, 0, 2); add(3.5f, 1, 0, 2);
                    break;
                default:
                    add(0, 0, 0, 0); add(0, 1, 0, 0); add(2, 0, 1.5f, 0); add(2, 1, 1.5f, 0);
                    add(1, 0, 0, 1); add(1, 1, 0, 1);
                    add(0.5f, 0, 0, 2); add(1.5f, 1, 0, 2);
                    break;
            }
        }
        chart.Sort((a, b) => a.Beat != b.Beat ? a.Beat.CompareTo(b.Beat) : a.Lane.CompareTo(b.Lane));
        return chart.ToArray();
    }

    private static readonly int[][][] Melodies =
    {
        new[]
        {
            new[] { 0, -2, 2, 4, 3, -2, 2, -2 },
            new[] { 1, 2, 3, -2, 2, 1, 0, -2 },
            new[] { 4, -2, 5, 4, 2, -2, 0, -2 },
            new[] { 1, -2, 2, 1, 6, -2, 4, -2 },
            new[] { 0, 2, 4, -2, 7, -2, 6, 4 },
            new[] { 3, -2, 4, 5, 4, 3, 2, -2 },
            new[] { 1, -2, 3, -2, 2, 1, 0, 1 },
            new[] { 2, 1, 6, -2, 0, -2, -2, -2 }
        },
        new[]
        {
            new[] { 0, 2, 3, -2, 4, 3, 2, 0 },
            new[] { 3, -2, 5, 4, 3, 2, 1, -2 },
            new[] { 2, 3, 4, -2, 6, 5, 4, -2 },
            new[] { 4, 3, 2, -2, 1, 0, 1, -2 },
            new[] { 0, -2, 4, 5, 7, 6, 4, -2 },
            new[] { 2, 4, 6, -2, 5, 4, 3, 2 },
            new[] { 3, 5, 4, -2, 2, 1, 0, -2 },
            new[] { 1, 2, 1, 6, 0, -2, -2, -2 }
        },
        new[]
        {
            new[] { 0, 4, 2, 4, 3, 2, 1, -2 },
            new[] { 1, 3, 5, -2, 4, 3, 2, 1 },
            new[] { 2, 4, 7, 6, 4, 2, 4, -2 },
            new[] { 1, 2, 3, 4, 3, 2, 1, -2 },
            new[] { 0, 2, 4, 7, 6, 4, 2, -2 },
            new[] { 3, 5, 7, -2, 5, 4, 3, 2 },
            new[] { 1, 3, 5, 4, 3, 2, 0, 1 },
            new[] { 2, 1, 6, -2, 0, -2, -2, -2 }
        }
    };

    private static float[] ComposeSong(int song, int bpm, int bars)
    {
        double beat = 60.0 / bpm;
        double duration = SongOffset + bars * 4 * beat + 2.5;
        var samples = new float[(int)Math.Ceiling(duration * SampleRate) * 2];
        int[][] roots =
        {
            new[] { 45, 41, 48, 43, 45, 50, 41, 43 },
            new[] { 38, 43, 41, 36, 38, 45, 43, 36 },
            new[] { 40, 36, 43, 38, 40, 45, 36, 38 }
        };
        int[] thirds = { 3, 4, 4, 4, 3, 3, 4, 4 };
        int[] scale = song == 1 ? new[] { 0, 2, 3, 5, 7, 9, 10 } : new[] { 0, 2, 3, 5, 7, 8, 10 };
        int tonic = song == 0 ? 69 : song == 1 ? 62 : 64;
        int[] arpeggio = { 0, 1, 2, 1, 3, 2, 1, 2 };
        for (int bar = 0; bar < bars; bar++)
        {
            double start = SongOffset + bar * 4 * beat;
            int phrase = bar % 8;
            int root = bar == bars - 1 ? roots[song][0] : roots[song][phrase];
            int third = bar == bars - 1 ? 3 : thirds[phrase];
            int[] chord = { root + 12, root + 12 + third, root + 19, root + 24 };
            double dynamics = bar == 0 || bar == bars - 1 ? 0.7 : bar >= bars / 2 ? 1.06 : 0.94;
            for (int tone = 0; tone < 3; tone++)
                AddVoice(samples, start, 4.4 * beat, chord[tone], 0.032 * dynamics, (tone - 1) * 0.35, Voice.Choir);
            AddVoice(samples, start, 1.8 * beat, root, 0.105 * dynamics, 0, Voice.Bass);
            AddVoice(samples, start + 2 * beat, 1.8 * beat, root + (phrase % 2 == 0 ? 7 : 0), 0.09 * dynamics, 0, Voice.Bass);
            for (int cell = 0; cell < 8; cell++)
            {
                AddVoice(samples, start + cell * beat * 0.5, beat * 1.3,
                    chord[arpeggio[(cell + song) % 8]], 0.062 * dynamics,
                    cell % 2 == 0 ? -0.42 : 0.42, Voice.Harp);
                if (bar == 0 || bar == bars - 1) continue;
                int degree = Melodies[song][phrase][cell];
                if (degree < 0) continue;
                int cells = 1;
                while (cell + cells < 8 && Melodies[song][phrase][cell + cells] == -2) cells++;
                int pitch = tonic + scale[degree % 7] + degree / 7 * 12;
                double length = cells * beat * 0.5 * 0.94;
                AddVoice(samples, start + cell * beat * 0.5, length, pitch, 0.14 * dynamics, -0.12, Voice.Flute);
                if ((bar + cell) % 4 == 0)
                    AddVoice(samples, start + cell * beat * 0.5, length + beat, pitch + 12,
                        0.022 * dynamics, 0.32, Voice.Bell);
            }
            if (bar == bars - 1)
            {
                AddVoice(samples, start, 3.8 * beat, tonic, 0.13, 0, Voice.Flute);
                AddVoice(samples, start, 4.5 * beat, tonic + 12, 0.04, 0.25, Voice.Bell);
            }
            for (int pulse = 0; pulse < 4; pulse++)
            {
                AddDrum(samples, start + pulse * beat, pulse % 2 == 0 ? 0 : 1,
                    (pulse % 2 == 0 ? 0.075 : 0.035) * dynamics, (uint)(bar * 73 + pulse * 19 + song + 1));
                AddDrum(samples, start + (pulse + 0.5) * beat, 2, 0.014 * dynamics,
                    (uint)(bar * 191 + pulse * 29 + song + 7));
            }
        }
        ApplyRoom(samples, (int)(beat * 0.75 * SampleRate), 0.14f);
        ApplyRoom(samples, (int)(beat * 1.5 * SampleRate), 0.09f);
        double leftMean = 0;
        double rightMean = 0;
        for (int i = 0; i < samples.Length; i += 2)
        {
            leftMean += samples[i];
            rightMean += samples[i + 1];
        }
        leftMean /= samples.Length / 2;
        rightMean /= samples.Length / 2;
        double peak = 0.001;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] -= (float)(i % 2 == 0 ? leftMean : rightMean);
            peak = Math.Max(peak, Math.Abs(samples[i]));
        }
        double gain = 0.9 / peak;
        for (int frame = 0; frame < samples.Length / 2; frame++)
        {
            double time = frame / (double)SampleRate;
            double fade = Math.Min(1, time / 0.025) * Math.Min(1, (duration - time) / 1.6);
            samples[frame * 2] *= (float)(gain * Math.Max(0, fade));
            samples[frame * 2 + 1] *= (float)(gain * Math.Max(0, fade));
        }
        return samples;
    }

    private static void AddVoice(float[] samples, double start, double duration, int midi, double level, double pan, Voice voice)
    {
        int first = (int)Math.Round(start * SampleRate);
        int frames = Math.Min((int)Math.Ceiling(duration * SampleRate), samples.Length / 2 - first);
        double frequency = 440 * Math.Pow(2, (midi - 69) / 12.0);
        double left = level * Math.Sqrt((1 - pan) * 0.5);
        double right = level * Math.Sqrt((1 + pan) * 0.5);
        double attack = voice == Voice.Choir ? 0.25 : voice == Voice.Flute ? 0.045 : 0.008;
        double release = Math.Min(duration * 0.3, voice == Voice.Choir ? 0.5 : 0.12);
        double phase = 0;
        for (int frame = 0; frame < frames; frame++)
        {
            double t = frame / (double)SampleRate;
            double vibrato = voice == Voice.Flute ? 1 + 0.0025 * Math.Sin(t * Math.PI * 10) * Math.Min(1, t * 5) : 1;
            phase += Math.PI * 2 * frequency * vibrato / SampleRate;
            double wave;
            double decay;
            switch (voice)
            {
                case Voice.Harp:
                    wave = Math.Sin(phase) * 0.72 + Math.Sin(phase * 2) * 0.2 + Math.Sin(phase * 3) * 0.08;
                    decay = 3.8;
                    break;
                case Voice.Flute:
                    wave = Math.Sin(phase) * 0.83 + Math.Sin(phase * 2) * 0.12 + Math.Sin(phase * 3) * 0.05;
                    decay = 0.18;
                    break;
                case Voice.Choir:
                    wave = Math.Sin(phase) * 0.5 + Math.Sin(phase * 1.003) * 0.23 +
                        Math.Sin(phase * 0.997) * 0.22 + Math.Sin(phase * 2) * 0.05;
                    decay = 0.08;
                    break;
                case Voice.Bass:
                    wave = Math.Sin(phase) * 0.9 + Math.Sin(phase * 2) * 0.1;
                    decay = 0.55;
                    break;
                default:
                    wave = Math.Sin(phase) * 0.68 + Math.Sin(phase * 2.01) * 0.23 * Math.Exp(-t * 2) +
                        Math.Sin(phase * 3.98) * 0.09 * Math.Exp(-t * 4);
                    decay = 2.5;
                    break;
            }
            double envelope = Math.Min(1, t / attack) * Math.Min(1, (duration - t) / Math.Max(0.001, release)) * Math.Exp(-t * decay);
            double value = wave * Math.Max(0, envelope);
            int at = (first + frame) * 2;
            samples[at] += (float)(value * left);
            samples[at + 1] += (float)(value * right);
        }
    }

    private static void AddDrum(float[] samples, double start, int kind, double level, uint seed)
    {
        int first = (int)Math.Round(start * SampleRate);
        int frames = Math.Min((int)(SampleRate * (kind == 2 ? 0.09 : 0.28)), samples.Length / 2 - first);
        double lastNoise = 0;
        for (int frame = 0; frame < frames; frame++)
        {
            double t = frame / (double)SampleRate;
            seed = unchecked(seed * 1664525 + 1013904223);
            double noise = (seed >> 8) / 8388607.5 - 1;
            double high = (noise - lastNoise) * 0.5;
            lastNoise = noise;
            double value = kind == 0 ? Math.Sin(Math.PI * 2 * (52 * t + 3.6 * (1 - Math.Exp(-t / 0.04)))) * Math.Exp(-t * 18) :
                kind == 1 ? (high * 0.8 + Math.Sin(Math.PI * 2 * 180 * t) * 0.2) * Math.Exp(-t * 24) :
                high * Math.Exp(-t * 75);
            value *= level * Math.Min(1, t * 1000);
            int at = (first + frame) * 2;
            samples[at] += (float)(value * 0.7);
            samples[at + 1] += (float)(value * (kind == 2 ? 0.9 : 0.7));
        }
    }

    private static void ApplyRoom(float[] samples, int delayFrames, float gain)
    {
        int delay = Math.Max(1, delayFrames) * 2;
        for (int i = delay; i < samples.Length; i += 2)
        {
            samples[i] += samples[i - delay + 1] * gain;
            samples[i + 1] += samples[i - delay] * gain;
        }
    }

    private static void WriteWave(string path, float[] samples)
    {
        using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        using (var writer = new BinaryWriter(stream))
        {
            int bytes = samples.Length * sizeof(short);
            writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
            writer.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)2);
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2 * sizeof(short));
            writer.Write((short)(2 * sizeof(short)));
            writer.Write((short)16);
            writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            writer.Write(bytes);
            foreach (float sample in samples)
                writer.Write((short)Math.Round(Math.Max(-1, Math.Min(1, sample)) * short.MaxValue));
        }
    }
}
