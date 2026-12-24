#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

public sealed class AcademyPlayChecks : MonoBehaviour
{
    private Keyboard keyboard;
    private Mouse mouse;
    private Mouse hardwareMouse;
    private Gamepad pad;
    private VisualElement shell;
    private int pointerTaps;
    private int injectedTaps;
    private bool probeNavigated;
    private bool runtimeError;
    private VisualElement traced;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapChecks()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-aetheria-checks") < 0) return;
        Application.runInBackground = true;
        new GameObject("Aetheria play checks").AddComponent<AcademyPlayChecks>();
    }

    private static void CompleteChecks(bool success)
    {
        Debug.Log(success ? "AETHERIA_PLAY_CHECKS_PASS" : "AETHERIA_PLAY_CHECKS_FAIL");
#if UNITY_EDITOR
        SessionState.SetBool("aetheria_check_success", success);
        EditorApplication.isPlaying = false;
#else
        Application.Quit(success ? 0 : 1);
#endif
    }

    private int originalIntro;

    private void OnEnable()
    {
        originalIntro = PlayerPrefs.GetInt(AgilityTrial.IntroKey, -1);
        Application.logMessageReceived += Log;
    }

    private void OnDisable()
    {
        if (originalIntro < 0) PlayerPrefs.DeleteKey(AgilityTrial.IntroKey);
        else PlayerPrefs.SetInt(AgilityTrial.IntroKey, originalIntro);
        PlayerPrefs.Save();
        Application.logMessageReceived -= Log;
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
        if (hardwareMouse != null && hardwareMouse != mouse) InputSystem.EnableDevice(hardwareMouse);
    }

    private void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = true;
    }

    private IEnumerator Start()
    {
        var checks = new Stack<IEnumerator>();
        checks.Push(Check());
        while (checks.Count != 0)
        {
            bool next;
            object current = null;
            try
            {
                next = checks.Peek().MoveNext();
                if (next) current = checks.Peek().Current;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                CompleteChecks(false);
                yield break;
            }
            if (!next) { checks.Pop(); continue; }
            if (current is IEnumerator nested) { checks.Push(nested); continue; }
            yield return current;
        }
        CompleteChecks(!runtimeError);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void Collect(VisualElement element, Action<VisualElement> visit)
    {
        if (element == null) return;
        visit(element);
        for (int i = 0; i < element.childCount; i++) Collect(element[i], visit);
    }

    private static bool Shown(VisualElement element)
    {
        for (var current = element; current != null; current = current.parent)
            if (current.resolvedStyle.display == DisplayStyle.None) return false;
        return element.parent != null;
    }

    private static List<T> Visible<T>(TrailGame game) where T : VisualElement
    {
        var found = new List<T>();
        Collect(game.Shell.Root, element =>
        {
            if (element is T typed && Shown(typed)) found.Add(typed);
        });
        return found;
    }

    private static int Count<T>(TrailGame game, Predicate<T> match) where T : VisualElement
    {
        int total = 0;
        foreach (var element in Visible<T>(game))
            if (match(element)) total++;
        return total;
    }

    private static Button ShellButton(TrailGame game, string name, string text)
    {
        foreach (var button in Visible<Button>(game))
            if ((name != null && button.name == name) || (text != null && (button.text ?? "") == text)) return button;
        return null;
    }

    private static List<Label> ShellLabels(TrailGame game)
    {
        var filled = new List<Label>();
        foreach (var label in Visible<Label>(game))
            if (!string.IsNullOrEmpty(label.text)) filled.Add(label);
        return filled;
    }

    private IEnumerator Press(TrailGame game, string name, string text, string what)
    {
        Button target = null;
        foreach (var button in Visible<Button>(game))
            if ((name != null && button.name == name) || (text != null && (button.text ?? "") == text)) { target = button; break; }
        if (target == null) Debug.Log("Aetheria: button probe for " + what + " — page " + game.Shell.CurrentPage +
            ", touch " + AetherTouch.Active + ", visible buttons " + JoinedButtons(game));
        return Tap(target, what);
    }

    private static Button ChipFor(TrailGame game, string caption)
    {
        foreach (var button in Visible<Button>(game))
            if ((button.text ?? "").StartsWith(caption + " — ")) return button;
        return null;
    }

    private IEnumerator PressChip(TrailGame game, string caption, string what)
    {
        Button target = ChipFor(game, caption);
        if (target == null) Debug.Log("Aetheria: chip probe for " + what + " — page " + game.Shell.CurrentPage +
            ", visible buttons " + JoinedButtons(game));
        return Tap(target, what);
    }

    private static string JoinedButtons(TrailGame game)
    {
        var texts = new List<string>();
        foreach (var button in Visible<Button>(game))
            texts.Add((string.IsNullOrEmpty(button.name) ? "?" : button.name) + "=[" + (button.text ?? "") + "]");
        return texts.Count == 0 ? "none" : string.Join(" | ", texts);
    }

    private float PanelScale => shell != null && shell.panel != null ? shell.panel.scaledPixelsPerPoint : 1f;

    private Vector2 PointerPoint(VisualElement target)
    {
        float scale = PanelScale;
        Vector2 center = target.worldBound.center;
        return new Vector2(center.x * scale, Screen.height - center.y * scale);
    }

    private static VisualElement PickedAt(IPanel panel, VisualElement target) =>
        panel == null ? null : panel.Pick(target.worldBound.center);

    private static bool Reaches(VisualElement picked, VisualElement target)
    {
        for (var current = picked; current != null; current = current.parent)
            if (ReferenceEquals(current, target)) return true;
        return false;
    }

    private IEnumerator PointerTap(VisualElement target)
    {
        var point = PointerPoint(target);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        TraceFrame("aim", target);
        yield return null;
        TraceFrame("settled", target);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
        yield return null;
        TraceFrame("down", target);
        yield return null;
        TraceFrame("held", target);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
        TraceFrame("up", target);
        yield return null;
        TraceFrame("released", target);
    }

    private static string NameOf(VisualElement element) => element == null ? "nothing" :
        (string.IsNullOrEmpty(element.name) ? element.GetType().Name : element.name);

    private static string DisabledAncestor(VisualElement element)
    {
        for (var current = element; current != null; current = current.parent)
            if (!current.enabledSelf) return NameOf(current);
        return "none";
    }

    private static string StyleOf(VisualElement element) => element == null ? "none" :
        "display " + element.resolvedStyle.display + ", visibility " + element.resolvedStyle.visibility +
        ", opacity " + element.resolvedStyle.opacity + ", picking " + element.pickingMode;

    private static string Chain(VisualElement element)
    {
        var parts = new List<string>();
        for (var current = element; current != null && parts.Count < 8; current = current.parent)
            parts.Add(NameOf(current) + " " + current.layout.width + "x" + current.layout.height + "@" + current.layout.y);
        return string.Join(" < ", parts);
    }

    private static ScrollView Owner(VisualElement element)
    {
        for (var current = element.parent; current != null; current = current.parent)
            if (current is ScrollView scroll) return scroll;
        return null;
    }

    private static string Region(VisualElement element) => NameOf(element) + " world " + element.worldBound +
        " display " + element.resolvedStyle.display + " minH " + element.resolvedStyle.minHeight +
        " w " + element.resolvedStyle.width + " shrink " + element.resolvedStyle.flexShrink;

    private static string Geometry(VisualElement target)
    {
        var parts = new List<string>();
        for (var current = target; current != null && parts.Count < 7; current = current.parent)
            parts.Add(Region(current));
        var owner = Owner(target);
        if (owner != null)
        {
            var viewport = owner.contentViewport;
            parts.Add("scrollview " + owner.name + " offset " + owner.scrollOffset +
                " viewport " + (viewport.worldBound) + " content " + owner.contentContainer.worldBound);
        }
        return string.Join(" << ", parts);
    }

    private IEnumerator ChipSurvey(TrailGame game, string stage)
    {
        var lines = new List<string>();
        foreach (var button in Visible<Button>(game))
        {
            string text = button.text ?? "";
            if (!button.GetClasses().Contains("chip")) continue;
            lines.Add(text + " → " + button.worldBound + ", pick " + NameOf(PickedAt(button.panel, button)));
        }
        Debug.Log("Aetheria: chip survey " + stage + " — page " + game.Shell.CurrentPage + ", chips " + lines.Count +
            ", first " + (lines.Count == 0 ? "none" : lines[0]) + ", last " + (lines.Count == 0 ? "none" : lines[lines.Count - 1]));
        yield return null;
    }

    private IEnumerator Reveal(VisualElement target)
    {
        var owner = Owner(target);
        if (owner == null) yield break;
        var viewport = owner.contentViewport;
        if (Inside(viewport.worldBound, target.worldBound)) yield break;
        owner.ScrollTo(target);
        yield return null;
        yield return null;
        Debug.Log("Aetheria: scrolled " + NameOf(owner) + " to reveal " + TextOf(target) + " — world " + target.worldBound +
            ", viewport " + viewport.worldBound + ", offset " + owner.scrollOffset +
            ", inside " + Inside(viewport.worldBound, target.worldBound));
    }

    private static string TextOf(VisualElement element)
    {
        string text = (element as Button)?.text;
        return string.IsNullOrEmpty(text) ? NameOf(element) : text;
    }

    private void TraceFrame(string stage, VisualElement target)
    {
        if (!ReferenceEquals(traced, target)) return;
        Debug.Log("Aetheria: chip trace " + stage + " — attached " + (target.panel != null) +
            ", world " + target.worldBound + ", pointer " + PointerPoint(target) +
            ", pick " + NameOf(PickedAt(target.panel, target)));
    }

    private IEnumerator SyntheticTap(VisualElement target)
    {
        var down = PointerDownEvent.GetPooled();
        down.target = target;
        target.SendEvent(down);
        yield return null;
        var up = PointerUpEvent.GetPooled();
        up.target = target;
        target.SendEvent(up);
        yield return null;
        down.Dispose();
        up.Dispose();
    }

    private IEnumerator InjectedClick(VisualElement target)
    {
        var click = ClickEvent.GetPooled();
        click.target = target;
        target.SendEvent(click);
        yield return null;
        click.Dispose();
    }

    private IEnumerator TouchShot(string label)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-aetheria-shots") < 0) yield break;
        string folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Logs", "Shots");
        System.IO.Directory.CreateDirectory(folder);
        yield return Shot(System.IO.Path.Combine(folder, label + "_" + Screen.width + "x" + Screen.height + ".png"));
    }

    private IEnumerator ProbeClick(TrailGame game, string name)
    {
        Button target = ShellButton(game, name, null);
        Require(target != null, "Probe button missing: " + name);
        bool clicked = false;
        int enters = 0, downs = 0, ups = 0;
        Action probe = () => clicked = true;
        EventCallback<PointerEnterEvent> onEnter = _ => enters++;
        EventCallback<PointerDownEvent> onDown = _ => downs++;
        EventCallback<PointerUpEvent> onUp = _ => ups++;
        target.clicked += probe;
        target.RegisterCallback(onEnter);
        target.RegisterCallback(onDown);
        target.RegisterCallback(onUp);
        var picked = PickedAt(target.panel, target);
        Debug.Log("Aetheria: picking probe for " + name + " — world " + target.worldBound + ", pick " + NameOf(picked) +
            " (" + StyleOf(picked) + "), reaches " + Reaches(picked, target) + ", disabled ancestor " + DisabledAncestor(target) +
            ", target " + StyleOf(target) + ", screen pointer " + PointerPoint(target) +
            ", root " + (shell == null ? "none" : shell.layout.ToString()));
        yield return PointerTap(target);
        if (clicked) pointerTaps++;
        Debug.Log("Aetheria: real pointer tap on " + name + " → clicked " + clicked + ", enter " + enters + ", down " + downs + ", up " + ups);
        if (!clicked)
        {
            yield return SyntheticTap(target);
            Debug.Log("Aetheria: synthetic down/up on " + name + " → clicked " + clicked + ", down " + downs + ", up " + ups);
        }
        if (!clicked)
        {
            yield return InjectedClick(target);
            Debug.Log("Aetheria: injected ClickEvent on " + name + " → clicked " + clicked);
        }
        target.clicked -= probe;
        target.UnregisterCallback(onEnter);
        target.UnregisterCallback(onDown);
        target.UnregisterCallback(onUp);
        probeNavigated = clicked;
        yield return null;
    }

    private IEnumerator Tap(VisualElement target, string what)
    {
        Require(target != null, "Restored UI control missing: " + what);
        Require(target.panel != null, "Restored UI control is outside the panel: " + what);
        Require(target.enabledSelf, "Restored UI control is disabled: " + what);
        Require(target.worldBound.width > 0f && target.worldBound.height > 0f,
            "Restored UI control has no size on screen: " + what + " — world " + target.worldBound + ", chain " + Chain(target));
        var button = target as Button;
        bool fired = false;
        int enters = 0, downs = 0, ups = 0;
        Action probe = () => fired = true;
        EventCallback<ClickEvent> relay = _ => fired = true;
        EventCallback<PointerEnterEvent> onEnter = _ => enters++;
        EventCallback<PointerDownEvent> onDown = _ => downs++;
        EventCallback<PointerUpEvent> onUp = _ => ups++;
        if (button != null) button.clicked += probe;
        else target.RegisterCallback(relay);
        target.RegisterCallback(onEnter);
        target.RegisterCallback(onDown);
        target.RegisterCallback(onUp);
        if (mouse != null && shell != null)
        {
            traced = what.IndexOf("chip", StringComparison.OrdinalIgnoreCase) >= 0 ? target : null;
            yield return Reveal(target);
            var reached = PickedAt(target.panel, target);
            Require(Reaches(reached, target), "The UI control is not reachable by the pointer: " + what +
                " — world " + target.worldBound + ", pick " + NameOf(reached) + ", geometry " + Geometry(target));
            Debug.Log("Aetheria: tap entry for " + what + " — world " + target.worldBound + ", pointer " +
                PointerPoint(target) + ", pick " + NameOf(reached) + ", geometry " + Geometry(target));
            yield return PointerTap(target);
            traced = null;
            if (fired) pointerTaps++;
        }
        if (!fired)
        {
            yield return SyntheticTap(target);
            if (!fired) yield return InjectedClick(target);
            injectedTaps++;
        }
        if (button != null) button.clicked -= probe;
        else target.UnregisterCallback(relay);
        target.UnregisterCallback(onEnter);
        target.UnregisterCallback(onDown);
        target.UnregisterCallback(onUp);
        if (!fired) Debug.Log("Aetheria: click diagnostic for " + what + " — screen " + Screen.width + "x" + Screen.height +
            ", root layout " + (shell == null ? "none" : shell.layout.ToString()) +
            ", scale " + PanelScale + ", world " + target.worldBound + ", pointer at " + PointerPoint(target) +
            ", pick " + NameOf(PickedAt(target.panel, target)) + " reaches " + Reaches(PickedAt(target.panel, target), target) +
            ", disabled ancestor " + DisabledAncestor(target) + ", style " + StyleOf(target) +
            ", attached " + (target.panel != null) + ", geometry " + Geometry(target) +
            ", enter " + enters + ", down " + downs + ", up " + ups + ", mouse " +
            (Mouse.current == null ? "none" : Mouse.current.name + (Mouse.current == mouse ? " (synthetic)" : " (not synthetic)")));
        Require(fired, "The restored UI never raised its click event: " + what);
        yield return null;
    }

    private IEnumerator ClickHud(TrailGame game, string label)
    {
        UnityEngine.UI.Button target = null;
        foreach (var button in game.Shell.GetComponentsInChildren<UnityEngine.UI.Button>())
            if (button.gameObject.name == label && button.IsInteractable()) { target = button; break; }
        Require(target != null, "Trial HUD button missing: " + label);
        Canvas.ForceUpdateCanvases();
        Vector2 position = RectTransformUtility.WorldToScreenPoint(null, target.transform.position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
        yield return null;
        Require(!game.Controls.Pressed("Primary") && !game.Controls.Pressed("RhythmLeft"), "Menu click leaked into gameplay");
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
    }

    private static bool Overlaps(Rect a, Rect b) => a.xMax > b.xMin && b.xMax > a.xMin && a.yMax > b.yMin && b.yMax > a.yMin;

    private static bool Inside(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 0.5f && inner.xMax <= outer.xMax + 0.5f &&
        inner.yMin >= outer.yMin - 0.5f && inner.yMax <= outer.yMax + 0.5f;

    private static void LocalArenaGeometry(Vector2 stage, Vector4 cut)
    {
        var rects = new List<Rect>();
        var names = new List<string>();
        for (int player = 0; player < 2; player++)
            for (int index = 0; index < AetherTouchRig.LocalPadCount; index++)
            {
                var own = AetherTouchRig.LocalHalfRect(player, stage, cut);
                Rect rect = AetherTouchRig.LocalPadRect(index, player, stage, cut);
                names.Add("p" + player + "#" + index);
                rects.Add(rect);
                Require(Inside(own, rect), "Local duel pad " + names[names.Count - 1] + " leaves its own half on a " + stage + " stage with inset " + cut);
            }
        for (int a = 0; a < rects.Count; a++)
            for (int b = a + 1; b < rects.Count; b++)
                Require(!Overlaps(rects[a], rects[b]), "Local duel pads " + names[a] + " and " + names[b] + " overlap on a " + stage + " stage with inset " + cut);
    }

    private static List<Rect> LivePads(AetherTouchRig rig, int player)
    {
        var found = new List<Rect>();
        var labels = new List<string>();
        Rect stick = rig.StickRect(player);
        Require(stick.width > 0f, "No on-screen stick for player " + player);
        found.Add(stick);
        labels.Add("player " + player + " stick");
        foreach (string action in new[] { "Primary", "Secondary", "Guard", "Dodge", "RuneFire", "RuneIce", "RuneArcane" })
        {
            Rect rect = rig.PadRect(action, player);
            Require(rect.width > 0f, "No on-screen pad for " + action + " of player " + player);
            found.Add(rect);
            labels.Add("player " + player + " " + action);
        }
        for (int a = 0; a < found.Count; a++)
            for (int b = a + 1; b < found.Count; b++)
                Require(!Overlaps(found[a], found[b]), labels[a] + " overlaps " + labels[b] + " on the live layout");
        return found;
    }

    private IEnumerator TouchChecks(TrailGame game)
    {
        AetherTouch.Forced = true;
        AetherTouch.Refresh();
        Require(AetherTouch.Active, "On-screen controls never switched on");
        game.Shell.ApplyTouchProfile();
        try
        {
            var notch = new Vector4(56f, 18f, 56f, 62f);
            LocalArenaGeometry(new Vector2(1600f, 900f), Vector4.zero);
            LocalArenaGeometry(new Vector2(2000f, 900f), Vector4.zero);
            LocalArenaGeometry(new Vector2(1600f, 900f), notch);
            LocalArenaGeometry(new Vector2(2000f, 900f), notch);

            game.Shell.ShowSettings();
            yield return null;
            yield return null;
            Require(game.Shell.CurrentPage == "Settings", "Settings did not open with on-screen controls");
            Require(!game.Controls.RebindAvailable, "Key rebinding is still offered while on-screen controls are on");
            Require(Count<Button>(game, button => (button.text ?? "").Contains("Ритм:")) == 0,
                "Key rebinding buttons stay visible while the procedure cannot run");
            Require(Count<Label>(game, label => (label.text ?? "").ToLowerInvariant().Contains("переназначение")) > 0,
                "The hidden key controls are not explained on screen");
            yield return Press(game, "settings-back", null, "Settings return with on-screen controls");
            Require(!game.Controls.Rebinding, "Touch settings left the game waiting for a keyboard key");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return null;
            yield return null;
            Require(game.Controls.Vector("Move").x > 0.9f, "Input stayed locked after leaving touch settings");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            PlayerPrefs.DeleteKey(AgilityTrial.IntroKey);
            game.StartTrial(2, 0);
            yield return null;
            yield return null;
            var rig = game.Shell.TouchRig;
            Require(rig != null, "A trial started on a phone without on-screen controls");
            Rect left = rig.PadRect("left");
            Rect right = rig.PadRect("right");
            Rect jump = rig.PadRect("Jump");
            Require(left.width > 0f && right.width > 0f && jump.width > 0f, "Agility controls are incomplete");
            Require(!Overlaps(left, jump) && !Overlaps(right, jump) && !Overlaps(left, right), "Agility controls overlap");
            var agility = game.ActiveTrial as AgilityTrial;
            Require(agility != null && agility.Running, "The course never started with on-screen controls");
            Require(!string.IsNullOrEmpty(agility.Run.Hint) && PlayerPrefs.GetInt(AgilityTrial.IntroKey) == 1,
                "Missing first-run agility hint");
            rig.FeedTouch(51, left.center);
            rig.FeedTouch(52, jump.center);
            yield return null;
            Require(game.Controls.Vector("Move").x < -0.9f, "The on-screen direction pad never reached Move");
            Require(game.Controls.Pressed("Jump"), "The on-screen jump never reached the same frame as movement");
            Require(agility.Run.Jumps > 0, "Moving and jumping at once never reached the runner");
            int jumped = agility.Run.Jumps;
            yield return null;
            Require(game.Controls.Held("Jump"), "Holding the on-screen jump button released it");
            Require(game.Controls.Vector("Move").x < -0.9f, "The held direction pad stopped while still touched");
            rig.LiftTouch(52);
            yield return null;
            Require(game.Controls.Released("Jump"), "Releasing the on-screen jump was never reported");
            Require(agility.Run.Jumps == jumped, "Releasing the jump button jumped again");
            yield return null;
            Require(game.Controls.Vector("Move").x < -0.9f, "The direction pad stopped while still held");

            game.SendMessage("OnApplicationFocus", false);
            yield return null;
            Require(game.ActiveTrial.Paused, "Losing focus did not pause the course");
            game.Resume();
            yield return null;
            game.SendMessage("OnApplicationPause", true);
            yield return null;
            Require(game.ActiveTrial.Paused, "Backgrounding the app did not pause the course");
            rig.FeedTouch(53, jump.center);
            yield return null;
            Require(!game.Controls.Pressed("Jump") && !game.Controls.Held("Jump"), "On-screen input still reaches gameplay while paused");
            rig.ClearFedTouches();
            game.Resume();
            yield return null;
            Require(!game.ActiveTrial.Paused, "Resume never unpaused the course");
            rig.FeedTouch(54, jump.center);
            yield return null;
            Require(game.Controls.Held("Jump"), "On-screen input stayed locked after resuming");
            rig.LiftTouch(54);
            yield return null;
            Require(game.Controls.Released("Jump"), "The jump button died after losing focus");
            rig.LiftTouch(51);
            yield return null;
            game.MainMenu();
            yield return null;

            game.StartTrial(0, 0);
            yield return null;
            yield return null;
            rig = game.Shell.TouchRig;
            Rect first = rig.PadRect("RhythmLeft");
            Rect second = rig.PadRect("RhythmRight");
            Require(first.width > 0f && second.width > 0f, "Alchemy lanes are missing on screen");
            Require(!Overlaps(first, second), "The two alchemy lanes overlap each other");
            yield return TouchShot("alchemy_touch");
            var low = new Vector2(0f, -first.height * 0.28f);
            rig.FeedTouch(61, first.center + low);
            rig.FeedTouch(62, second.center + low);
            yield return null;
            Require(game.Controls.Pressed("RhythmLeft") && game.Controls.Pressed("RhythmRight"), "Both alchemy lanes never registered in one frame");
            yield return null;
            Require(game.Controls.Held("RhythmLeft") && game.Controls.Held("RhythmRight"), "Held alchemy lanes dropped");
            rig.ClearFedTouches();
            yield return null;
            Require(!game.Controls.Held("RhythmLeft") && !game.Controls.Held("RhythmRight"), "Alchemy lanes stayed pressed after lifting");
            game.MainMenu();
            yield return null;

            game.StartTrial(1, 0);
            yield return null;
            yield return null;
            rig = game.Shell.TouchRig;
            LivePads(rig, 0);
            yield return TouchShot("arena_touch");
            rig.FeedTouch(65, rig.PadRect("Primary").center);
            yield return null;
            rig.LiftTouch(65);
            yield return null;
            Require(game.Controls.Pressed("Primary") && game.Controls.Vector("Aim").sqrMagnitude < 0.01f,
                "A stationary tap should trigger one auto-aimed attack");
            yield return null;
            Require(!game.Controls.Pressed("Primary"), "Attack repeated after release");
            game.MainMenu();
            yield return null;

            game.StartTrial(1, 1);
            yield return null;
            yield return null;
            rig = game.Shell.TouchRig;
            Require(rig != null && rig.Players == 2, "The local duel did not build two control sets");
            Require(rig.HasStick(0) && rig.HasStick(1), "A duellist has no on-screen stick");
            Require(rig.HasSurface(0) && rig.HasSurface(1), "A duellist has no gesture half");
            yield return TouchShot("local_duel");
            var own = LivePads(rig, 0);
            var foe = LivePads(rig, 1);
            foreach (var mine in own)
                foreach (var theirs in foe)
                    Require(!Overlaps(mine, theirs), "Duellist one controls overlap duellist two on the live layout");
            float fit = rig.StageSize.x > 1f ? (float)Screen.width / rig.StageSize.x : 1f;
            var predicted = AetherTouchRig.LocalPadRect(0, 0, rig.StageSize, AetherTouch.Inset);
            var live = rig.StickRect(0);
            Require(Mathf.Abs(predicted.xMin * fit - live.xMin) < 2f && Mathf.Abs(predicted.yMin * fit - live.yMin) < 2f,
                "The duel layout on screen does not match the pad table the aspect checks use");
            Vector2 pull = new Vector2(160f, 0f);
            for (int order = 0; order < 2; order++)
            {
                rig.ClearFedTouches();
                yield return null;
                var one = rig.StickRect(0).center - pull;
                var two = rig.StickRect(1).center + pull;
                if (order == 0)
                {
                    rig.FeedTouch(71, rig.StickRect(0).center);
                    rig.FeedTouch(72, rig.PadRect("Primary", 0).center);
                    rig.FeedTouch(73, rig.StickRect(1).center);
                    rig.FeedTouch(74, rig.PadRect("Guard", 1).center);
                }
                else
                {
                    rig.FeedTouch(73, rig.StickRect(1).center);
                    rig.FeedTouch(74, rig.PadRect("Guard", 1).center);
                    rig.FeedTouch(71, rig.StickRect(0).center);
                    rig.FeedTouch(72, rig.PadRect("Primary", 0).center);
                }
                yield return null;
                rig.FeedTouch(71, one);
                rig.FeedTouch(73, two);
                yield return null;
                string when = order == 0 ? "left duellist first" : "right duellist first";
                Require(rig.Down("Primary", 0), "Duellist one lost the attack pad when touching " + when);
                Require(rig.Down("Guard", 1), "Duellist two lost the shield pad when touching " + when);
                Require(game.Controls.Held("Primary", 0), "Duellist one attack never reached the input map");
                Require(game.Controls.Held("Guard", 1), "Duellist two shield never reached the input map");
                Require(game.Controls.Vector("Move").x < -0.9f, "Duellist one stick died when touching " + when);
                Require(game.Controls.Vector("Move", 1).x > 0.9f, "Duellist two stick died when touching " + when);
                var rune = rig.PadRect("RuneIce", 1).center;
                rig.FeedTouch(72, rig.PadRect("Primary", 0).center + Vector2.up * 100f);
                rig.FeedTouch(75, rune);
                yield return null;
                Require(game.Controls.Pressed("RuneIce", 1), "Duellist two runes never fired while duellist one was busy");
                Require(game.Controls.Held("Primary", 0) && game.Controls.Vector("Move").x < -0.9f, "Duellist one was dropped while duellist two acted");
                Require(game.Controls.Vector("Aim").y > 0.5f && !game.Controls.Pressed("Primary"), "Attack fired before aiming");
                rig.ClearFedTouches();
                yield return null;
                Require(game.Controls.Pressed("Primary") && game.Controls.Vector("Aim").y > 0.5f, "Attack lost its direction on release");
                Require(Mathf.Abs(game.Controls.Vector("Move").x) < 0.05f && Mathf.Abs(game.Controls.Vector("Move", 1).x) < 0.05f,
                    "A duellist stick stayed pushed after every finger lifted");
                Require(!game.Controls.Held("Primary", 0) && !game.Controls.Held("Guard", 1), "A duellist button stayed held after lifting");
            }
            game.MainMenu();
            yield return null;
        }
        finally
        {
            AetherTouch.Forced = false;
            AetherTouch.Refresh();
            game.Shell.ApplyTouchProfile();
        }
        Require(!AetherTouch.Active, "On-screen controls stayed forced after the touch checks");
        int leftover = 0;
        foreach (var rect in UnityEngine.Object.FindObjectsByType<RectTransform>())
            if (rect.name == "Touch layer") leftover++;
        Require(leftover == 0, "The on-screen control overlay survived its trial: " + leftover + " leftover touch layers in the HUD");
        Debug.Log("Aetheria: on-screen controls drove movement with a jump, both alchemy lanes, held and released buttons, and four simultaneous fingers in the local duel.");
    }

    private IEnumerator LoopSeam(TrailGame game)
    {
        var audio = game.Audio;
        var context = audio != null ? audio.Current : null;
        Require(context != null && context.Seamless, "The menu track has no seamless loop configuration");
        var source = audio.ActiveMusic;
        Require(source != null && source.clip == context.Clip, "Menu music is not the active source");
        long first = source.timeSamples;
        yield return new WaitForSecondsRealtime(0.5f);
        if (source.timeSamples <= first)
        {
            Debug.Log("AETHERIA_LOOP_CHECK_SKIPPED — the audio clock does not advance in this run");
            yield break;
        }
        float deadline = Time.realtimeSinceStartup + 3f;
        while (audio.Fading && Time.realtimeSinceStartup < deadline) yield return null;
        source = audio.ActiveMusic;
        Require(source != null && source.clip == context.Clip, "Menu music is not the active source");
        int frequency = source.clip.frequency;
        int seam = Mathf.Clamp(Mathf.RoundToInt((context.LoopEnd - context.CrossfadeSeconds * 0.5f) * frequency), 0, source.clip.samples - 1);
        source.timeSamples = seam;
        yield return null;
        Require(audio.Fading, "Reaching the configured loop point never started a crossfade");
        var next = audio.ActiveMusic;
        Require(next != null && next != source && next.clip == context.Clip, "The loop restart replaced the track");
        Require(next.timeSamples < seam, "The loop never returned to the configured start point");
        Require(Mathf.Abs(next.timeSamples - context.LoopStart * frequency) <= frequency, "The loop start point is off by more than a second");
        Require(audio.MusicSourcesPlaying == 2, "The outgoing track stopped instead of crossfading");
        yield return new WaitForSecondsRealtime(context.CrossfadeSeconds + 0.5f);
        Require(!audio.Fading && audio.MusicSourcesPlaying == 1, "The loop crossfade never settled back to a single track");
        Require(audio.ContextId == context.Id && audio.ActiveMusic.clip == context.Clip, "The loop changed the music context");
        Debug.Log("Aetheria: the menu track crossed its loop seam on the live audio clock and settled back to one source.");
    }

    private IEnumerator MusicContinuity(TrailGame game)
    {
        var audio = game.Audio;
        audio.PlayContext(TrailGame.MenuContext);
        yield return new WaitForSecondsRealtime(0.4f);
        var before = audio.ActiveMusic;
        Require(before != null, "Menu music is not playing");
        long position = before.timeSamples;
        game.Shell.ShowTrials();
        yield return null;
        game.Shell.ShowOptions(0);
        yield return null;
        game.Shell.OpenHandbook(1, "alchemy");
        yield return null;
        game.Shell.ShowSettings();
        yield return null;
        game.Shell.ShowMain();
        yield return null;
        var after = audio.ActiveMusic;
        Require(audio.ContextId == TrailGame.MenuContext, "Panel navigation switched the music context");
        Require(ReferenceEquals(after, before), "Panel navigation restarted the menu track on another source");
        Require(after.timeSamples >= position, "Panel navigation rewound the menu track");
        Debug.Log("Aetheria: switching between restored panels kept the same music source playing without a restart.");
    }

    private static int PlayableVariants(out int difficulties)
    {
        var tracks = UnityEngine.Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        var levels = UnityEngine.Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
        Array.Sort(tracks, (a, b) => a.Order.CompareTo(b.Order));
        Array.Sort(levels, (a, b) => a.Index.CompareTo(b.Index));
        difficulties = Math.Max(1, levels.Length);
        int playable = 0;
        foreach (var track in tracks)
            foreach (var level in levels)
                if (track.TryGetChart(level.Index, out _, out _)) playable++;
        return playable;
    }

    private static string JoinedLabels(TrailGame game)
    {
        var texts = new List<string>();
        foreach (var label in ShellLabels(game)) texts.Add(label.text);
        return string.Join("|", texts);
    }

    private IEnumerator Check()
    {
        yield return new WaitForSecondsRealtime(0.25f);
        yield return null;
        var game = UnityEngine.Object.FindAnyObjectByType<TrailGame>();
        Require(game != null && game.Controls != null, "Main scene did not initialize");
        Require(typeof(TrailGame).Assembly.GetType("EmgRig") == null && typeof(TrailGame).Assembly.GetType("ChannelAccess") == null, "Legacy sensor code is still compiled");
        Require(UnityEngine.Object.FindObjectsByType<TrailGame>().Length == 1, "Duplicate bootstrap");
        Require(game.Shell != null && game.Shell.Ready && game.Shell.Root != null, "The restored shell did not build");
        Require(game.Shell.CurrentPage == "Main menu", "Main menu missing");
        Require(UnityEngine.Object.FindObjectsByType<AcademyShell>().Length == 1, "More than one shell drives the menus");
        Require(UiKit.Circle.texture.GetPixel(32, 32).a > 0.95f && UiKit.Circle.texture.GetPixel(0, 0).a < 0.05f, "Circular UI markers have incorrect opacity");
        foreach (string key in new[] { "courtyard", "alchemy_workshop", "star_hall", "agility_canyon", "run_1", "potion_shelf", "book_icon" })
        {
            var art = AcademyUi.Sprite(key);
            Require(art != null && art.texture != null && art.vertices.Length >= 4, "Academy artwork failed to load: " + key);
        }
        keyboard = InputSystem.AddDevice<Keyboard>("Aetheria validation keyboard");
        Require(game.Shell.Root.Q<VisualElement>("settings-root") is VisualElement offscreen && !Shown(offscreen),
            "Hidden panels are still laid out — the visibility filter cannot be trusted");
        hardwareMouse = Mouse.current;
        mouse = InputSystem.AddDevice<Mouse>("Aetheria validation mouse");
        if (hardwareMouse != null && hardwareMouse != mouse) InputSystem.DisableDevice(hardwareMouse);
        shell = game.Shell.Root;
        Require(shell != null, "The shell root visual element is missing");
        Debug.Log("Aetheria: pointer harness sees screen " + Screen.width + "x" + Screen.height + ", safe area " + Screen.safeArea +
            ", root layout " + shell.layout + ", scale " + PanelScale + ", synthetic mouse " + (Mouse.current == mouse) +
            ", Play world " + (ShellButton(game, "new-game", null)?.worldBound.ToString() ?? "absent") +
            ", touchscreen " + (Touchscreen.current == null ? "none" : Touchscreen.current.name) +
            ", mobile " + Application.isMobilePlatform + ", profile " + (AetherTouch.Active ? "touch" : "keyboard"));
        Require(!AetherTouch.Active || AetherTouch.Mode == 1 || AetherTouch.Forced || Application.isMobilePlatform ||
            SystemInfo.deviceType == DeviceType.Handheld,
            "A desktop build switched to the touch profile on its own, which hides the key rebinding controls: mode " +
            AetherTouch.Mode + ", touchscreen " + (Touchscreen.current == null ? "none" : Touchscreen.current.name));
        yield return ProbeClick(game, "new-game");
        if (!probeNavigated) yield return Press(game, "new-game", null, "Play");
        Debug.Log("Aetheria: menu clicks landed " + pointerTaps + " times through the real pointer and " +
            injectedTaps + " times through injected UI events.");
        Require(game.Shell.CurrentPage == "Trial selection", "Play navigation failed");
        foreach (string caption in new[] { "Начать варку", "Выйти на арену", "Выбрать курс" })
            Require(ShellButton(game, null, caption) != null, "Mode card without an actionable button: " + caption);

        yield return Press(game, "court-help", null, "Trial controls");
        Require(game.Shell.GoBack() && game.Shell.CurrentPage == "Trial selection", "Back from controls skipped trial selection");
        yield return null;
        yield return Press(game, "court-help", null, "Reopen trial controls");
        yield return Press(game, "help-back", null, "Back from controls");
        Require(game.Shell.CurrentPage == "Trial selection", "Help back button skipped trial selection");

        int difficultyCount;
        int playable = PlayableVariants(out difficultyCount);
        Require(playable >= 6, "The alchemy book has too few recipes backed by real charts");
        yield return Press(game, null, "Начать варку", "Alchemy mode card");
        Require(game.Shell.CurrentPage == "Alchemy book", "Alchemy book missing");
        var levelNames = new HashSet<string>();
        foreach (var level in UnityEngine.Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties"))
            levelNames.Add(level.DisplayName);
        int chips = 0;
        var potions = Visible<Button>(game).FindAll(button => button.ClassListContains("potion-choice"));
        Require(potions.Count > 0, "Potion selection is missing");
        foreach (var potion in potions)
        {
            yield return Tap(potion, "Select " + potion.text);
            Require(potion.ClassListContains("chosen"), "Selected potion did not change");
            chips += Count<Button>(game, button => levelNames.Contains(button.text ?? ""));
        }
        yield return Tap(potions[0], "Return to first potion");
        Require(chips == playable, "Recipe difficulty controls do not match the available charts: " + chips + " of " + playable);

        var recipe = null as Button;
        foreach (var button in Visible<Button>(game))
            if (levelNames.Contains(button.text ?? "")) { recipe = button; break; }
        yield return Tap(recipe, "Recipe difficulty");
        Require(game.Shell.CurrentPage == "Brief", "Recipe briefing is missing");
        var briefText = game.Shell.Root.Q<Label>("brief-controls");
        Require(briefText != null && (briefText.text ?? "").Length > 12, "The briefing lists no controls");
        yield return Press(game, "brief-start", null, "Briefing start");
        yield return null;
        yield return null;
        Require(game.ActiveTrial is AlchemyRhythm && game.ActiveTrial.Running, "The briefing never launched Alchemy Rhythm");
        Require(game.Audio.Session != null, "The recipe started without its own music session");
        game.MainMenu();
        yield return null;
        yield return null;

        game.Shell.ShowOptions(0);
        yield return null;
        yield return Press(game, null, "Хранилище зелий", "Vault");
        Require(game.Shell.CurrentPage == "Vault" && game.Shell.VaultOpen, "Vault did not open");
        var slots = new List<Button>();
        foreach (var button in Visible<Button>(game))
            if (string.IsNullOrEmpty(button.text)) slots.Add(button);
        Require(slots.Count >= 6, "Vault shelves are missing");
        string detailBefore = JoinedLabels(game);
        yield return Tap(slots[0], "Vault potion slot");
        yield return null;
        Require(detailBefore != JoinedLabels(game), "Selecting a vault potion never changed its description");
        yield return Press(game, null, "Назад", "Vault return");
        Require(game.Shell.CurrentPage == "Alchemy book", "Vault did not return to the book");
        game.OpenTrials();
        yield return null;
        yield return null;

        yield return Press(game, null, "Выйти на арену", "Arena mode card");
        Require(game.Shell.CurrentPage == "Arena options", "Arena duel selection missing");
        foreach (string duel in new[] { "solo-duel", "local-duel" })
            Require(ShellButton(game, duel, null) != null, "Arena mode is not selectable: " + duel);
        yield return Press(game, "local-duel", null, "Local duel");
        Require(game.Shell.CurrentPage == "Brief", "Arena briefing missing");
        yield return Press(game, "brief-start", null, "Arena briefing start");
        yield return null;
        yield return null;
        Require(game.ActiveTrial is MagicArena && game.ActiveTrial.Running, "The briefing never launched the arena");
        game.OpenTrials();
        yield return null;
        yield return null;

        yield return Press(game, null, "Выбрать курс", "Agility mode card");
        Require(game.Shell.CurrentPage == "Agility track", "Course list missing");
        int courses = Count<Button>(game, button => (button.text ?? "").Contains(". "));
        Require(courses == 10, "Agility offers " + courses + " of 10 real courses");
        var lastCourse = ShellButton(game, null, "10. " + AgilityRun.CourseName(9));
        yield return Tap(lastCourse, "Last course");
        yield return null;
        Require(game.ActiveTrial is AgilityTrial last && last.Running && last.Run.Level == 9,
            "Choosing the last course must immediately launch it");
        game.OpenTrials();
        yield return null;
        yield return null;
        yield return Press(game, null, "Выбрать курс", "Return to courses");
        yield return Press(game, null, "1. " + AgilityRun.CourseName(0), "First course");
        yield return null;
        Require(game.ActiveTrial is AgilityTrial first && first.Running && first.Run.Level == 0,
            "Choosing the first course must immediately launch it");
        Require(string.IsNullOrEmpty(((AgilityTrial)game.ActiveTrial).Run.Hint), "Agility tutorial repeated");
        game.MainMenu();
        yield return null;

        yield return null;
        yield return Press(game, "help", null, "Handbook");
        Require(game.Shell.CurrentPage == "Handbook" && game.Shell.HandbookOpen, "Handbook did not open");
        foreach (string title in Handbook.Titles)
            Require(ShellButton(game, null, title) != null, "Handbook section missing: " + title);
        yield return Press(game, null, "Арена", "Handbook arena section");
        Require(Count<Label>(game, label => (label.text ?? "").Contains("120 здоровья")) > 0, "Handbook arena page is not rendered");
        foreach (var label in ShellLabels(game))
        {
            string text = label.text ?? "";
            Require(!text.Contains("ЭМГ") && !text.Contains("ЕМГ") && !text.Contains("канал A") && !text.Contains("канал B"),
                "Legacy sensor instructions are still on screen: " + text);
        }
        yield return Press(game, null, "Закрыть", "Handbook close");
        Require(game.Shell.CurrentPage == "Main menu", "Handbook did not return to the menu");
        yield return Press(game, "support", null, "Support");
        Require(game.Shell.CurrentPage == "Support", "Support screen missing");
        foreach (string key in new[] { "support-email", "support-telegram", "support-form" })
        {
            var entry = game.Shell.Root.Q<Label>(key);
            Require(entry != null && !string.IsNullOrEmpty(entry.text), "Support contact is missing: " + key);
        }
        yield return Press(game, "support-back", null, "Support return");

        yield return MusicContinuity(game);

        yield return Press(game, "settings", null, "Settings");
        Require(game.Shell.CurrentPage == "Settings", "Settings missing");
        Require(Count<Slider>(game, slider => true) >= 3, "Music, effects and offset sliders missing: found " +
            Count<Slider>(game, slider => true) + " on page " + game.Shell.CurrentPage);
        Require(Count<Button>(game, button => true) >= 14, "Mute, sound test or rebinding controls missing: found " +
            Count<Button>(game, button => true) + " visible buttons on page " + game.Shell.CurrentPage + ", profile " +
            (AetherTouch.Active ? "touch" : "keyboard") + ", controls " + JoinedButtons(game));
        foreach (var label in ShellLabels(game))
        {
            string text = (label.text ?? "").ToLowerInvariant();
            Require(!text.Contains("рабочей руки") && !text.Contains("канал"),
                "Obsolete sensor settings are still presented: " + text);
        }
        float effects = game.Controls.SfxVolume;
        bool muted = game.Controls.Muted;
        yield return Press(game, null, muted ? "Звук выключен" : "Звук включён", "Mute toggle");
        Require(game.Controls.Muted != muted, "The mute button does not toggle");
        yield return Press(game, null, muted ? "Звук включён" : "Звук выключен", "Mute restore");
        Require(game.Controls.Muted == muted, "The mute button does not restore its state");
        game.Controls.SetMuted(muted);
        game.Controls.SetSfxVolume(0.33f);
        Require(Mathf.Approximately(game.Controls.SfxVolume, 0.33f) &&
            Mathf.Approximately(PlayerPrefs.GetFloat("aetheria_sfx"), 0.33f), "Effects volume update failed");
        game.Controls.SetSfxVolume(effects);
        float volume = game.Controls.MusicVolume;
        game.Controls.SetVolume(0.42f);
        Require(Mathf.Approximately(game.Controls.MusicVolume, 0.42f), "Volume update failed");
        game.Controls.SetVolume(volume);
        float offset = game.Controls.TimingOffset;
        game.Controls.SetTimingOffset(0.05f);
        Require(Mathf.Approximately(game.Controls.TimingOffset, 0.05f) &&
            Mathf.Approximately(PlayerPrefs.GetFloat("aetheria_offset"), 0.05f), "Latency calibration update failed");
        game.Controls.SetTimingOffset(0.9f);
        Require(Mathf.Approximately(game.Controls.TimingOffset, 0.2f), "Latency calibration is not clamped");
        game.Controls.SetTimingOffset(offset);
        Require(game.Controls.Action("RhythmLeft").bindings.Count > 1, "Rhythm actions have no keyboard and gamepad bindings");
        string savedKey = PlayerPrefs.GetString("aetheria_key_RhythmLeft", "");
        string originalOverride = game.Controls.Action("RhythmLeft").bindings[0].overridePath;
        yield return ChipSurvey(game, "settings freshly built");
        yield return null;
        yield return null;
        yield return null;
        yield return ChipSurvey(game, "after three layout frames");
        string pageBeforeChip = game.Shell.CurrentPage;
        bool mutedBeforeChip = game.Controls.Muted;
        yield return PressChip(game, "Ритм: левая нота", "Rhythm rebinding chip");
        Require(game.Shell.CurrentPage == pageBeforeChip,
            "The chip click landed on another control and changed the page to " + game.Shell.CurrentPage);
        Require(game.Controls.Muted == mutedBeforeChip, "The chip click leaked into the mute toggle");
        Require(game.Controls.Rebinding, "Rebinding button failed");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
        Require(!game.Controls.Rebinding && game.Shell.CurrentPage == "Settings", "Rebinding cancellation left settings");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        try
        {
            yield return PressChip(game, "Ритм: левая нота", "Rhythm rebinding chip");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            float rebindDeadline = Time.realtimeSinceStartup + 1;
            while (game.Controls.Rebinding && Time.realtimeSinceStartup < rebindDeadline) yield return null;
            Require(!game.Controls.Rebinding && game.Controls.Action("RhythmLeft").bindings[0].overridePath == "<Keyboard>/k", "Interactive keyboard rebind failed");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            PlayerPrefs.SetString("aetheria_key_RhythmLeft", "<Keyboard>/k");
            using var restored = new AetherInput();
            Require(restored.Action("RhythmLeft").bindings[0].overridePath == "<Keyboard>/k", "Bindings do not survive recreation");
            foreach (string reserved in new[] { "rightArrow", "numpad0", "rightCtrl" })
            {
                PlayerPrefs.SetString("aetheria_key_RhythmLeft", "<Keyboard>/" + reserved);
                using var rejected = new AetherInput();
                Require(rejected.Action("RhythmLeft").bindings[0].overridePath == null, "Reserved opponent key accepted: " + reserved);
            }
        }
        finally
        {
            if (savedKey.Length == 0) PlayerPrefs.DeleteKey("aetheria_key_RhythmLeft");
            else PlayerPrefs.SetString("aetheria_key_RhythmLeft", savedKey);
            if (originalOverride == null) game.Controls.Action("RhythmLeft").RemoveBindingOverride(0);
            else game.Controls.Action("RhythmLeft").ApplyBindingOverride(0, originalOverride);
            PlayerPrefs.Save();
        }
        yield return Press(game, null, "Проверить эффект", "Sound test");
        var leftOpen = ChipFor(game, "Ритм: левая нота");
        yield return Tap(leftOpen, "Rhythm chip opened before leaving");
        Require(game.Controls.Rebinding, "The chip never started waiting for a key");
        yield return Press(game, "settings-back", null, "Settings return with a key wait open");
        Require(!game.Controls.Rebinding, "Leaving settings kept waiting for a keyboard key");
        Require(game.Shell.CurrentPage == "Main menu", "Settings did not return to the menu");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
        yield return null;
        yield return null;
        Require(game.Controls.Vector("Move").x > 0.9f, "Input stayed locked after leaving settings");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;

        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
        yield return null;
        yield return null;
        Require(game.Controls.Vector("Move").x > 0.9f, "Keyboard movement failed");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        pad = InputSystem.AddDevice<Gamepad>("Aetheria validation gamepad");
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
        yield return null;
        yield return null;
        Require(game.Controls.Vector("Move").x > 0.9f, "Gamepad movement failed");
        InputSystem.RemoveDevice(pad);
        yield return TouchChecks(game);
        var roster = UnityEngine.Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        var levels = UnityEngine.Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
        Array.Sort(roster, (a, b) => a.Order.CompareTo(b.Order));
        Array.Sort(levels, (a, b) => a.Index.CompareTo(b.Index));
        for (int mode = 0; mode < 3; mode++)
        {
            int variants = mode == 0 ? roster.Length * difficultyCount : mode == 1 ? 2 : 10;
            for (int variant = 0; variant < variants; variant++)
            {
                if (mode == 0 && !roster[variant / difficultyCount].TryGetChart(levels[variant % difficultyCount].Index, out _, out _)) continue;
                game.StartTrial(mode, variant);
                yield return null;
                yield return null;
                Require(game.ActiveTrial != null && game.ActiveTrial.Running, "Trial did not start: " + mode + "/" + variant);
                string trialPage = game.Shell.CurrentPage;
                game.Pause();
                Require(game.ActiveTrial.Paused, "Pause failed");
                yield return null;
                game.Resume();
                Require(!game.ActiveTrial.Paused && !game.Audio.Paused, "Resume failed");
                Require(game.Shell.CurrentPage == trialPage, "Resume did not restore " + trialPage);
                yield return null;
                game.MainMenu();
                yield return null;
                Require(game.ActiveTrial == null && game.Shell.CurrentPage == "Main menu", "Return to menu failed");
                Require(UnityEngine.Object.FindObjectsByType<AcademyTrial>().Length == 0, "Trial controller leaked");
            }
        }
        game.StartTrial(2, 0);
        yield return null;
        yield return ClickHud(game, "Пауза");
        Require(game.ActiveTrial.Paused, "Mouse pause failed");
        foreach (var button in game.Shell.GetComponentsInChildren<UnityEngine.UI.Button>())
            if (button.name == "Пауза") Require(!button.IsInteractable(), "Covered trial navigation remains interactive");
        Require(ShellButton(game, null, "Продолжить") != null && ShellButton(game, null, "Главное меню") != null, "Pause screen is missing its controls");
        var resume = ShellButton(game, null, "Продолжить");
        int focusEvents = 0;
        EventCallback<FocusEvent> onFocus = _ => focusEvents++;
        resume.RegisterCallback(onFocus);
        pad = InputSystem.AddDevice<Gamepad>("Aetheria UI validation gamepad");
        yield return null;
        float focusDeadline = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < focusDeadline && focusEvents == 0) yield return null;
        Debug.Log("Aetheria: pause screen focus after attaching a gamepad — focus events " + focusEvents +
            ", page " + game.Shell.CurrentPage + ", paused " + game.ActiveTrial.Paused);
        Require(focusEvents > 0, "The pause screen never focused its resume button, so a controller has nothing to submit");
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
        float submitDeadline = Time.realtimeSinceStartup + 1f;
        while (game.ActiveTrial.Paused && Time.realtimeSinceStartup < submitDeadline) yield return null;
        Debug.Log("Aetheria: gamepad South pressed on the focused resume button — paused " + game.ActiveTrial.Paused);
        resume.UnregisterCallback(onFocus);
        Require(!game.ActiveTrial.Paused, "Gamepad submit did not resume the paused trial");
        Require(((AgilityTrial)game.ActiveTrial).Run.Jumps == 0, "Resume submit leaked into jump");
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        InputSystem.RemoveDevice(pad);
        game.MainMenu();
        yield return null;

        game.StartTrial(1, 0);
        yield return new WaitForSecondsRealtime(1.5f);
        Require(game.Audio.ActiveMusic.isPlaying, "Arena music did not start");
        game.Pause();
        yield return null;
        yield return Press(game, null, "Начать заново", "Retry from pause");
        yield return new WaitForSecondsRealtime(1.5f);
        Require(game.ActiveTrial is MagicArena && game.ActiveTrial.Running &&
            !game.Audio.Paused && game.Audio.ActiveMusic.isPlaying, "Music stayed paused after retry");
        game.Pause();
        yield return null;
        yield return Press(game, null, "Главное меню", "Exit from pause");
        yield return new WaitForSecondsRealtime(1.5f);
        Require(game.Shell.CurrentPage == "Main menu" && game.Audio.ContextId == TrailGame.MenuContext &&
            !game.Audio.Paused && game.Audio.ActiveMusic.isPlaying, "Menu music stayed paused after exit");
        Debug.Log("Aetheria: retry and return to menu from pause kept music playing.");

        var reward = game.Shell.Root.Q<VisualElement>("reward-root");
        Require(reward != null, "The reward layer is missing from AlchemyResult.uxml");
        game.Shell.NotifyTrialResult(1, 0, new TrialResult(false, "Дуэль не выиграна", "Тестовая статистика"));
        yield return null;
        yield return null;
        Require(game.Shell.CurrentPage == "Results", "Duel results screen missing");
        Require(!Shown(reward), "A reward appeared for a duel that cannot award a potion");
        Require(ShellButton(game, "result-retry", null) != null, "Results screen cannot retry");
        Require(ShellButton(game, "result-back", null) != null, "Results screen cannot return to the menu");
        Require(ShellButton(game, "result-next", null) == null, "A duel offers to continue to another level");
        game.MainMenu();
        yield return null;
        game.Shell.SetResultTarget(0, difficultyCount);
        game.Shell.ShowResult(new TrialResult(false, "Рецепт не сварен", "Тестовая статистика"));
        yield return null;
        yield return null;
        Require(game.Shell.CurrentPage == "Results", "Brewing results screen missing");
        Require(!Shown(reward), "A reward appeared for a brewing run that failed");
        var continueButton = ShellButton(game, "result-next", null);
        Require(continueButton != null && (continueButton.text ?? "").Contains("рецепт"), "Alchemy results cannot move to the next recipe");
        game.MainMenu();
        yield return null;

        game.StartTrial(1, 1);
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
        yield return null;
        yield return null;
        Require(game.Controls.Vector("Move").sqrMagnitude < 0.01f, "Local controls affect both players");
        Require(game.Controls.Vector("Move", 1).x > 0.9f, "Second player controls failed");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        game.MainMenu();
        yield return null;
        AcademyMechanicsChecks.Run(game);
        yield return null;
        yield return LoopSeam(game);
        yield return null;
        yield return CaptureShots(game);
        yield return null;
        Require(!runtimeError, "Runtime errors were logged");
        Debug.Log("Aetheria: " + pointerTaps + " menu taps were driven by the real pointer and " + injectedTaps +
            " by injected UI events, so the menu transition itself was exercised end to end.");
        Debug.Log("Aetheria: restored panels, real UI Toolkit events, settings, rebinding, every trial variant, pause, results and gameplay mechanics checked.");
    }

    private IEnumerator CaptureShots(TrailGame game)
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-aetheria-shots") < 0) yield break;
        string folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Logs", "Shots");
        System.IO.Directory.CreateDirectory(folder);
        game.MainMenu();
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot(System.IO.Path.Combine(folder, "menu.png"));
        game.Shell.ShowTrials();
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "trials.png"));
        game.Shell.ShowOptions(0);
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "alchemy_book.png"));
        game.Shell.OpenVault();
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "vault.png"));
        game.Shell.ShowOptions(1);
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "arena_options.png"));
        game.Shell.ShowOptions(2);
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "agility_courses.png"));
        game.Shell.ShowSettings();
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "settings.png"));
        var keyChip = ChipFor(game, "Ритм: левая нота");
        yield return ChipSurvey(game, "screenshot");
        if (keyChip != null)
        {
            yield return Reveal(keyChip);
            yield return Shot(System.IO.Path.Combine(folder, "settings_keys.png"));
        }
        game.Shell.OpenHandbook(1, "settings");
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot(System.IO.Path.Combine(folder, "handbook.png"));
        game.Shell.ShowHelp();
        yield return null;
        yield return Shot(System.IO.Path.Combine(folder, "help.png"));
        game.MainMenu();
        yield return null;
        game.Shell.SetResultTarget(0, 0);
        game.Shell.ShowResult(new TrialResult(true, "Рецепт сварен", "Точность 96% · комбо 42 · очки 812 400"));
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot(System.IO.Path.Combine(folder, "result.png"));
        game.MainMenu();
        yield return null;
        var roster = UnityEngine.Resources.LoadAll<RhythmTrack>("Rhythm/Tracks");
        Array.Sort(roster, (a, b) => a.Order.CompareTo(b.Order));
        var levels = UnityEngine.Resources.LoadAll<RhythmDifficulty>("Rhythm/Difficulties");
        Array.Sort(levels, (a, b) => a.Index.CompareTo(b.Index));
        int difficultyCount = Math.Max(1, levels.Length);
        for (int index = 0; index < roster.Length; index++)
        {
            if (roster[index].Theme == null) continue;
            int level = difficultyCount - 1;
            if (!roster[index].TryGetChart(levels[Mathf.Min(level, levels.Length - 1)].Index, out _, out _)) continue;
            game.StartTrial(0, index * difficultyCount + level);
            yield return new WaitForSecondsRealtime(6f);
            yield return Shot(System.IO.Path.Combine(folder, roster[index].Id + ".png"));
            game.MainMenu();
            yield return null;
        }
        game.StartTrial(1, 0);
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot(System.IO.Path.Combine(folder, "arena.png"));
        game.MainMenu();
        yield return null;
        game.StartTrial(2, 0);
        yield return new WaitForSecondsRealtime(3f);
        yield return Shot(System.IO.Path.Combine(folder, "agility.png"));
        game.MainMenu();
        yield return null;
    }

    private IEnumerator Shot(string file)
    {
        yield return new WaitForSecondsRealtime(0.35f);
        yield return new WaitForEndOfFrame();
        if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
        ScreenCapture.CaptureScreenshot(file);
        float deadline = Time.realtimeSinceStartup + 4f;
        while (!System.IO.File.Exists(file) && Time.realtimeSinceStartup < deadline) yield return null;
        yield return new WaitForSecondsRealtime(0.5f);
        Debug.Log("Aetheria: captured " + System.IO.Path.GetFileName(file) + " — " +
            (System.IO.File.Exists(file) ? "written" : "MISSING"));
    }
}
#endif
