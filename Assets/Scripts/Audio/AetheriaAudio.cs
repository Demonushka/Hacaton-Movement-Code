using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class AetheriaAudio : MonoBehaviour
{
    public static AetheriaAudio Instance { get; private set; }

    private const int SfxVoices = 8;
    private readonly AudioSource[] music = new AudioSource[2];
    private readonly AudioSource[] voices = new AudioSource[SfxVoices];
    private readonly float[] voiceGain = new float[SfxVoices];
    private readonly Dictionary<string, AudioClip> sfx = new Dictionary<string, AudioClip>();
    private AetherInput controls;
    private MusicLibrary library;
    private MusicContext context;
    private string contextId;
    private AudioSource session;
    private int active;
    private int fadeFrom = -1;
    private int fadeTo = -1;
    private float fadeStart;
    private float fadeSeconds;
    private bool fading;
    private bool paused;
    private int nextVoice;
    private float nextHover;
    private int sfxPlayed;

    public string ContextId => contextId;
    public AudioSource ActiveMusic => music == null || active < 0 || active >= music.Length ? null : music[active];
    public bool HasContext(string id) => library != null && library.Find(id) != null;
    public MusicContext Current => context;
    public bool Paused => paused;
    public bool Fading => fading;
    public AudioSource Session => session;
    public int MusicSourcesPlaying
    {
        get
        {
            int count = 0;
            for (int i = 0; i < music.Length; i++) if (music[i].isPlaying) count++;
            return count;
        }
    }
    public int SfxPlayed => sfxPlayed;
    public float MusicGain => controls == null || controls.Muted ? 0 : Mathf.Clamp01(controls.MusicVolume);
    public float SfxGain => controls == null || controls.Muted ? 0 : Mathf.Clamp01(controls.SfxVolume);

    public static AetheriaAudio Ensure(AetherInput input)
    {
        if (Instance == null)
        {
            var owner = UnityEngine.Object.FindAnyObjectByType<TrailGame>();
            var gameObject = owner != null ? owner.gameObject : new GameObject("Aetheria audio");
            Instance = gameObject.AddComponent<AetheriaAudio>();
            DontDestroyOnLoad(Instance.gameObject);
            Instance.Build();
        }
        Instance.controls = input;
        if (Instance.library == null) Instance.library = Resources.Load<MusicLibrary>("Audio/MusicLibrary");
        return Instance;
    }

    private void Build()
    {
        for (int i = 0; i < music.Length; i++)
        {
            var channel = new GameObject("Music " + i, typeof(AudioSource));
            channel.transform.SetParent(transform, false);
            var source = channel.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = 0;
            music[i] = source;
        }
        for (int i = 0; i < voices.Length; i++)
        {
            var channel = new GameObject("Sfx " + i, typeof(AudioSource));
            channel.transform.SetParent(transform, false);
            var source = channel.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.loop = false;
            source.volume = 0;
            voices[i] = source;
        }
        foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            if (!string.IsNullOrEmpty(clip.name)) sfx[clip.name] = clip;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void PlayContext(string id)
    {
        var next = library != null ? library.Find(id) : null;
        if (next == null)
        {
            if (contextId != id) Stop();
            return;
        }
        if (context == next && (fading || music[active].isPlaying)) return;
        if (context == next && !fading && music[active].clip == next.Clip) return;
        context = next;
        contextId = next.Id;
        FadeTo(next);
    }

    public void Stop()
    {
        if (context == null && !fading) return;
        FadeTo(null);
    }

    private void FadeTo(MusicContext next)
    {
        fadeFrom = active;
        fadeTo = 1 - active;
        fadeSeconds = next == null ? 0.5f : Mathf.Max(0.25f, next.CrossfadeSeconds > 0 ? next.CrossfadeSeconds : 0.8f);
        fadeStart = Time.unscaledTime;
        fading = true;
        if (next == null) { context = null; contextId = null; return; }
        var source = music[fadeTo];
        source.Stop();
        source.clip = next.Clip;
        source.loop = !next.Seamless;
        source.timeSamples = Mathf.Clamp(Mathf.RoundToInt(next.LoopStart * next.Clip.frequency), 0, next.Clip.samples - 1);
        source.volume = 0;
        if (paused) source.Pause(); else source.Play();
        active = fadeTo;
    }

    public AudioSource BeginSession()
    {
        Stop();
        if (session == null)
        {
            var channel = new GameObject("Rhythm session", typeof(AudioSource));
            channel.transform.SetParent(transform, false);
            session = channel.GetComponent<AudioSource>();
            session.playOnAwake = false;
            session.spatialBlend = 0;
            session.loop = false;
            session.volume = 0;
        }
        session.Stop();
        session.clip = null;
        return session;
    }

    public void EndSession()
    {
        if (session == null) return;
        session.Stop();
        session.clip = null;
    }

    public void SetPaused(bool value)
    {
        if (paused == value) return;
        paused = value;
        for (int i = 0; i < music.Length; i++)
        {
            if (music[i] == null || music[i].clip == null) continue;
            if (value) { if (music[i].isPlaying) music[i].Pause(); }
            else if (!music[i].isPlaying) music[i].UnPause();
        }
    }

    public void PlaySfx(string key, float pitch = 1f, float gain = 1f)
    {
        if (!sfx.TryGetValue(key, out var clip) || clip == null || SfxGain <= 0) return;
        if (key == "hover")
        {
            if (AetherTouch.Active || Time.unscaledTime < nextHover) return;
            nextHover = Time.unscaledTime + 0.12f;
            pitch *= 0.82f;
        }
        else if (key == "click") nextHover = Time.unscaledTime + 0.15f;
        var index = nextVoice;
        nextVoice = (nextVoice + 1) % voices.Length;
        var voice = voices[index];
        voice.clip = clip;
        voice.pitch = Mathf.Clamp(pitch, 0.25f, 4f);
        voiceGain[index] = Mathf.Clamp01(gain);
        voice.volume = voiceGain[index] * SfxGain;
        voice.Play();
        sfxPlayed++;
    }

    private void Update()
    {
        float gain = MusicGain;
        if (fading)
        {
            float k = Mathf.Clamp01((Time.unscaledTime - fadeStart) / Mathf.Max(0.05f, fadeSeconds));
            for (int i = 0; i < music.Length; i++)
                music[i].volume = i == fadeTo ? gain * k : i == fadeFrom ? gain * (1 - k) : 0;
            if (k >= 1)
            {
                fading = false;
                if (music[fadeFrom].clip != null) { music[fadeFrom].Stop(); music[fadeFrom].clip = null; }
                fadeFrom = fadeTo = -1;
            }
        }
        else
        {
            for (int i = 0; i < music.Length; i++) music[i].volume = i == active ? gain : 0;
        }
        if (session != null && session.clip != null) session.volume = gain;
        for (int i = 0; i < voices.Length; i++)
            if (voices[i].isPlaying) voices[i].volume = voiceGain[i] * SfxGain;
        var source = music[active];
        if (!fading && !paused && context != null && context.Seamless && source.isPlaying && source.clip == context.Clip)
        {
            float position = source.timeSamples / (float)source.clip.frequency;
            if (position >= context.LoopEnd - context.CrossfadeSeconds) FadeTo(context);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
