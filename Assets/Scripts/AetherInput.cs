using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class AetherInput : IDisposable
{
    private sealed class TouchSlot
    {
        public bool Held;
        public bool Pressed;
        public bool Released;
        public Vector2 Axis;
    }

    private readonly InputActionMap gameplay = new InputActionMap("Academy");
    private readonly InputActionMap second = new InputActionMap("Local opponent");
    private readonly Dictionary<string, TouchSlot> touch = new Dictionary<string, TouchSlot>(StringComparer.Ordinal);
    private readonly List<KeyValuePair<string, TouchSlot>> pulses = new List<KeyValuePair<string, TouchSlot>>();
    private readonly Vector2[] touchAim = { Vector2.zero, Vector2.zero };
    private readonly bool[] touchAimKnown = { false, false };
    private InputActionRebindingExtensions.RebindingOperation rebind;
    private Action rebindFinished;
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private int suppressedFrame = -1;
    private static readonly string[] ReservedKeys =
    {
        "upArrow", "downArrow", "leftArrow", "rightArrow", "numpad0", "numpadDecimal",
        "numpad1", "numpad2", "numpad3", "rightCtrl", "rightShift"
    };
    public bool Rebinding => rebind != null;
    public bool RebindAvailable => !AetherTouch.Active;
    public float MusicVolume { get; private set; }
    public float SfxVolume { get; private set; }
    public bool Muted { get; private set; }
    public float TimingOffset { get; private set; }

    public AetherInput()
    {
        Move(gameplay, "Move", "w", "s", "a", "d");
        Move(second, "Move", "upArrow", "downArrow", "leftArrow", "rightArrow");
        gameplay.AddAction("Pointer", InputActionType.Value, "<Pointer>/position", expectedControlLayout: "Vector2");
        gameplay.AddAction("Aim", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
        second.AddAction("Aim", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
        Button(gameplay, "RhythmLeft", "f", "<Mouse>/leftButton", "<Gamepad>/leftShoulder");
        Button(gameplay, "RhythmRight", "j", "<Mouse>/rightButton", "<Gamepad>/rightShoulder");
        Button(gameplay, "Primary", "c", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        Button(gameplay, "Secondary", "v", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
        Button(gameplay, "Jump", "space", null, "<Gamepad>/buttonSouth");
        Button(gameplay, "Guard", "leftCtrl", null, "<Gamepad>/leftShoulder");
        Button(gameplay, "Dodge", "leftShift", null, "<Gamepad>/buttonEast");
        Button(gameplay, "RuneFire", "q", null, "<Gamepad>/buttonWest");
        Button(gameplay, "RuneIce", "e", null, "<Gamepad>/buttonNorth");
        Button(gameplay, "RuneArcane", "r", null, "<Gamepad>/rightShoulder");
        Button(gameplay, "Pause", "escape", null, "<Gamepad>/start");
        Button(second, "Pause", "escape", null, "<Gamepad>/start");
        Button(second, "Primary", "numpad0", null, "<Gamepad>/rightTrigger");
        Button(second, "Secondary", "numpadDecimal", null, "<Gamepad>/leftTrigger");
        Button(second, "Guard", "rightCtrl", null, "<Gamepad>/leftShoulder");
        Button(second, "Dodge", "rightShift", null, "<Gamepad>/buttonEast");
        Button(second, "RuneFire", "numpad1", null, "<Gamepad>/buttonWest");
        Button(second, "RuneIce", "numpad2", null, "<Gamepad>/buttonNorth");
        Button(second, "RuneArcane", "numpad3", null, "<Gamepad>/rightShoulder");
        foreach (var action in gameplay.actions)
        {
            string path = PlayerPrefs.GetString("aetheria_key_" + action.name, "");
            if (path.StartsWith("<Keyboard>/", StringComparison.Ordinal) && !ReservedPath(path)) action.ApplyBindingOverride(0, path);
        }
        MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("aetheria_volume", 0.65f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("aetheria_sfx", 0.8f));
        Muted = PlayerPrefs.GetInt("aetheria_mute", 0) != 0;
        TimingOffset = Mathf.Clamp(PlayerPrefs.GetFloat("aetheria_offset", 0), -0.2f, 0.2f);
        gameplay.Enable();
        second.Enable();
    }

    private static void Move(InputActionMap map, string name, string up, string down, string left, string right)
    {
        var action = map.AddAction(name, InputActionType.Value, expectedControlLayout: "Vector2");
        action.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/" + up).With("Down", "<Keyboard>/" + down)
            .With("Left", "<Keyboard>/" + left).With("Right", "<Keyboard>/" + right);
        if (map.name == "Academy")
            action.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        action.AddBinding("<Gamepad>/leftStick");
        action.AddBinding("<Gamepad>/dpad");
    }

    private static void Button(InputActionMap map, string name, string key, string mouse, string pad)
    {
        var action = map.AddAction(name, InputActionType.Button);
        action.AddBinding("<Keyboard>/" + key);
        if (mouse != null) action.AddBinding(mouse);
        if (pad != null) action.AddBinding(pad);
    }

    public InputAction Action(string name, int player = 0) => (player == 0 ? gameplay : second).FindAction(name, true);
    public bool Pressed(string name, int player = 0)
    {
        if (Slot(name, player).Pressed) return true;
        var action = Action(name, player);
        return action.WasPressedThisFrame() && !Suppressed(action);
    }

    public bool Released(string name, int player = 0)
    {
        if (Slot(name, player).Released) return true;
        if (Slot(name, player).Held) return false;
        var action = Action(name, player);
        return action.WasReleasedThisFrame() && !Suppressed(action);
    }

    public bool Held(string name, int player = 0) => !Rebinding && (Slot(name, player).Held || Action(name, player).IsPressed());

    public void SuppressGameplayForFrame() => suppressedFrame = Time.frameCount;

    // Input System touch timestamps use the realtime clock. Ignore stale events after a stall.
    public readonly double[] LaneDelay = new double[2];

    public void BeginTouchFrame()
    {
        LaneDelay[0] = LaneDelay[1] = 0;
        foreach (var pair in touch)
        {
            pair.Value.Pressed = false;
            pair.Value.Released = false;
        }
        foreach (var pair in pulses)
        {
            pair.Value.Held = false;
            pair.Value.Released = true;
        }
        pulses.Clear();
        touchAimKnown[0] = touchAimKnown[1] = false;
    }

    public void SetTouch(string name, int player, bool down)
    {
        if (Rebinding || suppressedFrame == Time.frameCount) down = false;
        var slot = Slot(name, player);
        if (slot.Held == down) return;
        if (down) slot.Pressed = name != "Primary";
        else slot.Released = true;
        slot.Held = down;
    }

    // Touch attacks fire on lift, once the thumb has chosen a direction.
    public void CommitAttack(int player)
    {
        if (!Rebinding && suppressedFrame != Time.frameCount) Slot("Primary", player).Pressed = true;
    }

    public void PulseTouch(string name, int player)
    {
        if (Rebinding || suppressedFrame == Time.frameCount) return;
        var slot = Slot(name, player);
        if (slot.Held) return;
        slot.Held = true;
        slot.Pressed = true;
        pulses.Add(new KeyValuePair<string, TouchSlot>(Key(name, player), slot));
    }

    public void SetTouchAxis(string name, int player, Vector2 value)
    {
        Slot(name, player).Axis = Rebinding || suppressedFrame == Time.frameCount ? Vector2.zero : value;
    }

    public void SetTouchAim(int player, Vector2 local, bool held)
    {
        touchAim[player] = local;
        touchAimKnown[player] = held && !Rebinding;
    }

    public bool HasTouchAim(int player) => touchAimKnown[player];

    public Vector2 TouchAim(int player) => touchAim[player];

    public void ClearTouch()
    {
        touch.Clear();
        pulses.Clear();
        touchAimKnown[0] = touchAimKnown[1] = false;
    }

    private TouchSlot Slot(string name, int player)
    {
        string key = Key(name, player);
        if (!touch.TryGetValue(key, out var slot))
        {
            slot = new TouchSlot();
            touch[key] = slot;
        }
        return slot;
    }

    private static string Key(string name, int player) => player + ":" + name;

    private bool Suppressed(InputAction action)
    {
        if (action.name == "Pause") return false;
        if (suppressedFrame == Time.frameCount || Rebinding) return true;
        if (action.activeControl?.device is not Pointer pointer || EventSystem.current == null) return false;
        var pointerEvent = new PointerEventData(EventSystem.current) { position = pointer.position.ReadValue() };
        pointerHits.Clear();
        EventSystem.current.RaycastAll(pointerEvent, pointerHits);
        return pointerHits.Count != 0;
    }

    private static bool ReservedPath(string path)
    {
        foreach (string key in ReservedKeys)
            if (string.Equals(path, "<Keyboard>/" + key, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    public Vector2 Vector(string name, int player = 0)
    {
        var value = Action(name, player).ReadValue<Vector2>();
        if (touch.TryGetValue(Key(name, player), out var slot)) value += slot.Axis;
        return value;
    }
    public string Binding(string name) => Action(name).GetBindingDisplayString(0);

    public Vector2 PointerLocal(RectTransform root)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Vector("Pointer"), null, out var point);
        return point;
    }

    public void SetLocalArena(bool local)
    {
        gameplay.Disable();
        if (local)
        {
            var devices = new System.Collections.Generic.List<InputDevice>();
            if (Keyboard.current != null) devices.Add(Keyboard.current);
            if (Mouse.current != null) devices.Add(Mouse.current);
            gameplay.devices = devices.ToArray();
            for (int i = 6; i <= 9; i++) Action("Move").ApplyBindingOverride(i, new InputBinding { overridePath = "" });
        }
        else
        {
            gameplay.devices = null;
            for (int i = 5; i <= 9; i++) Action("Move").RemoveBindingOverride(i);
        }
        gameplay.Enable();
    }

    public void Rebind(string name, Action finished)
    {
        if (Rebinding || !RebindAvailable) return;
        gameplay.Disable();
        rebindFinished = finished;
        rebind = Action(name).PerformInteractiveRebinding(0).WithControlsHavingToMatchPath("<Keyboard>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnCancel(operation => CompleteRebind(operation, finished))
            .OnComplete(operation =>
            {
                PlayerPrefs.SetString("aetheria_key_" + name, Action(name).bindings[0].overridePath);
                PlayerPrefs.Save();
                CompleteRebind(operation, finished);
            });
        foreach (string key in ReservedKeys) rebind.WithControlsExcluding("<Keyboard>/" + key);
        rebind.Start();
    }

    public void CancelRebind()
    {
        var operation = rebind;
        if (operation == null) return;
        var finished = rebindFinished;
        rebind = null;
        rebindFinished = null;
        operation.Dispose();
        gameplay.Enable();
        finished?.Invoke();
    }

    private void CompleteRebind(InputActionRebindingExtensions.RebindingOperation operation, Action finished)
    {
        if (!ReferenceEquals(operation, rebind)) return;
        rebind = null;
        rebindFinished = null;
        operation.Dispose();
        gameplay.Enable();
        finished?.Invoke();
    }

    public void ResetBindings()
    {
        CancelRebind();
        gameplay.RemoveAllBindingOverrides();
        foreach (var action in gameplay.actions) PlayerPrefs.DeleteKey("aetheria_key_" + action.name);
        PlayerPrefs.Save();
    }

    public void SetVolume(float value)
    {
        MusicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("aetheria_volume", MusicVolume);
        PlayerPrefs.Save();
    }

    public void SetSfxVolume(float value)
    {
        SfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("aetheria_sfx", SfxVolume);
        PlayerPrefs.Save();
    }

    public void SetMuted(bool value)
    {
        Muted = value;
        PlayerPrefs.SetInt("aetheria_mute", value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetTimingOffset(float value)
    {
        TimingOffset = Mathf.Clamp(value, -0.2f, 0.2f);
        PlayerPrefs.SetFloat("aetheria_offset", TimingOffset);
        PlayerPrefs.Save();
    }

    public void Dispose()
    {
        rebind?.Dispose();
        rebind = null;
        rebindFinished = null;
        gameplay.Dispose();
        second.Dispose();
    }
}
