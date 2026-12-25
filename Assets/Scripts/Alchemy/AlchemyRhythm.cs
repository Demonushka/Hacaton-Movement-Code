using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AlchemyRhythm : AcademyTrial
{
    private enum NoteState { Waiting, Holding, Done }

    private sealed class LiveNote
    {
        public int Lane;
        public double Start;
        public double End;
        public bool Hold;
        public NoteState State;
        public RectTransform Visual;
        public Image Head;
        public Image Tail;
    }

    private const float TargetY = -320;
    private const float SpawnY = 362;
    private const double ResumeLead = 0.1;
    private readonly List<LiveNote> notes = new List<LiveNote>();
    private readonly LiveNote[] holds = new LiveNote[2];
    private readonly Image[] pads = new Image[2];
    private readonly double[] padFlashUntil = new double[2];
    private readonly int[] judgements = new int[4];
    private RectTransform view;
    private RectTransform noteArea;
    private AudioSource music;
    private AetheriaAudio audio;
    private RhythmTrack track;
    private RhythmDifficulty difficulty;
    private TMP_Text comboText;
    private TMP_Text feedbackText;
    private TMP_Text countdownText;
    private Image progressFill;
    private TMP_Text readiness;
    private RectTransform lab;
    private int shownPercent;
    private Image glow;
    private Image potion;
    private readonly List<Image> motes = new List<Image>();
    private readonly Vector2[] moteBase = new Vector2[14];
    private readonly float[] motePhase = new float[14];
    private Color glowColor = new Color(0.63f, 0.38f, 1f);
    private float pulseStrength = 0.5f;
    private float noteAlpha = 1f;
    private double dspStart;
    private double resumeGate;
    private double frozenTime;
    private double feedbackUntil;
    private double earnedWeight;
    private int possibleWeight;
    private int judgedWeight;
    private int resolvedNotes;
    private int wrongInputs;
    private int missedReleases;
    private int combo;
    private int bestScore;
    private bool completed;
    private bool hudDirty;
    private string scoreKey;

    public int Score => possibleWeight == 0 ? 0 : Mathf.RoundToInt((float)(Math.Max(0, Math.Min(1,
        (earnedWeight - wrongInputs * (double)difficulty.WrongInputPenalty) / possibleWeight)) * 1000000));
    public double Accuracy => judgedWeight == 0 ? 0 : Math.Max(0, Math.Min(1,
        (earnedWeight - wrongInputs * (double)difficulty.WrongInputPenalty) / judgedWeight));
    public int MaximumCombo { get; private set; }
    public double SongSeconds => Paused || AudioSettings.dspTime < resumeGate
        ? frozenTime : AudioSettings.dspTime - dspStart;

    public override void Initialize(RectTransform root, AetherInput input)
    {
        End();
        base.Initialize(root, input);
    }

    public override void Begin(int variant)
    {
        End();
        completed = false;
        Running = true;
        Array.Clear(judgements, 0, judgements.Length);
        earnedWeight = 0;
        possibleWeight = judgedWeight = 0;
        resolvedNotes = wrongInputs = missedReleases = combo = 0;
        MaximumCombo = 0;
        feedbackUntil = 0;
        Array.Clear(padFlashUntil, 0, padFlashUntil.Length);
        if (Root == null || Input == null)
        {
            Fail("Initialize must supply a screen root and AetherInput before Begin.");
            return;
        }
        var tracks = Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        Array.Sort(tracks, (a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) :
            string.CompareOrdinal(a.PreferenceId, b.PreferenceId));
        var difficulties = Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
        Array.Sort(difficulties, (a, b) => a.Index.CompareTo(b.Index));
        for (int i = 1; i < difficulties.Length; i++)
        {
            if (difficulties[i - 1].Index != difficulties[i].Index) continue;
            Fail("More than one rhythm difficulty uses index " + difficulties[i].Index + ".");
            return;
        }
        track = null;
        difficulty = null;
        if (variant >= 0 && difficulties.Length != 0 && variant / difficulties.Length < tracks.Length)
        {
            track = tracks[variant / difficulties.Length];
            difficulty = difficulties[variant % difficulties.Length];
        }
        if (track == null || difficulty == null)
        {
            Fail("Rhythm content is missing. Run RhythmContentBuilder.Generate() in the editor. " +
                "Tracks belong in Resources/Rhythm/Tracks; difficulties in Resources/Rhythm/Difficulties.");
            return;
        }
        if (!difficulty.Validate(out string error) || !track.TryGetChart(difficulty.Index, out var chart, out error))
        {
            Fail(error);
            return;
        }
        if (track.Clip.loadState != AudioDataLoadState.Loaded)
        {
            track.Clip.LoadAudioData();
            if (track.Clip.loadState != AudioDataLoadState.Loaded)
            {
                Fail("Music is not loaded. Enable Preload Audio Data and disable Load In Background on the AudioClip.");
                return;
            }
        }

        scoreKey = "aetheria_rhythm_best_" + Uri.EscapeDataString(track.PreferenceId) + "_" +
            Uri.EscapeDataString(difficulty.PreferenceId);
        bestScore = PlayerPrefs.GetInt(scoreKey, 0);
        BuildUi();
        foreach (var authored in chart)
        {
            var note = new LiveNote
            {
                Lane = authored.Lane,
                Start = track.SecondsAtBeat(authored.Beat),
                End = track.SecondsAtBeat(authored.Beat + authored.DurationBeats),
                Hold = authored.IsHold
            };
            possibleWeight += note.Hold ? 2 : 1;
            CreateNoteVisual(note);
            notes.Add(note);
        }

        audio = AetheriaAudio.Ensure(Input);
        music = audio.BeginSession();
        music.pitch = 1;
        music.clip = track.Clip;
        double countIn = Math.Max(difficulty.ApproachSeconds + 0.4, 4 * 60.0 / track.Bpm);
        dspStart = AudioSettings.dspTime + countIn;
        resumeGate = 0;
        frozenTime = -countIn;
        music.PlayScheduled(dspStart);
        hudDirty = true;
        Render(SongSeconds);
    }

    public override void SetPaused(bool paused)
    {
        if (Paused == paused) return;
        if (!Running)
        {
            base.SetPaused(paused);
            return;
        }
        if (paused)
        {
            frozenTime = SongSeconds;
            if (music != null) music.Stop();
            base.SetPaused(true);
            if (countdownText != null) countdownText.text = "ПАУЗА";
            return;
        }
        base.SetPaused(false);
        resumeGate = AudioSettings.dspTime + ResumeLead;
        dspStart = resumeGate - frozenTime;
        if (music != null && frozenTime < track.Clip.length)
        {
            music.timeSamples = frozenTime <= 0 ? 0 : Mathf.Clamp(
                (int)Math.Floor(frozenTime * track.Clip.frequency), 0, track.Clip.samples - 1);
            music.PlayScheduled(frozenTime < 0 ? dspStart : resumeGate);
        }
    }

    private void Update()
    {
        if (!Running || Paused || music == null) return;
        double songTime = SongSeconds;
        if (AudioSettings.dspTime < resumeGate)
        {
            Render(songTime);
            return;
        }
        double judgeTime = songTime - Input.TimingOffset;
        if (songTime >= 0)
        {
            MarkMissedNotes(judgeTime);
            ReadLane(0, "RhythmLeft", judgeTime);
            ReadLane(1, "RhythmRight", judgeTime);
        }
        Render(songTime);
        if (songTime >= track.Clip.length && resolvedNotes == notes.Count) CompleteSong();
    }

    private void MarkMissedNotes(double judgeTime)
    {
        foreach (var note in notes)
        {
            if (note.State != NoteState.Waiting) continue;
            double laneTime = judgeTime - Input.LaneDelay[note.Lane];
            double deadline = note.Start + difficulty.GoodWindow + 0.000001;
            if (laneTime <= deadline) continue;

            Judge(RhythmJudgement.Miss, note.Lane, false);
            if (note.Hold) Judge(RhythmJudgement.Miss, note.Lane, true);
            Resolve(note);
        }
    }

    // У длинной ноты две оценки. Сначала проверяем отпускание, затем новое нажатие.
    private void ReadLane(int lane, string action, double judgeTime)
    {
        var hold = holds[lane];
        if (hold != null)
        {
            if (Input.Released(action) || !Input.Held(action))
                Release(hold, difficulty.Grade(judgeTime - hold.End));
            else if (judgeTime > hold.End + difficulty.GoodWindow + 0.000001)
                Release(hold, RhythmJudgement.Miss);
        }
        if (Input.Pressed(action)) Press(lane, judgeTime - Input.LaneDelay[lane]);
        hold = holds[lane];
        if (hold != null && !Input.Held(action))
            Release(hold, difficulty.Grade(judgeTime - hold.End));
    }

    private void Press(int lane, double time)
    {
        // Две ноты могут попасть в одно окно. Выбираем ближайшую по времени.
        LiveNote closest = null;
        double smallestError = double.PositiveInfinity;
        if (holds[lane] == null)
        {
            foreach (var note in notes)
            {
                if (note.Lane != lane || note.State != NoteState.Waiting) continue;
                double error = Math.Abs(time - note.Start);
                if (error > difficulty.GoodWindow + 0.000001 || error >= smallestError) continue;
                closest = note;
                smallestError = error;
            }
        }
        if (closest == null)
        {
            wrongInputs++;
            combo = 0;
            Feedback("Мимо ритма", new Color(1, 0.42f, 0.45f), lane);
            audio?.PlaySfx("wrong", 0.8f + UnityEngine.Random.value * 0.3f, 0.6f);
            hudDirty = true;
            return;
        }
        Judge(difficulty.Grade(time - closest.Start), lane, false);
        if (closest.Hold)
        {
            closest.State = NoteState.Holding;
            holds[lane] = closest;
            closest.Head.color = Color.Lerp(Color.white, LaneColor(lane), 0.3f);
        }
        else Resolve(closest);
    }

    private void Release(LiveNote note, RhythmJudgement judgement)
    {
        if (note.State != NoteState.Holding) return;
        holds[note.Lane] = null;
        Judge(judgement, note.Lane, true);
        Resolve(note);
    }

    private void Resolve(LiveNote note)
    {
        if (note.State == NoteState.Done) return;
        note.State = NoteState.Done;
        resolvedNotes++;
        if (note.Visual != null) note.Visual.gameObject.SetActive(false);
    }

    private void Judge(RhythmJudgement judgement, int lane, bool release)
    {
        judgements[(int)judgement]++;
        judgedWeight++;
        earnedWeight += difficulty.Weight(judgement);
        if (judgement == RhythmJudgement.Miss)
        {
            combo = 0;
            if (release) missedReleases++;
        }
        else
        {
            combo++;
            MaximumCombo = Math.Max(MaximumCombo, combo);
        }
        Color color = judgement == RhythmJudgement.Miss ? new Color(1, 0.42f, 0.45f) :
            judgement == RhythmJudgement.Perfect ? AcademyUi.Gold : AcademyUi.Cyan;
        if (audio != null)
            audio.PlaySfx(judgement == RhythmJudgement.Perfect ? "perfect" : judgement == RhythmJudgement.Great ? "great" :
                judgement == RhythmJudgement.Good ? "good" : "miss", release ? 0.85f : 1f, release ? 0.65f : 1f);
        Feedback(judgement + (release ? " · отпускание" : ""), color, lane);
        hudDirty = true;
    }

    private void Feedback(string message, Color color, int lane)
    {
        feedbackText.text = message;
        feedbackText.color = color;
        feedbackUntil = SongSeconds + 0.65;
        padFlashUntil[lane] = SongSeconds + 0.16;
        pads[lane].color = color;
    }

    private void CompleteSong()
    {
        if (completed || !Running) return;
        completed = true;
        StopMusic();
        int score = Score;
        bool newBest = score > bestScore || Accuracy > PlayerPrefs.GetFloat(scoreKey + "_accuracy", 0f);
        if (newBest)
        {
            bestScore = Math.Max(score, bestScore);
            PlayerPrefs.SetInt(scoreKey, bestScore);
            PlayerPrefs.SetFloat(scoreKey + "_accuracy", (float)Accuracy);
        }
        if (MaximumCombo > PlayerPrefs.GetInt(scoreKey + "_combo", 0))
        {
            PlayerPrefs.SetInt(scoreKey + "_combo", MaximumCombo);
            newBest = true;
        }
        if (newBest) PlayerPrefs.Save();
        bool success = Accuracy >= difficulty.PassAccuracy;
        audio?.PlaySfx(success ? "potion" : "miss", 1f, 1f);
        string grade = "B";
        if (Accuracy >= 0.95) grade = "S";
        else if (Accuracy >= 0.80) grade = "A";
        string percent = Math.Floor(Accuracy * 100 + 1e-6).ToString("0") + "%";
        Finish(success, success ? "Зелье сварено" : "Зелье не удалось",
            success ? grade + "    ·    " + percent : "Точность " + percent);
    }

    private void Fail(string reason)
    {
        if (completed || !Running) return;
        completed = true;
        StopMusic();
        Debug.LogWarning("Aetheria rhythm: " + reason, this);
        Finish(false, "Ритм-испытание недоступно", reason);
    }

    private static Color LaneColor(int lane) => lane == 0
        ? new Color(0.35f, 1f, 0.62f) : new Color(1f, 0.76f, 0.29f);

    private void BuildUi()
    {
        view = AcademyUi.Rect(Root, "Alchemy rhythm", Vector2.zero, Vector2.zero);
        view.SetSiblingIndex(1);
        UiKit.Stretch(view);
        lab = AcademyUi.Image(view, "Moonlit laboratory", Vector2.zero, new Vector2(1800,900),
            new Color(0.86f,0.84f,0.94f), AcademyUi.Sprite("moon_lab")).rectTransform;
        for (int lane = 0; lane < 2; lane++)
        {
            Color tint = LaneColor(lane);
            var road = AcademyUi.Rect(view, "Light path", Vector2.zero, new Vector2(1600, 900)).gameObject.AddComponent<AlchemyLane>();
            road.Side = lane == 0 ? -1 : 1;
            road.raycastTarget = false;
            road.color = tint;
            var at = new Vector2(AlchemyLane.X(lane, TargetY), TargetY);
            AcademyUi.Image(view, "Aura", at, new Vector2(392, 196), tint * new Color(1,1,1,0.75f), AcademyUi.Halo);
            AcademyUi.Image(view, "Pool", at, new Vector2(242, 105), new Color(0.04f,0.03f,0.1f,0.86f), UiKit.Circle);
            var sigil = AcademyUi.Ring(view, at, 296, tint);
            sigil.localScale = new Vector3(1, 0.45f, 1);
            AcademyUi.Ring(sigil, Vector2.zero, 234, tint);
            for (int j = 0; j < 24; j++)
            {
                float a = j * Mathf.PI / 12;
                AcademyUi.Diamond(sigil, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 120, j % 6 == 0 ? 17 : 7, tint);
            }
            pads[lane] = AcademyUi.Image(view, "Strike", at, new Vector2(268, 124), tint, AetherTouch.Glyph("ring"));
            AcademyUi.Text(view, lane == 0 ? "L" : "R", at, new Vector2(120,76), 47, tint).fontStyle = FontStyles.Bold;
        }
        noteArea = AcademyUi.Rect(view, "Falling notes", new Vector2(0,-25), new Vector2(1600, 850));
        noteArea.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 62);
        var centre = new Vector2(0, 28);
        AcademyUi.Image(view, "Vessel well", centre, Vector2.one * 245, new Color(0.05f,0.035f,0.12f,0.81f), UiKit.Circle);
        glow = AcademyUi.Image(view, "Potion glow", centre, Vector2.one*338, Color.white, AcademyUi.Halo);
        AcademyUi.Ring(view, centre, 275, AcademyUi.Gold);
        AcademyUi.Ring(view, centre, 254, new Color(0.43f,0.39f,0.65f));
        progressFill = AcademyUi.Image(view, "Brew progress", centre, Vector2.one*255, new Color(0.87f,0.68f,1f), AetherTouch.Glyph("ring"));
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Radial360;
        progressFill.fillOrigin = (int)Image.Origin360.Top;
        progressFill.fillClockwise = true;
        for (int j = 0; j < 8; j++)
        {
            float a = j * Mathf.PI / 4;
            AcademyUi.Diamond(view, centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 124, 9, AcademyUi.Gold);
        }
        potion = AcademyUi.Image(view, "Potion", centre, new Vector2(206, 226), Color.white,
            AcademyUi.Sprite("potion_" + (track.Order % 10 + 1)));
        potion.preserveAspect = true;
        AcademyUi.Text(view, "Готовность зелья", new Vector2(0,-124), new Vector2(295,36), 23);
        readiness = AcademyUi.Text(view, "", new Vector2(0,-160), new Vector2(200,45), 32, AcademyUi.Gold);
        shownPercent = -1;
        comboText = AcademyUi.Text(view, "", new Vector2(0, 360), new Vector2(360, 55), 30, AcademyUi.Gold);
        feedbackText = AcademyUi.Text(view, "", new Vector2(0, 210), new Vector2(355, 60), 32);
        countdownText = AcademyUi.Text(view, "", new Vector2(0, 249), new Vector2(520, 132), 46, AcademyUi.Gold);
        float left = AetherTouch.Active ? -578 : -748;
        var title = AcademyUi.Text(view, track.Title.Split('·')[0].Trim(), new Vector2(left+225, 411), new Vector2(450,48), 30, AcademyUi.Gold);
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.enableAutoSizing = true;
        title.fontSizeMin = 20;
        title.fontSizeMax = 30;
        AcademyUi.Text(view, difficulty.DisplayName + "   /   " + track.Bpm.ToString("0") + " BPM",
            new Vector2(left+170,372), new Vector2(340,36), 22).alignment = TextAlignmentOptions.MidlineLeft;
        ApplyTheme(view);
    }

    private void ApplyTheme(Transform view)
    {
        var theme = track.Theme;
        if (theme == null) return;
        glowColor = theme.Glow;
        pulseStrength = theme.Pulse;
        noteAlpha = theme.NoteAlpha;
        for (int i = 0; i < theme.Sparkles && i < moteBase.Length; i++)
        {
            float angle = i * 2.399f;
            float radius = 95f + (i % 4) * 18f;
            moteBase[i] = new Vector2(Mathf.Cos(angle) * radius, 28f + Mathf.Sin(angle) * radius * 0.8f);
            motePhase[i] = angle;
            var mote = AcademyUi.Image(view, "Aether mote", moteBase[i], new Vector2(i % 3 == 0 ? 9 : 5, i % 3 == 0 ? 9 : 5),
                new Color(theme.Glow.r, theme.Glow.g, theme.Glow.b, 0.2f), UiKit.Circle);
            motes.Add(mote);
        }
    }

    private Color Fade(Color color) => new Color(color.r, color.g, color.b, color.a * noteAlpha);

    private void CreateNoteVisual(LiveNote note)
    {
        note.Visual = AcademyUi.Rect(noteArea, "Note", Vector2.zero, new Vector2(72, 72));
        if (note.Hold)
        {
            note.Tail = AcademyUi.Image(note.Visual, "Hold ribbon", Vector2.zero, new Vector2(18, 1), Fade(LaneColor(note.Lane)));
            note.Tail.rectTransform.pivot = new Vector2(0.5f, 0);
            var release = AcademyUi.Image(note.Tail.transform, "Release jewel", Vector2.zero, new Vector2(40, 16), Fade(AcademyUi.Gold));
            release.rectTransform.anchorMin = release.rectTransform.anchorMax = new Vector2(0.5f, 1);
        }
        AcademyUi.Image(note.Visual, "Note light", Vector2.zero, Vector2.one * 163, Fade(LaneColor(note.Lane)), AcademyUi.Halo);
        note.Head = AcademyUi.Image(note.Visual, "Approach note", Vector2.zero, Vector2.one * 108, Color.white,
            AcademyUi.Illustration("note_pair", note.Lane == 0 ? 96 : 918, 72, 740, 740));
        note.Visual.gameObject.SetActive(false);
    }

    private void Render(double songTime)
    {
        double judgeTime = songTime - Input.TimingOffset;
        float height = Mathf.Max(view.rect.height, view.rect.width * 0.5f);
        if (height > 0 && !Mathf.Approximately(lab.sizeDelta.y, height))
            lab.sizeDelta = new Vector2(2 * height, height);
        float speed = (SpawnY - TargetY) / difficulty.ApproachSeconds;
        foreach (var note in notes)
        {
            if (note.State == NoteState.Done) continue;
            bool visible = note.Start - judgeTime <= difficulty.ApproachSeconds + 0.2;
            if (note.Visual.gameObject.activeSelf != visible) note.Visual.gameObject.SetActive(visible);
            if (!visible) continue;
            float headY = note.State == NoteState.Holding ? TargetY : TargetY + (float)(note.Start - judgeTime) * speed;
            float x = AlchemyLane.X(note.Lane, headY);
            note.Visual.anchoredPosition = new Vector2(x, headY + 25);
            float scale = Mathf.Lerp(1f, 0.56f, Mathf.InverseLerp(TargetY, SpawnY, headY));
            note.Visual.localScale = Vector3.one * scale;
            if (note.Hold)
            {
                float tailY = TargetY + (float)(note.End - judgeTime) * speed;
                float dy = Mathf.Max(0, tailY - headY);
                Vector2 delta = new Vector2(AlchemyLane.X(note.Lane, headY + dy) - x, dy);
                note.Tail.rectTransform.sizeDelta = new Vector2(11, delta.magnitude / scale);
                note.Tail.rectTransform.localRotation = Quaternion.Euler(0, 0, note.Lane == 0 ? -AlchemyLane.Angle : AlchemyLane.Angle);
            }
        }
        for (int lane = 0; lane < 2; lane++)
        {
            float flash = songTime < 0 ? 0 : Mathf.Clamp01((float)(padFlashUntil[lane] - songTime) / 0.16f);
            pads[lane].rectTransform.localScale = Vector3.one * (1f + 0.24f * flash);
            if (songTime >= padFlashUntil[lane]) pads[lane].color = holds[lane] == null ? LaneColor(lane) : AcademyUi.Gold;
        }
        countdownText.text = songTime < 0 ? "ГОТОВЬТЕСЬ\n" + Math.Ceiling(-songTime).ToString("0") : "";
        if (songTime >= feedbackUntil) feedbackText.text = "";
        float remaining = Mathf.Clamp01((float)(feedbackUntil - songTime) / 0.65f);
        feedbackText.alpha = Mathf.Clamp01(remaining * 3f);
        feedbackText.rectTransform.localScale = Vector3.one * (1f + 0.12f * remaining * remaining);
        potion.rectTransform.anchoredPosition = new Vector2(0, 28 + 6f * Mathf.Sin((float)songTime * 2.4f));
        float progress = Mathf.Clamp01((float)(Math.Max(0, songTime) / track.Clip.length));
        progressFill.fillAmount = progress;
        int percent = Mathf.FloorToInt(progress * 100);
        if (shownPercent != percent) { shownPercent = percent; readiness.text = percent + "%"; }
        float pulse = (float)(0.5 + 0.5 * Math.Cos(Math.Max(0, songTime) * track.Bpm / 60 * Math.PI * 2));
        float quality = possibleWeight == 0 ? 0 : (float)(earnedWeight / possibleWeight);
        glow.color = new Color(glowColor.r, Mathf.Clamp01(glowColor.g + quality * 0.15f), glowColor.b,
            0.07f + quality * 0.42f + pulse * 0.3f * pulseStrength);
        glow.rectTransform.localScale = Vector3.one * (0.94f + pulse * 0.1f * pulseStrength + quality * 0.12f);
        for (int i = 0; i < motes.Count; i++)
        {
            float wave = (float)Math.Sin(Math.Max(0, songTime) * 1.7 + motePhase[i]);
            motes[i].rectTransform.anchoredPosition = moteBase[i] + new Vector2(wave * 9f,
                (float)Math.Cos(Math.Max(0, songTime) * 1.1 + motePhase[i]) * 12f);
            motes[i].color = new Color(glowColor.r, glowColor.g, glowColor.b,
                Mathf.Clamp01(0.12f + 0.2f * (0.5f + 0.5f * wave) + pulse * 0.25f * pulseStrength));
        }
        float reaction = songTime < 0 ? 0 : Mathf.Clamp01((float)(Math.Max(padFlashUntil[0], padFlashUntil[1]) - songTime) / 0.16f);
        potion.rectTransform.localScale = Vector3.one * (1f + reaction * 0.055f);
        potion.rectTransform.localRotation = Quaternion.Euler(0, 0, reaction * 4f);
        potion.color = Color.Lerp(new Color(0.65f, 0.6f, 0.75f), Color.white, Mathf.Clamp01(progress + quality));
        if (!hudDirty) return;
        comboText.text = combo > 1 ? "Серия ×" + combo : "";
        hudDirty = false;
    }

    private void StopMusic()
    {
        if (music == null) return;
        if (audio != null) audio.EndSession();
        else music.Stop();
        music = null;
    }

    public override void End()
    {
        base.End();
        base.SetPaused(false);
        StopMusic();
        if (view != null)
        {
            view.gameObject.SetActive(false);
            Destroy(view.gameObject);
            view = null;
        }
        notes.Clear();
        holds[0] = holds[1] = null;
        possibleWeight = judgedWeight = 0;
        resumeGate = dspStart = frozenTime = 0;
    }

    private void OnDestroy() => End();
}
