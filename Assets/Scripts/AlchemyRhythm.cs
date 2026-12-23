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

    private const float TargetY = -235;
    private const float SpawnY = 265;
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
    private TMP_Text scoreText;
    private TMP_Text comboText;
    private TMP_Text feedbackText;
    private TMP_Text countdownText;
    private TMP_Text progressText;
    private Image progressFill;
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
            foreach (var note in notes)
            {
                if (note.State != NoteState.Waiting || judgeTime - Input.LaneDelay[note.Lane] <= note.Start + difficulty.GoodWindow + 0.000001) continue;
                Judge(RhythmJudgement.Miss, note.Lane, false);
                if (note.Hold) Judge(RhythmJudgement.Miss, note.Lane, true);
                Resolve(note);
            }
            for (int lane = 0; lane < 2; lane++)
            {
                string action = lane == 0 ? "RhythmLeft" : "RhythmRight";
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
        }
        Render(songTime);
        if (songTime >= track.Clip.length && resolvedNotes == notes.Count) CompleteSong();
    }

    private void Press(int lane, double time)
    {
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
            closest.Head.color = AcademyUi.Gold;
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
        bool newBest = score > bestScore;
        if (newBest)
        {
            bestScore = score;
            PlayerPrefs.SetInt(scoreKey, score);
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
        string grade = !success ? "F" : Accuracy >= 0.95 ? "S" : Accuracy >= 0.9 ? "A" :
            Accuracy >= 0.8 ? "B" : Accuracy >= 0.7 ? "C" : "D";
        string statistics = track.Title + " / " + difficulty.DisplayName + "\n" +
            "Очки " + score.ToString("N0") + " / 1 000 000    Точность " + (Accuracy * 100).ToString("F2") + "%\n" +
            "Макс. комбо " + MaximumCombo + "    Рекорд " + bestScore.ToString("N0") + "\n" +
            "Perfect " + judgements[0] + "    Great " + judgements[1] + "    Good " + judgements[2] +
            "    Miss " + judgements[3] + "\n" +
            "Лишние нажатия " + wrongInputs + "    Ошибки отпускания " + missedReleases +
            "    Ноты " + resolvedNotes + "/" + notes.Count;
        Finish(success, (success ? "Зелье готово — оценка " : "Зелье не удалось — оценка ") + grade, statistics);
    }

    private void Fail(string reason)
    {
        if (completed || !Running) return;
        completed = true;
        StopMusic();
        Debug.LogWarning("Aetheria rhythm: " + reason, this);
        Finish(false, "Ритм-испытание недоступно", reason);
    }

    private static float LaneX(int lane) => lane == 0 ? -360 : -80;
    private Color LaneColor(int lane) => track.Theme == null
        ? (lane == 0 ? AcademyUi.Violet : AcademyUi.Cyan) : track.Theme.LaneColor(lane);

    private void BuildUi()
    {
        view = AcademyUi.Rect(Root, "Alchemy rhythm", Vector2.zero, new Vector2(1600, 900));
        view.SetSiblingIndex(1);
        AcademyUi.Image(view, "Moonlit laboratory", Vector2.zero, new Vector2(1600, 900), Color.white,
            AcademyUi.Illustration("academy_worlds", 180, 1, 892, 414));
        AcademyUi.Image(view, "Rhythm veil", Vector2.zero, new Vector2(1600, 900),
            track.Theme == null ? new Color(0.035f, 0.02f, 0.08f, 0.39f) : track.Theme.Veil * new Color(1, 1, 1, 0.65f));
        AcademyUi.Image(view, "Title shade", new Vector2(0, 381), new Vector2(1600, 138), new Color(0.06f, 0.035f, 0.13f, 0.8f));
        AcademyUi.Image(view, "Instructions shade", new Vector2(-290, -378), new Vector2(848, 110), new Color(0.06f, 0.035f, 0.13f, 0.84f));
        AcademyUi.Image(view, "Recipe frame", new Vector2(430, -56), new Vector2(536, 727), new Color(0.94f, 0.75f, 0.48f, 0.8f));
        AcademyUi.Image(view, "Recipe card", new Vector2(430, -56), new Vector2(530, 721), new Color(0.105f, 0.078f, 0.155f, 1));
        AcademyUi.Ring(view, new Vector2(435, -30), 351, new Color(0.89f, 0.68f, 1, 0.38f));
        AcademyUi.Ring(view, new Vector2(435, -30), 375, new Color(0.94f, 0.72f, 0.5f, 0.58f));
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4;
            AcademyUi.Diamond(view, new Vector2(435 + 169 * Mathf.Cos(angle), -30 + 169 * Mathf.Sin(angle)), 10, AcademyUi.Gold);
        }
        bool touch = AetherTouch.Active;
        AcademyUi.Text(view, track.Title, new Vector2(touch ? 60 : -280, 390), new Vector2(920, 70), 44, AcademyUi.Gold);
        AcademyUi.Text(view, difficulty.DisplayName + "  /  " + track.Bpm.ToString("0") + " BPM",
            new Vector2(touch ? 60 : -280, 336), new Vector2(850, 45), 25);
        AcademyUi.Image(view, "Lane border", new Vector2(-220, 0), new Vector2(634, 602), AcademyUi.Gold);
        AcademyUi.Image(view, "Lane panel", new Vector2(-220, 0), new Vector2(628, 596), new Color(0.105f, 0.078f, 0.155f, 1));
        for (int lane = 0; lane < 2; lane++)
        {
            float x = LaneX(lane);
            Color tint = LaneColor(lane);
            AcademyUi.Image(view, "Lane", new Vector2(x, 12), new Vector2(240, 554),
                new Color(tint.r * 0.16f, tint.g * 0.16f, tint.b * 0.16f, 0.9f));
            foreach (int side in new[] { -1, 1 })
            {
                var rail = new Color(tint.r, tint.g, tint.b, 0.48f);
                AcademyUi.Image(view, "Runic rail", new Vector2(x + side * 119, 12), new Vector2(3, 554), rail);
                for (int mark = -2; mark <= 2; mark++)
                    AcademyUi.Diamond(view, new Vector2(x + side * 119, mark * 110), 9, tint);
            }
            AcademyUi.Image(view, "Lane guide", new Vector2(x, 20), new Vector2(2, 512),
                new Color(tint.r, tint.g, tint.b, 0.2f));
            AcademyUi.Image(view, "Beat line", new Vector2(x, TargetY), new Vector2(220, 5), tint);
            AcademyUi.Image(view, "Target rim", new Vector2(x, TargetY), new Vector2(120, 120), AcademyUi.Gold, UiKit.Circle);
            AcademyUi.Image(view, "Target well", new Vector2(x, TargetY), new Vector2(110, 110), AcademyUi.Ink, UiKit.Circle);
            pads[lane] = AcademyUi.Image(view, "Target", new Vector2(x, TargetY), new Vector2(92, 92), tint, UiKit.Circle);
            AcademyUi.Text(view, lane == 0 ? "L" : "R", new Vector2(x, TargetY), new Vector2(80, 70), 36, AcademyUi.Ink);
        }
        noteArea = AcademyUi.Rect(view, "Falling notes", new Vector2(-220, 0), new Vector2(624, 588));
        noteArea.gameObject.AddComponent<RectMask2D>();
        glow = AcademyUi.Image(view, "Potion glow", new Vector2(435, -32), new Vector2(425, 425),
            new Color(0.5f, 0.3f, 1, 0.1f), AcademyUi.Halo);
        potion = AcademyUi.Image(view, "Potion", new Vector2(435, -30), new Vector2(260, 315), Color.white,
            AcademyUi.Sprite("potion_" + (track.Order % 10 + 1)));
        potion.preserveAspect = true;
        AcademyUi.Text(view, "ВАРКА ЗЕЛЬЯ", new Vector2(430, 260), new Vector2(490, 52), 30, AcademyUi.Gold);
        scoreText = AcademyUi.Text(view, "", new Vector2(430, 202), new Vector2(480, 65), 25);
        comboText = AcademyUi.Text(view, "", new Vector2(430, -239), new Vector2(480, 60), 30, AcademyUi.Gold);
        feedbackText = AcademyUi.Text(view, "", new Vector2(430, -292), new Vector2(490, 55), 33);
        progressFill = AcademyUi.Bar(view, new Vector2(430, -342), new Vector2(430, 15), AcademyUi.Violet);
        progressText = AcademyUi.Text(view, "", new Vector2(430, -377), new Vector2(470, 40), 22);
        countdownText = AcademyUi.Text(view, "", new Vector2(-220, 30), new Vector2(580, 180), 68, AcademyUi.Gold);
        AcademyUi.Text(view, AetherTouch.Active
            ? "Касание левой половины — левая дорожка, правой — правая.\nНажимайте у круга. Длинные ноты удерживайте до конца.\nПарные ноты — два одновременных касания."
            : "Слева: " + Input.Binding("RhythmLeft") + " / ЛКМ / LB · Справа: " +
            Input.Binding("RhythmRight") + " / ПКМ / RB\nНажимайте у круга. Длинные ноты удерживайте до конца.\nПарные ноты — два одновременных нажатия.",
            new Vector2(-290, -377), new Vector2(830, 95), 21);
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
            float radius = 96f + (i % 4) * 42f;
            moteBase[i] = new Vector2(435f + Mathf.Cos(angle) * radius, -30f + Mathf.Sin(angle) * radius * 0.8f);
            motePhase[i] = angle;
            var mote = AcademyUi.Image(view, "Aether mote", moteBase[i], new Vector2(i % 3 == 0 ? 22 : 13, i % 3 == 0 ? 22 : 13),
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
        AcademyUi.Ring(note.Visual, Vector2.zero, 81, Fade(AcademyUi.Gold));
        note.Head = AcademyUi.Image(note.Visual, "Approach note", Vector2.zero, new Vector2(62, 62), Fade(LaneColor(note.Lane)), UiKit.Circle);
        AcademyUi.Text(note.Visual, note.Hold ? "H" : note.Lane == 0 ? "L" : "R", Vector2.zero, new Vector2(60, 60), 26, AcademyUi.Ink);
        note.Visual.gameObject.SetActive(false);
    }

    private void Render(double songTime)
    {
        double judgeTime = songTime - Input.TimingOffset;
        float speed = (SpawnY - TargetY) / difficulty.ApproachSeconds;
        foreach (var note in notes)
        {
            if (note.State == NoteState.Done) continue;
            bool visible = note.Start - judgeTime <= difficulty.ApproachSeconds + 0.2;
            if (note.Visual.gameObject.activeSelf != visible) note.Visual.gameObject.SetActive(visible);
            if (!visible) continue;
            float headY = note.State == NoteState.Holding ? TargetY : TargetY + (float)(note.Start - judgeTime) * speed;
            note.Visual.anchoredPosition = new Vector2(LaneX(note.Lane) + 220, headY);
            if (note.Hold)
            {
                float tailY = TargetY + (float)(note.End - judgeTime) * speed;
                note.Tail.rectTransform.sizeDelta = new Vector2(18, Math.Max(1, tailY - headY));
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
        potion.rectTransform.anchoredPosition = new Vector2(435, -30 + 6f * Mathf.Sin((float)songTime * 2.4f));
        float progress = Mathf.Clamp01((float)(Math.Max(0, songTime) / track.Clip.length));
        AcademyUi.Fill(progressFill, progress);
        progressText.text = "Готовность зелья " + Mathf.RoundToInt(progress * 100) + "%";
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
        scoreText.text = "Очки " + Score.ToString("N0") + "    Рекорд " + bestScore.ToString("N0") +
            "\nТочность " + (Accuracy * 100).ToString("F1") + "%";
        comboText.text = "Комбо " + combo + "    Макс. " + MaximumCombo;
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
