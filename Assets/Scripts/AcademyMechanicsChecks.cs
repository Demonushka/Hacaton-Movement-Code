#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UIE = UnityEngine.UIElements;

public static class AcademyMechanicsChecks
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const float StepSeconds = 0.01f;

    private sealed class Preference
    {
        public string Key;
        public bool Exists;
        public bool Floating;
        public int Integer;
        public float Real;
    }

    private sealed class NoteEvent
    {
        public object Note;
        public double Time;
        public bool Release;
        public int Lane;
    }

    private sealed class Completion
    {
        public int Count;
        public TrialResult Result;

        public Completion(AcademyTrial trial)
        {
            trial.Completed += result => { Count++; Result = result; };
        }

        public void Check(TrailGame game, AcademyTrial trial, bool success)
        {
            Require(Count == 1 && !trial.Running && Result.Success == success, "Completion count/status");
            Require(game.Shell.CurrentPage == "Results", "Result page was not shown");
            CheckResults(game, Result);
        }
    }

    private sealed class ArenaFixture
    {
        public MagicArena Arena;
        public object First;
        public object Second;
        public Completion Completion;
        public IList Shots => Get<IList>(Arena, "shots");
        public IDictionary Spells => Get<IDictionary>(Arena, "spells");

        public ArenaFixture(TrailGame game)
        {
            Arena = Start<MagicArena>(game, 1, 1);
            Completion = new Completion(Arena);
            Position();
        }

        public void Position()
        {
            var fighters = Get<Array>(Arena, "fighters");
            First = fighters.GetValue(0);
            Second = fighters.GetValue(1);
            Set(First, "Position", new Vector2(-150, -180));
            Set(Second, "Position", new Vector2(150, -180));
            Set(First, "Aim", Vector2.right);
            Set(Second, "Aim", Vector2.left);
            Call(Arena, "Render");
        }

        public object Controls(int player, params string[] actions)
        {
            var type = typeof(MagicArena).GetNestedType("Controls", BindingFlags.NonPublic);
            Require(type != null, "Arena Controls type missing");
            object value = Activator.CreateInstance(type);
            Set(value, "Aim", player == 0 ? Vector2.right : Vector2.left);
            foreach (string action in actions) Set(value, action, true);
            return value;
        }

        public void Tick(object first = null, object second = null)
        {
            first = first ?? Controls(0);
            second = second ?? Controls(1);
            Call(Arena, "ApplyControls", First, first);
            Call(Arena, "ApplyControls", Second, second);
            Set(Arena, "elapsed", Get<float>(Arena, "elapsed") + StepSeconds);
            Call(Arena, "TickFighter", First, first, StepSeconds);
            Call(Arena, "TickFighter", Second, second, StepSeconds);
            Call(Arena, "SeparateFighters");
            Call(Arena, "TickShots", StepSeconds);
            Call(Arena, "TickEffects", StepSeconds);
        }

        public void Until(Func<bool> condition, string failure, object first = null, object second = null, int budget = 1000)
        {
            for (int i = 0; i < budget && !condition(); i++) Tick(first, second);
            Require(condition(), failure);
        }

        public SpellDefinition Spell(string key)
        {
            var spell = Spells[key] as SpellDefinition;
            Require(spell != null && spell.Key == key, "Actual spell missing: " + key);
            bool authored = false;
            foreach (var asset in Resources.LoadAll<SpellDefinition>("Spells")) authored |= ReferenceEquals(asset, spell);
            Require(authored, "Spell is not an authored Resources asset: " + key);
            return spell;
        }

        public void Cast(int player, string key, float charge = 0, object defenderControls = null)
        {
            object fighter = player == 0 ? First : Second;
            Require((bool)Call(Arena, "StartCast", fighter, Spell(key), charge), "Cast rejected: " + key);
            Until(() => Get<object>(fighter, "Pending") == null, "Windup did not release: " + key,
                player == 1 ? defenderControls : null, player == 0 ? defenderControls : null);
            Require(Get<int>(fighter, "Casts") > 0, "Cast did not execute");
        }

        public void Approach(object shot)
        {
            Until(() => (Get<Vector2>(Second, "Position") - Get<Vector2>(shot, "Position")).magnitude
                <= 26 + Get<float>(shot, "Radius") + Get<float>(shot, "Speed") * 0.07f,
                "Projectile did not approach defender");
            Require(Shots.Count == 1 && ReferenceEquals(Shots[0], shot) && Get<int>(First, "Hits") == 0,
                "Projectile hit before defensive input");
        }

        public void Unfinished()
        {
            Call(Arena, "CheckResult");
            Require(Completion.Count == 0 && Arena.Running, "Healthy duel finished prematurely");
            Call(Arena, "Render");
        }
    }

    public static void Run(TrailGame game)
    {
        Require(Application.isPlaying && game != null && game.Controls != null && game.Shell != null,
            "Run requires the initialized, playing TrailGame");
        Require(!game.Controls.Rebinding, "Finish rebinding before mechanics checks");
        var preferences = new List<Preference>();
        try
        {
            SnapshotRhythm(preferences);
            int rhythmVariants = UnityEngine.Resources.LoadAll<RhythmTrack>("Rhythm/Tracks").Length *
                UnityEngine.Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties").Length;
            for (int variant = 0; variant < rhythmVariants; variant++)
            {
                int selected = variant;
                Fixture(game, "rhythm perfect " + variant, () => RhythmPerfect(game, selected));
            }
            Fixture(game, "rhythm early release", () => RhythmEarlyRelease(game));
            Fixture(game, "rhythm missed chart", () => RhythmMisses(game));
            Fixture(game, "rhythm wrong input", () => RhythmWrongInput(game));
            for (int variant = 0; variant < 10; variant++)
            {
                int selected = variant;
                Fixture(game, "agility course " + variant, () => AgilityCourse(game, selected));
            }
            Fixture(game, "agility jump/support/recovery", () => AgilityMechanics(game));
            Fixture(game, "arena ordinary projectile", () => ArenaOrdinary(game));
            Fixture(game, "arena charge/cooldown", () => ArenaCharged(game));
            foreach (string sequence in new[] { "FFF", "IIF", "FIA" })
            {
                string selected = sequence;
                Fixture(game, "arena runes " + sequence, () => ArenaRunes(game, selected));
            }
            Fixture(game, "arena guard", () => ArenaGuard(game));
            Fixture(game, "arena parry ownership", () => ArenaParry(game));
            Fixture(game, "arena dash invulnerability", () => ArenaDash(game));
            Fixture(game, "arena knockout result", () => ArenaKnockout(game));
            Fixture(game, "audio integration", () => Audio(game, preferences));
            Debug.Log("Aetheria mechanics: every perfect rhythm chart, all cleared courses, local combat and the audio integration passed.");
        }
        finally
        {
            try { game.MainMenu(); }
            finally { Restore(preferences); }
        }
    }

    private static void Audio(TrailGame game, List<Preference> preferences)
    {
        Snapshot(preferences, "aetheria_volume", true);
        Snapshot(preferences, "aetheria_sfx", true);
        Snapshot(preferences, "aetheria_mute", false);
        Snapshot(preferences, "aetheria_offset", true);
        if (SystemInfo.graphicsDeviceName.IndexOf("VirtualBox", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Debug.Log("AETHERIA_MECHANICS_CHECKS_SKIPPED — no audio clock behind this display driver");
            return;
        }
        var audio = game.Audio != null ? game.Audio : AetheriaAudio.Ensure(game.Controls);
        Require(audio != null, "No single audio manager");
        game.MainMenu();
        Require(audio.ContextId == TrailGame.MenuContext, "Main menu has no music context");
        var music = audio.ActiveMusic;
        Require(music != null && music.clip != null, "Menu music is not loaded");
        Require(audio.MusicSourcesPlaying <= (audio.Fading ? 2 : 1), "Two unrelated background tracks play at the same time");
        var menuClip = music.clip;
        long position = music.timeSamples;
        float rate = menuClip.frequency;
        var nearLoopEnd = position >= (long)((audio.Current.LoopEnd - audio.Current.CrossfadeSeconds) * rate);
        game.Shell.ShowSettings();
        game.Shell.ShowTrials();
        Require(audio.ContextId == TrailGame.MenuContext, "A UI panel change switched the music context");
        Require(audio.ActiveMusic != null && audio.ActiveMusic.clip == menuClip, "Menu music changed while browsing menus");
        Require(nearLoopEnd || audio.ActiveMusic.timeSamples >= position, "Menu music rewound while browsing menus");
        game.StartTrial(1, 0);
        Require(audio.ContextId == TrailGame.ArenaContext, "The arena has no music of its own");
        game.MainMenu();
        Require(audio.ContextId == TrailGame.MenuContext, "Returning from the arena lost the menu music");
        game.StartTrial(2, 0);
        Require(audio.ContextId == TrailGame.AgilityContext, "The agility trial has no music of its own");
        game.MainMenu();
        var tracks = UnityEngine.Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        Require(tracks.Length >= 8, "The rhythm roster is missing potion charts");
        int themed = 0;
        foreach (var track in tracks)
        {
            Require(track.Clip != null, "Chart " + track.PreferenceId + " has no music");
            Require(track.TryGetChart(2, out var chart, out var error),
                "Chart " + track.PreferenceId + " is not playable: " + error);
            Require(chart.Length > 0, "Chart " + track.PreferenceId + " has no notes");
            if (track.Theme != null) themed++;
        }
        Require(themed >= 5, "Potion charts are missing individual visual themes");
        game.StartTrial(0, 0);
        Require(audio.Session != null && audio.Session.clip != null, "The rhythm trial did not take over playback");
        Require(audio.ContextId == null, "A background track keeps playing during a rhythm session");
        var sessionClip = audio.Session.clip;
        game.Pause();
        Require(audio.Paused, "Pause never reached the audio manager");
        Require(audio.Session.clip == sessionClip, "Pause discarded the rhythm track");
        game.Resume();
        Require(!audio.Paused, "Resume never reached the audio manager");
        Require(audio.Session.clip == sessionClip, "Resume reloaded a different rhythm track");
        game.MainMenu();
        Require(audio.Session == null || audio.Session.clip == null, "A finished rhythm session kept its clip");
        game.Controls.SetMuted(false);
        game.Controls.SetVolume(0.3f);
        game.Controls.SetSfxVolume(0.45f);
        Require(Mathf.Abs(audio.MusicGain - 0.3f) < 0.002f, "The music slider changes nothing");
        Require(Mathf.Abs(audio.SfxGain - 0.45f) < 0.002f, "The effects slider changes nothing");
        int played = audio.SfxPlayed;
        audio.PlaySfx("click");
        Require(audio.SfxPlayed > played, "The effects pool cannot play a sound");
        game.Controls.SetMuted(true);
        Require(audio.MusicGain <= 0f && audio.SfxGain <= 0f, "Mute leaves audio audible");
        game.Controls.SetMuted(false);
        Require(PlayerPrefs.GetFloat("aetheria_sfx") > 0.44f && PlayerPrefs.GetFloat("aetheria_volume") < 0.31f,
            "Audio settings do not persist");
        var library = UnityEngine.Resources.Load<MusicLibrary>("Audio/MusicLibrary");
        Require(library != null, "The music library asset is missing");
        foreach (string id in new[] { TrailGame.MenuContext, TrailGame.ArenaContext, TrailGame.AgilityContext })
        {
            var context = library.Find(id);
            Require(context != null && context.Seamless, id + " has no seamless loop configuration");
            Require(context.LoopEnd <= context.Clip.length + 0.02f && context.LoopStart < context.LoopEnd - 1f,
                id + " loop points fall outside the clip");
        }
    }

    private static void Fixture(TrailGame game, string name, Action check)
    {
        try
        {
            check();
            Debug.Log("Aetheria mechanics: " + name + " passed.");
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("Aetheria mechanics: " + name + " failed: " + exception.Message, exception);
        }
        finally
        {
            game.MainMenu();
            Require(game.ActiveTrial == null && game.Shell.CurrentPage == "Main menu", "Fixture cleanup failed");
        }
    }

    private static T Start<T>(TrailGame game, int mode, int variant) where T : AcademyTrial
    {
        game.StartTrial(mode, variant);
        var trial = game.ActiveTrial as T;
        Require(trial != null && trial.Running && !trial.Paused, "Trial failed to begin: " + mode + "/" + variant);
        trial.enabled = false;
        var root = Get<RectTransform>(trial, "Root");
        Require(root != null && root.GetComponentInParent<Canvas>() != null, "Real Academy UI root missing");
        Require(ReferenceEquals(Get<AetherInput>(trial, "Input"), game.Controls), "Trial is not using the game input");
        Require(root.GetComponentsInChildren<Image>(true).Length > 0 && root.GetComponentsInChildren<TMP_Text>(true).Length > 0,
            "Actual component UI missing");
        return trial;
    }

    private static void SnapshotRhythm(List<Preference> preferences)
    {
        var tracks = Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        Array.Sort(tracks, (a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) :
            string.CompareOrdinal(a.PreferenceId, b.PreferenceId));
        Require(tracks.Length >= 3, "Generate the actual three rhythm tracks before running checks");
        var difficulties = new RhythmDifficulty[3];
        foreach (var difficulty in Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties"))
        {
            Require(difficulty.Index >= 0 && difficulty.Index < 3 && difficulties[difficulty.Index] == null,
                "Duplicate/invalid rhythm difficulty index");
            difficulties[difficulty.Index] = difficulty;
        }
        var unique = new HashSet<string>(StringComparer.Ordinal);
        for (int track = 0; track < tracks.Length; track++)
            for (int difficulty = 0; difficulty < 3; difficulty++)
            {
                Require(difficulties[difficulty] != null, "Actual rhythm difficulty missing");
                string key = "aetheria_rhythm_best_" + Uri.EscapeDataString(tracks[track].PreferenceId) + "_" +
                    Uri.EscapeDataString(difficulties[difficulty].PreferenceId);
                Require(unique.Add(key), "Rhythm variants share a preference key");
                Snapshot(preferences, key, false);
                Snapshot(preferences, key + "_accuracy", true);
                Snapshot(preferences, key + "_combo", false);
            }
    }

    private static void Snapshot(List<Preference> preferences, string key, bool floating)
    {
        preferences.Add(new Preference
        {
            Key = key, Exists = PlayerPrefs.HasKey(key), Floating = floating,
            Integer = floating ? 0 : PlayerPrefs.GetInt(key), Real = floating ? PlayerPrefs.GetFloat(key) : 0
        });
    }

    private static void Restore(List<Preference> preferences)
    {
        foreach (var preference in preferences)
        {
            if (!preference.Exists) PlayerPrefs.DeleteKey(preference.Key);
            else if (preference.Floating) PlayerPrefs.SetFloat(preference.Key, preference.Real);
            else PlayerPrefs.SetInt(preference.Key, preference.Integer);
        }
        if (preferences.Count != 0) PlayerPrefs.Save();
    }

    private static AlchemyRhythm Rhythm(TrailGame game, int variant)
    {
        var trial = Start<AlchemyRhythm>(game, 0, variant);
        var track = Get<RhythmTrack>(trial, "track");
        var music = Get<AudioSource>(trial, "music");
        Require(track != null && music != null && music.clip == track.Clip && track.Clip.loadState == AudioDataLoadState.Loaded,
            "Real rhythm audio resource/source missing");
        music.Stop();
        GradeWindows(Get<RhythmDifficulty>(trial, "difficulty"));
        return trial;
    }

    private static void GradeWindows(RhythmDifficulty difficulty)
    {
        Require(difficulty != null && difficulty.Validate(out _), "Invalid difficulty resource");
        Require(difficulty.Grade(0) == RhythmJudgement.Perfect, "Zero error is not Perfect");
        double[] boundaries = { difficulty.PerfectWindow, difficulty.GreatWindow, difficulty.GoodWindow };
        for (int i = 0; i < boundaries.Length; i++)
        {
            double at = boundaries[i];
            RhythmJudgement expected = at <= difficulty.PerfectWindow + 0.000001 ? RhythmJudgement.Perfect :
                at <= difficulty.GreatWindow + 0.000001 ? RhythmJudgement.Great : RhythmJudgement.Good;
            Require(difficulty.Grade(at) == expected && difficulty.Grade(-at) == expected, "Inclusive Grade boundary " + i);
            double outside = at + 0.000002;
            expected = outside <= difficulty.PerfectWindow + 0.000001 ? RhythmJudgement.Perfect :
                outside <= difficulty.GreatWindow + 0.000001 ? RhythmJudgement.Great :
                outside <= difficulty.GoodWindow + 0.000001 ? RhythmJudgement.Good : RhythmJudgement.Miss;
            Require(difficulty.Grade(outside) == expected && difficulty.Grade(-outside) == expected, "Outside Grade boundary " + i);
        }
        Require(difficulty.Grade(double.NaN) == RhythmJudgement.Miss && difficulty.Grade(double.PositiveInfinity) == RhythmJudgement.Miss
            && difficulty.Grade(double.NegativeInfinity) == RhythmJudgement.Miss, "Nonfinite Grade input");
        Near(difficulty.Weight(RhythmJudgement.Perfect), 1, "Perfect weight");
        Near(difficulty.Weight(RhythmJudgement.Great), difficulty.GreatWeight, "Great weight");
        Near(difficulty.Weight(RhythmJudgement.Good), difficulty.GoodWeight, "Good weight");
        Near(difficulty.Weight(RhythmJudgement.Miss), 0, "Miss weight");
    }

    private static List<NoteEvent> Events(AlchemyRhythm trial)
    {
        var events = new List<NoteEvent>();
        foreach (object note in Get<IList>(trial, "notes"))
        {
            Require(Get<RectTransform>(note, "Visual") != null && Get<Image>(note, "Head") != null, "Real note visuals missing");
            int lane = Get<int>(note, "Lane");
            events.Add(new NoteEvent { Note = note, Lane = lane, Time = Get<double>(note, "Start") });
            if (Get<bool>(note, "Hold"))
                events.Add(new NoteEvent { Note = note, Lane = lane, Time = Get<double>(note, "End"), Release = true });
        }
        Require(events.Count > 0, "Rhythm chart is empty");
        events.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) :
            a.Release != b.Release ? (a.Release ? -1 : 1) : a.Lane.CompareTo(b.Lane));
        return events;
    }

    private static void Play(AlchemyRhythm trial, NoteEvent note)
    {
        if (note.Release)
        {
            Require(Get<object>(note.Note, "State").ToString() == "Holding", "Release did not follow a held head");
            Call(trial, "Release", note.Note, Get<RhythmDifficulty>(trial, "difficulty").Grade(0));
        }
        else Call(trial, "Press", note.Lane, note.Time);
        string state = Get<object>(note.Note, "State").ToString();
        Require(state == (!note.Release && Get<bool>(note.Note, "Hold") ? "Holding" : "Done"), "Exact-time event was not judged");
    }

    private static void Resolved(AlchemyRhythm trial)
    {
        var notes = Get<IList>(trial, "notes");
        Require(Get<int>(trial, "resolvedNotes") == notes.Count, "Chart did not resolve all notes");
        foreach (object note in notes)
            Require(Get<object>(note, "State").ToString() == "Done" && !Get<RectTransform>(note, "Visual").gameObject.activeSelf,
                "Resolved note remains active");
        foreach (object hold in Get<Array>(trial, "holds")) Require(hold == null, "Hold was not released");
    }

    private static void RhythmResult(TrailGame game, AlchemyRhythm trial, Completion completion)
    {
        bool success = trial.Accuracy >= Get<RhythmDifficulty>(trial, "difficulty").PassAccuracy;
        Call(trial, "CompleteSong");
        completion.Check(game, trial, success);
        var page = Results(game);
        Call(trial, "CompleteSong");
        Call(trial, "Update");
        completion.Check(game, trial, success);
        Require(Get<bool>(trial, "completed") && ReferenceEquals(page, Results(game)) && ResultsShown(game) == 1,
            "CompleteSong produced more than one result page");
    }

    private static void RhythmPerfect(TrailGame game, int variant)
    {
        var trial = Rhythm(game, variant);
        var completion = new Completion(trial);
        var events = Events(trial);
        Near(trial.Accuracy, 0, "Accuracy before first judgement");
        int judged = 0;
        foreach (var note in events)
        {
            Play(trial, note);
            judged++;
            Near(trial.Accuracy, 1, "Live perfect accuracy");
            Require(trial.Score == Mathf.RoundToInt((float)((double)judged / events.Count * 1000000)),
                "Live score must accumulate independently of accuracy");
            Call(trial, "Render", note.Time);
            string expected = "Точность " + 100.0.ToString("F1") + "%";
            Require(Get<TMP_Text>(trial, "scoreText").text.Contains(expected), "Live accuracy HUD");
        }
        Resolved(trial);
        Require(trial.Score == 1000000 && trial.MaximumCombo == events.Count && Get<int>(trial, "possibleWeight") == events.Count,
            "Perfect score/weighted maximum combo");
        Near(trial.Accuracy, 1, "Perfect accuracy");
        Near(Get<double>(trial, "earnedWeight"), events.Count, "Perfect earned weight");
        int[] judgements = Get<int[]>(trial, "judgements");
        Require(judgements[0] == events.Count && judgements[1] == 0 && judgements[2] == 0 && judgements[3] == 0
            && Get<int>(trial, "wrongInputs") == 0 && Get<int>(trial, "missedReleases") == 0, "Perfect chart judgement totals");
        RhythmResult(game, trial, completion);
    }

    private static void RhythmEarlyRelease(TrailGame game)
    {
        var trial = Rhythm(game, 2);
        var completion = new Completion(trial);
        var events = Events(trial);
        var difficulty = Get<RhythmDifficulty>(trial, "difficulty");
        object early = null;
        foreach (var note in events)
            if (!note.Release && Get<bool>(note.Note, "Hold") && Get<double>(note.Note, "End") - note.Time > difficulty.GoodWindow + 0.01)
            { early = note.Note; break; }
        Require(early != null, "Chart needs an actual hold longer than the miss window");
        foreach (var note in events)
        {
            if (ReferenceEquals(note.Note, early) && note.Release) continue;
            Play(trial, note);
            if (!ReferenceEquals(note.Note, early)) continue;
            var judgement = difficulty.Grade(note.Time - Get<double>(early, "End"));
            Require(judgement == RhythmJudgement.Miss, "Early release should miss");
            Call(trial, "Release", early, judgement);
            Require(Get<int>(trial, "missedReleases") == 1 && Get<int>(trial, "combo") == 0, "Early release did not break combo");
            Near(trial.Accuracy, 1 - 1.0 / Get<int>(trial, "judgedWeight"), "Live early-release accuracy");
        }
        Resolved(trial);
        Require(Get<int[]>(trial, "judgements")[3] == 1 && Get<int>(trial, "wrongInputs") == 0 && trial.MaximumCombo < events.Count,
            "Early release was not isolated");
        Near(trial.Accuracy, 1 - 1.0 / events.Count, "Early release accuracy");
        RhythmResult(game, trial, completion);
    }

    private static void RhythmMisses(TrailGame game)
    {
        var trial = Rhythm(game, 2);
        var completion = new Completion(trial);
        var events = Events(trial);
        var track = Get<RhythmTrack>(trial, "track");
        Set(trial, "dspStart", AudioSettings.dspTime - track.Clip.length - game.Controls.TimingOffset - 1.0);
        Call(trial, "Update");
        Resolved(trial);
        int holds = 0;
        foreach (var note in events) if (note.Release) holds++;
        Require(trial.Score == 0 && trial.MaximumCombo == 0 && Get<int[]>(trial, "judgements")[3] == events.Count
            && Get<int>(trial, "missedReleases") == holds && Get<int>(trial, "wrongInputs") == 0, "Missed chart statistics");
        Near(trial.Accuracy, 0, "Missed chart accuracy");
        completion.Check(game, trial, false);
        RhythmResult(game, trial, completion);
    }

    private static void RhythmWrongInput(TrailGame game)
    {
        var trial = Rhythm(game, 2);
        var completion = new Completion(trial);
        var events = Events(trial);
        var difficulty = Get<RhythmDifficulty>(trial, "difficulty");
        Call(trial, "Press", 0, events[0].Time - difficulty.GoodWindow - 1.0);
        Require(Get<int>(trial, "wrongInputs") == 1 && Get<int>(trial, "resolvedNotes") == 0 && Get<int>(trial, "combo") == 0,
            "Wrong input was accepted as a note");
        foreach (var note in events) Play(trial, note);
        Resolved(trial);
        Near(trial.Accuracy, Math.Max(0, 1 - (double)difficulty.WrongInputPenalty / events.Count), "Wrong-input penalty");
        Require(trial.Score == Mathf.RoundToInt((float)(trial.Accuracy * 1000000)) && trial.Score < 1000000
            && Get<int[]>(trial, "judgements")[0] == events.Count && Get<int>(trial, "missedReleases") == 0,
            "Wrong input changed note judgements or did not reduce score");
        RhythmResult(game, trial, completion);
    }

    private static Vector2 Center(AgilityRun run, int index)
    {
        object platform = Get<Array>(run, "pads").GetValue(index);
        return new Vector2(Get<float>(platform, "X") + Get<float>(platform, "W") * 0.5f, Get<float>(platform, "Y"));
    }

    private static float Steer(AgilityRun run, float target)
    {
        return Mathf.Clamp((7f * (target - run.WorldX) - 1.1f * run.VelocityX) / AgilityRun.MaxSpeed, -1f, 1f);
    }

    private static void Hop(AgilityRun run, int next)
    {
        Require(run.Active && run.Grounded && run.Platform == next - 1 && !run.Cleared, "Hop must begin on the preceding island");
        Vector2 target = Center(run, next);
        bool needsDouble = target.x - run.WorldX > 5f || target.y - run.WorldY > 1.05f;
        int jumps = run.Jumps, restarts = run.Restarts;
        run.Tick(StepSeconds, Steer(run, target.x), true, true);
        Require(!run.Grounded && run.Jumps == jumps + 1, "Ground jump did not leave support");
        bool doubled = false;
        for (int i = 0; i < 600 && !run.Grounded && !run.Cleared; i++)
        {
            bool second = needsDouble && !doubled && run.VelocityY <= 1.5f;
            run.Tick(StepSeconds, Steer(run, target.x), second, true);
            doubled |= second;
            Require(run.Restarts == restarts, "Automated hop fell or hit a trap: " + next + " at " + run.WorldX + "," + run.WorldY);
        }
        Require(run.Grounded && run.Platform == next, "Actual landing missing on island " + next + ": " + run.WorldX + "," + run.WorldY);
        Near(run.WorldY, target.y, "Landing height", 0.001);
        for (int i = 0; i < 250 && !run.Cleared && (Mathf.Abs(run.WorldX - target.x) > 0.12f || Mathf.Abs(run.VelocityX) > 0.3f); i++)
        {
            run.Tick(StepSeconds, Steer(run, target.x), false, false);
            Require(run.Grounded && run.Platform == next && run.Restarts == restarts, "Center braking left safe support");
        }
        Require(run.Cleared || Mathf.Abs(run.WorldX - target.x) <= 0.12f && Mathf.Abs(run.VelocityX) <= 0.3f, "Center braking did not settle");
        Require(run.Collected >= next && run.PlatformsReached == next + 1, "Landing did not collect/visit island " + next);
    }

    private static void AgilityCourse(TrailGame game, int variant)
    {
        var trial = Start<AgilityTrial>(game, 2, variant);
        var completion = new Completion(trial);
        var run = trial.Run;
        Require(run != null && run.Active && run.Grounded && run.Platform == 0, "Actual agility run missing");
        int checkpoint = 0, checkpointCount = 1, stride = variant < 5 ? 2 : 3;
        for (int next = 1; next < run.PlatformCount; next++)
        {
            Hop(run, next);
            if (next < run.PlatformCount - 1 && next % stride == 0) { checkpoint = next; checkpointCount++; }
            Require(run.CheckpointPlatform == checkpoint && run.CheckpointsReached == checkpointCount, "Checkpoint landing was not recorded");
        }
        Require(run.Cleared && run.Grounded && run.Platform == run.PlatformCount - 1 && run.Collected == run.Total
            && run.CheckpointsReached == run.CheckpointTotal && run.HazardHits == 0 && run.Falls == 0 && run.Restarts == 0,
            "Course was not physically cleared with all collectibles/checkpoints");
        Near(run.Progress, 1, "Cleared progress");
        Require(completion.Count == 0 && trial.Running, "Run bypassed trial completion");
        Call(trial, "Update");
        completion.Check(game, trial, true);
        var page = Results(game);
        Call(trial, "Update");
        completion.Check(game, trial, true);
        Require(ReferenceEquals(page, Results(game)) && ResultsShown(game) == 1, "Agility result repeated");
        Debug.Log("Aetheria mechanics: agility " + variant + " — " + run.Stats);
    }

    private static float JumpHeight(AgilityRun run, bool held, bool doubleJump)
    {
        float start = run.WorldY, peak = start;
        int jumps = run.Jumps, doubles = run.DoubleJumps;
        run.Tick(StepSeconds, 0, true, held);
        Require(!run.Grounded && run.Jumps == jumps + 1, "Variable jump did not start");
        bool second = false;
        for (int i = 0; i < 600 && !run.Grounded; i++)
        {
            bool press = doubleJump && !second && run.VelocityY <= 1f;
            run.Tick(StepSeconds, 0, press, held);
            peak = Mathf.Max(peak, run.WorldY);
            if (!press) continue;
            second = true;
            Require(run.DoubleJumps == doubles + 1 && run.Jumps == jumps + 2 && run.VelocityY > 10f && !run.JumpReady,
                "Double jump did not reset upward velocity/consume air jump");
            run.Tick(StepSeconds, 0, true, held);
            Require(run.Jumps == jumps + 2, "A third air jump was accepted");
        }
        Require(run.Grounded && run.Platform == 0 && run.JumpReady && (!doubleJump || second), "Jump did not land/replenish");
        return peak - start;
    }

    private static void AtCheckpoint(AgilityRun run, int collected, float elapsed, int restarts)
    {
        Require(run.Grounded && run.Platform == run.CheckpointPlatform && run.Restarts == restarts
            && run.Collected == collected && run.Elapsed >= elapsed && !run.Cleared, "Checkpoint recovery lost state");
        Near(run.WorldX, run.CheckpointPosition.x, "Checkpoint X", 0.001);
        Near(run.WorldY, run.CheckpointPosition.y, "Checkpoint Y", 0.001);
        Near(run.VelocityX, 0, "Checkpoint horizontal velocity");
        Near(run.VelocityY, 0, "Checkpoint vertical velocity");
        Require(run.ConsumeSnap(), "Recovery did not snap the actual camera");
    }

    private static void AgilityMechanics(TrailGame game)
    {
        var trial = Start<AgilityTrial>(game, 2, 0);
        var run = trial.Run;
        float full = JumpHeight(run, true, false);
        run.RestartAtCheckpoint();
        float shortJump = JumpHeight(run, false, false);
        Require(full > shortJump + 1f && shortJump > 0.4f, "Held jump is not higher than short tap");
        run.RestartAtCheckpoint();
        float doubled = JumpHeight(run, true, true);
        Require(doubled > full + 1.5f, "Double jump did not add height");
        int jumps = run.Jumps, falls = run.Falls, restarts = run.Restarts;
        float elapsed = run.Elapsed;
        for (int i = 0; i < 200 && run.Grounded; i++) run.Tick(StepSeconds, -1, false, false);
        Require(!run.Grounded && run.Jumps == jumps && run.WorldX < Center(run, 0).x, "Walking off support did not enter the air");
        float edgeY = run.WorldY;
        run.Tick(StepSeconds, -1, false, false);
        Require(run.WorldY < edgeY && run.VelocityY < 0, "Walking off an island hovered");
        for (int i = 0; i < 600 && run.Falls == falls; i++) run.Tick(StepSeconds, -1, false, false);
        Require(run.Falls == falls + 1 && run.HazardHits == 0 && trial.Running, "Fall recovery ended the trial or did not count");
        AtCheckpoint(run, 0, elapsed, restarts + 1);
        Hop(run, 1);
        int collected = run.Collected, hazards = run.HazardHits;
        restarts = run.Restarts;
        elapsed = run.Elapsed;
        for (int i = 0; i < 250 && run.HazardHits == hazards; i++) run.Tick(StepSeconds, 1, false, false);
        Require(run.HazardHits == hazards + 1 && run.Falls == falls + 1 && trial.Running, "Actual red-edge trap did not recover");
        AtCheckpoint(run, collected, elapsed, restarts + 1);
        Hop(run, 1);
        Require(run.Collected == collected, "Recovery duplicated a collectible");
        Hop(run, 2);
        Require(run.CheckpointPlatform == 2 && run.CheckpointsReached == 2, "Nonzero checkpoint was not earned");
        collected = run.Collected;
        elapsed = run.Elapsed;
        restarts = run.Restarts;
        run.Tick(StepSeconds, 1, false, false);
        run.RestartAtCheckpoint();
        AtCheckpoint(run, collected, elapsed, restarts + 1);
        Require(run.CheckpointPlatform == 2 && run.CheckpointsReached == 2 && trial.Running, "Manual restart lost the earned checkpoint");
        Debug.Log("Aetheria mechanics: jump heights " + shortJump.ToString("F2") + "/" + full.ToString("F2") + "/" + doubled.ToString("F2") + " — " + run.Stats);
    }

    private static void Damage(ArenaFixture fixture, object attacker, object target, float health, float damage)
    {
        fixture.Until(() => Get<float>(target, "Health") < health, "Real projectile did not damage HP");
        Near(Get<float>(target, "Health"), health - damage, "Projectile HP damage", 0.001);
        Near(Get<float>(attacker, "DamageDealt"), damage, "Damage attribution", 0.001);
        Require(Get<int>(attacker, "Hits") == 1 && Get<float>(target, "Invulnerable") > 0 && Get<float>(target, "Stun") > 0,
            "Hit counters/recovery did not update");
    }

    private static void ArenaOrdinary(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        float health = Get<float>(fixture.Second, "Health");
        var spell = fixture.Spell("Fireball");
        fixture.Cast(0, spell.Key);
        Require(fixture.Shots.Count == 1 && Get<int>(fixture.First, "Projectiles") == 1 && Get<int>(fixture.Shots[0], "Owner") == 0
            && ReferenceEquals(Get<SpellDefinition>(fixture.Shots[0], "Spell"), spell), "Ordinary shot creation/ownership");
        Near(Get<float>(fixture.Shots[0], "Damage"), spell.Damage, "Ordinary shot damage", 0.001);
        Damage(fixture, fixture.First, fixture.Second, health, spell.Damage);
        Require(fixture.Shots.Count == 0, "Damaging shot was not consumed");
        fixture.Unfinished();
    }

    private static void ArenaCharged(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        var spell = fixture.Spell("ChargedFireball");
        float health = Get<float>(fixture.Second, "Health");
        fixture.Tick(fixture.Controls(0, "SecondaryPressed", "SecondaryHeld"));
        Require(Get<bool>(fixture.First, "Charging") && fixture.Shots.Count == 0, "Secondary input did not begin charging");
        fixture.Until(() => Get<float>(fixture.First, "Charge") >= Mathf.Max(0.1f, spell.ChargeTime) - 0.00001f,
            "Held secondary did not fill charge", fixture.Controls(0, "SecondaryHeld"));
        Near(Get<float>(fixture.Second, "Health"), health, "Charging caused premature damage");
        fixture.Tick(fixture.Controls(0, "SecondaryReleased"));
        Require(!Get<bool>(fixture.First, "Charging") && ReferenceEquals(Get<object>(fixture.First, "Pending"), spell), "Release did not start charged windup");
        Near(Get<float>(fixture.First, "CastCharge"), 1, "Full cast charge", 0.0001);
        fixture.Until(() => fixture.Shots.Count == 1, "Charged cast did not create a real projectile");
        float damage = spell.Damage * Mathf.Max(1, spell.ChargedDamageMultiplier);
        Near(Get<float>(fixture.Shots[0], "Damage"), damage, "Charged shot damage", 0.001);
        Near(Get<float>(fixture.Shots[0], "Radius"), Mathf.Clamp(spell.Radius, 2, 100) * 1.25f, "Charged radius", 0.001);
        Require(damage > fixture.Spell("Fireball").Damage, "Charge is not stronger than ordinary fire");
        Damage(fixture, fixture.First, fixture.Second, health, damage);
        fixture.Until(() => Get<float>(fixture.First, "Recovery") <= 0, "Charged recovery did not end");
        var cooldowns = Get<IDictionary>(fixture.First, "Cooldowns");
        float cooldown = (float)cooldowns[spell.Key];
        Require(cooldown > 0 && Get<object>(fixture.First, "Pending") == null, "Charged spell needs an isolated cooldown window");
        int casts = Get<int>(fixture.First, "Casts"), projectiles = Get<int>(fixture.First, "Projectiles");
        Require(!(bool)Call(fixture.Arena, "StartCast", fixture.First, spell, 0f), "Cooldown accepted another cast");
        Require(Get<object>(fixture.First, "Pending") == null && Get<int>(fixture.First, "Casts") == casts
            && Get<int>(fixture.First, "Projectiles") == projectiles && (float)cooldowns[spell.Key] == cooldown, "Rejected cast changed simulation");
        fixture.Until(() => (float)cooldowns[spell.Key] <= 0, "Cooldown did not expire");
        Require((bool)Call(fixture.Arena, "StartCast", fixture.First, spell, 0f), "Expired cooldown still rejected cast");
        fixture.Unfinished();
    }

    private static void ArenaRunes(TrailGame game, string sequence)
    {
        var fixture = new ArenaFixture(game);
        int player = sequence == "IIF" ? 1 : 0;
        object caster = player == 0 ? fixture.First : fixture.Second;
        string key = sequence == "FFF" ? "FireBurst" : sequence == "IIF" ? "IceShield" : "ArcaneStrike";
        var spell = fixture.Spell(key);
        Require(spell.RuneSequence == sequence, "Actual rune spell mismatch");
        for (int i = 0; i < sequence.Length; i++)
        {
            string action = sequence[i] == 'F' ? "Fire" : sequence[i] == 'I' ? "Ice" : "Arcane";
            fixture.Tick(player == 0 ? fixture.Controls(0, action) : null, player == 1 ? fixture.Controls(1, action) : null);
            Require(Get<string>(caster, "Runes") == sequence.Substring(0, i + 1) && fixture.Shots.Count == 0, "Rune input sequence was not accumulated");
        }
        fixture.Tick(player == 0 ? fixture.Controls(0, "Primary") : null, player == 1 ? fixture.Controls(1, "Primary") : null);
        Require(Get<string>(caster, "Runes").Length == 0 && ReferenceEquals(Get<object>(caster, "Pending"), spell), "Primary did not consume rune combo");
        fixture.Until(() => Get<int>(caster, "Casts") == 1, "Rune windup did not release");
        Require(Get<int>(caster, "Combos") == 1, "Rune cast did not count combo");
        if (sequence == "IIF")
        {
            Near(Get<float>(caster, "Barrier"), Mathf.Max(1, spell.BarrierCapacity), "Ice barrier capacity", 0.001);
            Require(Get<float>(caster, "BarrierTime") > 0 && fixture.Shots.Count == 0, "Ice shield was not a real barrier");
            float barrier = Get<float>(caster, "Barrier"), health = Get<float>(caster, "Health");
            var attack = fixture.Spell("Fireball");
            fixture.Cast(0, attack.Key);
            fixture.Until(() => Get<int>(caster, "Blocks") == 1, "Ice barrier did not absorb actual shot");
            Near(Get<float>(caster, "Health"), health, "Ice barrier HP");
            Near(Get<float>(caster, "Barrier"), Mathf.Max(0, barrier - attack.Damage), "Barrier absorption", 0.001);
            Require(Get<int>(fixture.First, "Hits") == 0 && fixture.Shots.Count == 0, "Barrier leaked HP damage");
        }
        else
        {
            Require(fixture.Shots.Count == Mathf.Clamp(spell.ProjectileCount, 1, 9), "Rune projectile count");
            foreach (object shot in fixture.Shots)
                Require(Get<int>(shot, "Owner") == 0 && ReferenceEquals(Get<SpellDefinition>(shot, "Spell"), spell), "Rune projectile attribution");
            Damage(fixture, caster, fixture.Second, Get<float>(fixture.Second, "Health"), spell.Damage);
            if (sequence == "FIA")
            {
                Require(Get<float>(fixture.Second, "SlowTime") > 0, "Arcane strike did not slow target");
                Near(Get<float>(fixture.Second, "SlowFactor"), Mathf.Clamp(spell.SlowFactor, 0.2f, 1), "Arcane slow factor", 0.001);
            }
        }
        fixture.Unfinished();
    }

    private static void ArenaGuard(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        object guard = fixture.Controls(1, "Guard");
        for (int i = 0; i < 22; i++) fixture.Tick(null, guard);
        Require(Get<bool>(fixture.Second, "Guarding") && Get<float>(fixture.Second, "GuardAge") > 0.16f, "Guard did not outlast parry window");
        float health = Get<float>(fixture.Second, "Health"), energy = Get<float>(fixture.Second, "GuardEnergy");
        var spell = fixture.Spell("Fireball");
        fixture.Cast(0, spell.Key, 0, guard);
        fixture.Until(() => Get<int>(fixture.Second, "Blocks") == 1, "Facing guard did not block shot", null, guard);
        Near(Get<float>(fixture.Second, "Health"), health, "Blocked HP");
        Require(Get<float>(fixture.Second, "GuardEnergy") <= energy - spell.Damage * 1.4f && Get<int>(fixture.Second, "Parries") == 0
            && Get<int>(fixture.First, "Hits") == 0 && fixture.Shots.Count == 0, "Guard block did not consume shot/energy");
        fixture.Unfinished();
    }

    private static void ArenaParry(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        var spell = fixture.Spell("Fireball");
        float firstHealth = Get<float>(fixture.First, "Health"), secondHealth = Get<float>(fixture.Second, "Health");
        fixture.Cast(0, spell.Key);
        Require(fixture.Shots.Count == 1, "Parry requires the actual fireball");
        object shot = fixture.Shots[0];
        fixture.Approach(shot);
        fixture.Until(() => Get<int>(fixture.Second, "Parries") == 1, "Fresh facing guard did not parry", null, fixture.Controls(1, "Guard"), 30);
        Require(fixture.Shots.Count == 1 && ReferenceEquals(fixture.Shots[0], shot) && Get<int>(shot, "Owner") == 1
            && Get<int>(shot, "Reflections") == 1 && Get<Vector2>(shot, "Direction").x < -0.9f, "Parry did not reverse ownership/direction");
        Near(Get<float>(shot, "Damage"), spell.Damage * 1.15f, "Reflected damage", 0.001);
        Near(Get<float>(fixture.First, "Health"), firstHealth, "Premature reflected HP");
        Near(Get<float>(fixture.Second, "Health"), secondHealth, "Parried HP");
        Damage(fixture, fixture.Second, fixture.First, firstHealth, spell.Damage * 1.15f);
        Require(Get<int>(fixture.First, "Hits") == 0 && Get<int>(fixture.Second, "Blocks") == 0 && fixture.Shots.Count == 0,
            "Reflected shot retained original damage ownership");
        fixture.Unfinished();
    }

    private static void ArenaDash(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        float health = Get<float>(fixture.Second, "Health");
        fixture.Cast(0, "Fireball");
        Require(fixture.Shots.Count == 1, "Dash requires an incoming actual projectile");
        object shot = fixture.Shots[0];
        fixture.Approach(shot);
        fixture.Tick(null, fixture.Controls(1, "Dodge"));
        Require(Get<int>(fixture.Second, "Dodges") == 1 && Get<float>(fixture.Second, "DashTime") > 0
            && Get<float>(fixture.Second, "Invulnerable") > 0 && Get<float>(fixture.Second, "DashCooldown") > 0,
            "Dodge did not start invulnerable dash");
        fixture.Tick(null, fixture.Controls(1, "Dodge"));
        Require(Get<int>(fixture.Second, "Dodges") == 1, "Dash cooldown accepted repeated dodge");
        bool overlap = false;
        for (int i = 0; i < 30; i++)
        {
            if (fixture.Shots.Contains(shot) && Get<float>(fixture.Second, "Invulnerable") > 0 &&
                (Get<Vector2>(fixture.Second, "Position") - Get<Vector2>(shot, "Position")).magnitude <= 26 + Get<float>(shot, "Radius"))
                overlap = true;
            Near(Get<float>(fixture.Second, "Health"), health, "Invulnerable dash HP");
            fixture.Tick();
        }
        Require(overlap, "Dash only avoided spatially; no actual projectile/body overlap exercised invulnerability");
        fixture.Until(() => fixture.Shots.Count == 0, "Dodged projectile did not leave/expire");
        Near(Get<float>(fixture.Second, "Health"), health, "Dodged HP");
        Require(Get<int>(fixture.First, "Hits") == 0 && Get<float>(fixture.First, "DamageDealt") == 0, "Dash was credited as a hit");
        fixture.Unfinished();
    }

    private static void ArenaKnockout(TrailGame game)
    {
        var fixture = new ArenaFixture(game);
        float maximum = fixture.Arena.MaximumHealth;
        try
        {
            fixture.Arena.MaximumHealth = 1;
            fixture.Arena.Begin(1);
            fixture.Position();
            Near(Get<float>(fixture.First, "Health"), 1, "Begin maximum health");
            Near(Get<float>(fixture.Second, "Health"), 1, "Begin opponent maximum health");
            fixture.Cast(0, "Fireball");
            Damage(fixture, fixture.First, fixture.Second, 1, 1);
            Require(fixture.Completion.Count == 0, "KO bypassed CheckResult");
            Call(fixture.Arena, "CheckResult");
            fixture.Completion.Check(game, fixture.Arena, true);
            Require(Get<bool>(fixture.Arena, "local") && Get<float>(fixture.First, "Health") > 0 && Get<float>(fixture.Second, "Health") == 0
                && !string.IsNullOrWhiteSpace(fixture.Completion.Result.Title)
                && (fixture.Completion.Result.Statistics.Contains("Knockout") || fixture.Completion.Result.Statistics.Contains("Нокаут")),
                "Local KO result attribution");
            var page = Results(game);
            Call(fixture.Arena, "CheckResult");
            fixture.Completion.Check(game, fixture.Arena, true);
            Require(Get<bool>(fixture.Arena, "finished") && ReferenceEquals(page, Results(game)) && ResultsShown(game) == 1, "KO generated duplicate results");
        }
        finally { fixture.Arena.MaximumHealth = maximum; }
    }

    private static UIE.VisualElement Descendant(UIE.VisualElement scope, string elementName)
    {
        for (int i = 0; i < scope.childCount; i++)
        {
            var child = scope[i];
            if (child.name == elementName) return child;
            var found = Descendant(child, elementName);
            if (found != null) return found;
        }
        return null;
    }

    private static int CountButtons(UIE.VisualElement scope)
    {
        int total = 0;
        for (int i = 0; i < scope.childCount; i++)
        {
            if (scope[i] is UIE.Button) total++;
            total += CountButtons(scope[i]);
        }
        return total;
    }

    private static UIE.VisualElement Results(TrailGame game)
    {
        var root = game.Shell.Root;
        if (root == null) return null;
        var screen = Descendant(root, "result-root");
        if (screen == null || screen.resolvedStyle.display == UIE.DisplayStyle.None) return null;
        return screen;
    }

    private static int ResultsShown(TrailGame game)
    {
        var root = game.Shell.Root;
        if (root == null) return 0;
        int total = 0;
        for (int i = 0; i < root.childCount; i++)
        {
            var child = root[i];
            if (child.name == "result-root" && child.resolvedStyle.display != UIE.DisplayStyle.None) total++;
        }
        return total;
    }

    private static void CheckResults(TrailGame game, TrialResult result)
    {
        var screen = Results(game);
        Require(screen != null, "Result UI is inactive");
        Require(CountButtons(screen) == 3, "Result navigation is missing");
        Require(Descendant(screen, "result-retry") != null && Descendant(screen, "result-back") != null, "Result navigation is missing");
        var title = Descendant(screen, "result-title") as UIE.Label;
        var body = Descendant(screen, "result-body") as UIE.Label;
        Require(title != null && title.text == result.Title, "Actual result title is missing");
        Require(body != null && (body.text ?? "").Contains(result.Statistics ?? ""), "Actual result statistics are missing");
    }

    private static FieldInfo Field(object value, string name)
    {
        for (Type type = value.GetType(); type != null; type = type.BaseType)
        {
            var field = type.GetField(name, Members | BindingFlags.DeclaredOnly);
            if (field != null) return field;
        }
        throw new MissingFieldException(value.GetType().FullName, name);
    }

    private static T Get<T>(object value, string name) => (T)Field(value, name).GetValue(value);
    private static void Set(object value, string name, object field) => Field(value, name).SetValue(value, field);

    private static object Call(object value, string name, params object[] arguments)
    {
        MethodInfo method = null;
        for (Type type = value.GetType(); type != null && method == null; type = type.BaseType)
            method = type.GetMethod(name, Members | BindingFlags.DeclaredOnly);
        if (method == null) throw new MissingMethodException(value.GetType().FullName, name);
        try { return method.Invoke(value, arguments); }
        catch (TargetInvocationException exception)
        {
            if (exception.InnerException == null) throw;
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static void Near(double actual, double expected, string message, double tolerance = 0.000000001)
    {
        Require(!double.IsNaN(actual) && !double.IsInfinity(actual) && Math.Abs(actual - expected) <= tolerance,
            message + ": expected " + expected + ", got " + actual);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
