using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class MusicLibraryImporter
{
    private const string MusicFolder = "Assets/Audio/Music";
    private static readonly string[] BackgroundPrefixes = { "menu_", "agility_", "arena_" };

    [MenuItem("Aetheria/Import Downloaded Music")]
    public static void Import()
    {
        Import(MusicFolder, Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs/MusicAnalysis/pcm"));
    }

    public static void Import(string musicFolder, string dumpFolder)
    {
        if (!AssetDatabase.IsValidFolder(musicFolder))
            throw new InvalidOperationException("Missing folder: " + musicFolder);
        Directory.CreateDirectory(dumpFolder);
        var clips = new List<AudioClip>();
        var names = new List<string>();
        foreach (var handle in AssetDatabase.FindAssets("t:AudioClip", new[] { musicFolder }))
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(handle);
            Configure(assetPath, false);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null || clip.samples <= 0) throw new InvalidOperationException("Clip import failed: " + assetPath);
            WriteMonoWave(Path.Combine(dumpFolder, Path.GetFileNameWithoutExtension(assetPath) + ".wav"), clip);
            clips.Add(clip);
            names.Add(Path.GetFileNameWithoutExtension(assetPath));
            Debug.Log("Aetheria music analysis dump: " + Path.GetFileName(assetPath) + " " + clip.length.ToString("F3") +
                "s " + clip.frequency + "Hz " + clip.channels + "ch");
        }
        for (int i = 0; i < clips.Count; i++)
        {
            var clip = clips[i];
            string assetPath = AssetDatabase.GetAssetPath(clip);
            Configure(assetPath, IsBackground(names[i]));
            if (!IsBackground(names[i]) && clip.loadType != AudioClipLoadType.DecompressOnLoad)
                throw new InvalidOperationException("Rhythm music must be fully loaded: " + names[i]);
        }
        var manifest = new List<string>();
        for (int i = 0; i < clips.Count; i++)
            manifest.Add(string.Join(',', names[i], clips[i].length.ToString("F4"), clips[i].frequency,
                clips[i].channels, clips[i].samples));
        File.WriteAllLines(Path.Combine(dumpFolder, "manifest.txt"), manifest);
        AssetDatabase.SaveAssets();
        Debug.Log("Aetheria music library ready: " + clips.Count + " clips.");
    }

    private static void Configure(string assetPath, bool streaming)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
        if (importer == null) throw new InvalidOperationException("No AudioImporter: " + assetPath);
        importer.forceToMono = false;
        importer.loadInBackground = false;
        var settings = importer.defaultSampleSettings;
        settings.loadType = streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.preloadAudioData = true;
        settings.compressionFormat = AudioCompressionFormat.MP3;
        settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        settings.quality = 1;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    private static void WriteMonoWave(string file, AudioClip clip)
    {
        clip.LoadAudioData();
        for (int wait = 0; wait < 600 && clip.loadState != AudioDataLoadState.Loaded; wait++)
            System.Threading.Thread.Sleep(50);
        if (clip.loadState != AudioDataLoadState.Loaded)
            throw new InvalidOperationException("Audio data was not loaded: " + clip.name);
        var samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);
        int frames = samples.Length / clip.channels;
        var mono = new float[frames];
        for (int frame = 0; frame < frames; frame++)
        {
            double sum = 0;
            for (int channel = 0; channel < clip.channels; channel++) sum += samples[frame * clip.channels + channel];
            mono[frame] = (float)(sum / clip.channels);
        }
        clip.UnloadAudioData();
        using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write))
        using (var writer = new BinaryWriter(stream))
        {
            int bytes = mono.Length * sizeof(short);
            writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            writer.Write(36 + bytes);
            writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E' });
            writer.Write(new[] { (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(clip.frequency);
            writer.Write(clip.frequency * sizeof(short));
            writer.Write((short)sizeof(short));
            writer.Write((short)16);
            writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
            writer.Write(bytes);
            foreach (float sample in mono)
                writer.Write((short)Math.Round(Math.Max(-1, Math.Min(1, sample)) * short.MaxValue));
        }
    }

    public static bool IsBackground(string assetName)
    {
        foreach (string prefix in BackgroundPrefixes)
            if (assetName.StartsWith(prefix, StringComparison.Ordinal)) return true;
        return false;
    }
}
