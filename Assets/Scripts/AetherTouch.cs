using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class AetherTouch
{
    public const string ModeKey = "aetheria_touch";
    private const int Tex = 128;
    private static readonly Dictionary<string, Sprite> Glyphs = new Dictionary<string, Sprite>(StringComparer.Ordinal);

    public static bool Forced { get; set; }
    public static int Mode { get; private set; } = -1;
    public static bool Active { get; private set; }
    public static Vector4 Inset { get; private set; }

    public static void Initialize()
    {
        Mode = Mathf.Clamp(PlayerPrefs.GetInt(ModeKey, -1), -1, 1);
        Forced = HasArg("aetheria-touch");
        Refresh();
    }

    private static bool HasArg(string name)
    {
        foreach (var arg in Environment.GetCommandLineArgs())
            if (string.Equals(arg, "-" + name, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public static void SetMode(int mode)
    {
        Mode = Mathf.Clamp(mode, -1, 1);
        PlayerPrefs.SetInt(ModeKey, Mode);
        PlayerPrefs.Save();
        Forced = false;
        Refresh();
    }

    public static string ModeCaption => Mode == 1 || Forced ? "включены" : Mode == 0 ? "выключены" : "авто";

    public static void Refresh()
    {
        bool auto = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld;
        Active = Forced || Mode == 1 || Mode == -1 && auto;
    }

    public static void FitInset(Canvas canvas)
    {
        var area = Screen.safeArea;
        float scale = canvas != null && canvas.scaleFactor > 0.01f ? canvas.scaleFactor : 1f;
        Inset = new Vector4(
            Mathf.Max(0f, area.xMin) / scale,
            Mathf.Max(0f, area.yMin) / scale,
            Mathf.Max(0f, Screen.width - area.xMax) / scale,
            Mathf.Max(0f, Screen.height - area.yMax) / scale);
    }

    public static Sprite Glyph(string key)
    {
        if (Glyphs.TryGetValue(key, out var cached) && cached != null) return cached;
        var shape = Build(key);
        if (shape == null) return null;
        var sprite = Bake(key, shape);
        Glyphs[key] = sprite;
        return sprite;
    }

    private sealed class Shape
    {
        internal readonly List<float[]> Parts = new List<float[]>();

        internal Shape Line(float ax, float ay, float bx, float by, float width)
        {
            Parts.Add(new[] { ax, ay, bx, by, width, 0f });
            return this;
        }

        internal Shape Disc(float cx, float cy, float radius)
        {
            Parts.Add(new[] { cx, cy, radius, 0f, 0f, 1f });
            return this;
        }

        internal Shape Ring(float cx, float cy, float radius, float width)
        {
            Parts.Add(new[] { cx, cy, radius, width, 0f, 2f });
            return this;
        }
    }

    private static Shape Build(string key)
    {
        var shape = new Shape();
        switch (key)
        {
            case "left": return shape.Line(0.66f, 0.2f, 0.32f, 0.5f, 0.13f).Line(0.32f, 0.5f, 0.66f, 0.8f, 0.13f);
            case "right": return shape.Line(0.34f, 0.2f, 0.68f, 0.5f, 0.13f).Line(0.68f, 0.5f, 0.34f, 0.8f, 0.13f);
            case "up": return shape.Line(0.2f, 0.34f, 0.5f, 0.7f, 0.13f).Line(0.5f, 0.7f, 0.8f, 0.34f, 0.13f);
            case "down": return shape.Line(0.2f, 0.66f, 0.5f, 0.3f, 0.13f).Line(0.5f, 0.3f, 0.8f, 0.66f, 0.13f);
            case "jump": return shape.Line(0.2f, 0.44f, 0.5f, 0.78f, 0.13f).Line(0.5f, 0.78f, 0.8f, 0.44f, 0.13f)
                .Line(0.28f, 0.22f, 0.72f, 0.22f, 0.1f);
            case "dash": return shape.Line(0.18f, 0.24f, 0.42f, 0.5f, 0.12f).Line(0.42f, 0.5f, 0.18f, 0.76f, 0.12f)
                .Line(0.5f, 0.24f, 0.74f, 0.5f, 0.12f).Line(0.74f, 0.5f, 0.5f, 0.76f, 0.12f);
            case "sword": return shape.Line(0.26f, 0.24f, 0.74f, 0.74f, 0.11f).Line(0.66f, 0.66f, 0.8f, 0.86f, 0.08f)
                .Line(0.18f, 0.44f, 0.42f, 0.22f, 0.1f).Disc(0.2f, 0.2f, 0.06f);
            case "bolt": return shape.Line(0.62f, 0.86f, 0.32f, 0.5f, 0.11f).Line(0.32f, 0.5f, 0.62f, 0.46f, 0.11f)
                .Line(0.62f, 0.46f, 0.34f, 0.12f, 0.11f);
            case "shield": return shape.Ring(0.5f, 0.52f, 0.26f, 0.11f).Disc(0.5f, 0.52f, 0.09f)
                .Line(0.5f, 0.78f, 0.5f, 0.9f, 0.09f);
            case "flame": return shape.Disc(0.5f, 0.4f, 0.19f).Line(0.5f, 0.44f, 0.5f, 0.78f, 0.17f)
                .Line(0.5f, 0.78f, 0.37f, 0.6f, 0.1f);
            case "snow": return shape.Line(0.5f, 0.16f, 0.5f, 0.84f, 0.1f).Line(0.2f, 0.33f, 0.8f, 0.67f, 0.1f)
                .Line(0.8f, 0.33f, 0.2f, 0.67f, 0.1f).Disc(0.5f, 0.5f, 0.09f);
            case "arcane": return shape.Ring(0.5f, 0.5f, 0.25f, 0.09f).Disc(0.5f, 0.5f, 0.1f)
                .Line(0.5f, 0.76f, 0.5f, 0.92f, 0.08f);
            case "pause": return shape.Line(0.38f, 0.24f, 0.38f, 0.76f, 0.13f).Line(0.62f, 0.24f, 0.62f, 0.76f, 0.13f);
            case "home": return shape.Line(0.24f, 0.24f, 0.24f, 0.6f, 0.11f).Line(0.24f, 0.6f, 0.5f, 0.85f, 0.11f)
                .Line(0.5f, 0.85f, 0.76f, 0.6f, 0.11f).Line(0.76f, 0.6f, 0.76f, 0.24f, 0.11f)
                .Line(0.24f, 0.24f, 0.76f, 0.24f, 0.11f);
            case "inlay": return shape.Ring(0.5f, 0.5f, 0.45f, 0.009f);
            case "ring": return shape.Ring(0.5f, 0.5f, 0.44f, 0.045f);
            case "knob": return shape.Disc(0.5f, 0.5f, 0.38f);
            case "tap": return shape.Disc(0.5f, 0.5f, 0.18f).Ring(0.5f, 0.5f, 0.34f, 0.055f);
            default: return null;
        }
    }

    private static Sprite Bake(string key, Shape shape)
    {
        var texture = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            name = "touch_" + key
        };
        var pixels = new Color32[Tex * Tex];
        for (int y = 0; y < Tex; y++)
        {
            for (int x = 0; x < Tex; x++)
            {
                float u = (x + 0.5f) / Tex;
                float v = (y + 0.5f) / Tex;
                float alpha = 0f;
                foreach (var part in shape.Parts)
                {
                    float distance;
                    if (part[5] < 0.5f) distance = Segment(u, v, part[0], part[1], part[2], part[3]) - part[4] * 0.5f;
                    else if (part[5] < 1.5f) distance = Distance(u, v, part[0], part[1]) - part[2];
                    else distance = Math.Abs(Distance(u, v, part[0], part[1]) - part[2]) - part[3] * 0.5f;
                    alpha = Mathf.Max(alpha, Mathf.Clamp01(0.5f - distance * Tex));
                }
                pixels[y * Tex + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, Tex, Tex), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private static float Distance(float x, float y, float ax, float ay)
    {
        float dx = x - ax;
        float dy = y - ay;
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    private static float Segment(float x, float y, float ax, float ay, float bx, float by)
    {
        float dx = bx - ax;
        float dy = by - ay;
        float length = dx * dx + dy * dy;
        float t = length < 1e-6f ? 0f : Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / length);
        return Distance(x, y, ax + dx * t, ay + dy * t);
    }
}

[DefaultExecutionOrder(-300)]
public sealed class AetherTouchRig : MonoBehaviour
{
    public const float SwipeThreshold = 118f;

    private enum Kind { Button, Axis, Stick, Surface }

    private enum Fit { Corner, BottomRow, Split, Full }

    private enum Corner { BottomLeft, BottomRight, TopRight, TopLeft }

    private enum SlotKind { Stick, Button }

    private sealed class Slot
    {
        public SlotKind kind;
        public string action;
        public string glyph;
        public string marker;
        public float x;
        public float y;
        public float w;
        public float h;
        public float head;
        public float throwRadius;
        public Color tint;
    }

    private static readonly Slot[] LocalArenaPads =
    {
        new Slot { kind = SlotKind.Stick, x = 16f, y = 16f, w = 260f, h = 230f, head = 200f, throwRadius = 100f },
        new Slot { kind = SlotKind.Button, action = "RuneFire", glyph = "flame", marker = "up", x = 290f, y = 16f, w = 120f, h = 120f, tint = new Color(1f, 0.62f, 0.3f) },
        new Slot { kind = SlotKind.Button, action = "RuneIce", glyph = "snow", marker = "down", x = 415f, y = 16f, w = 120f, h = 120f, tint = new Color(0.55f, 0.82f, 1f) },
        new Slot { kind = SlotKind.Button, action = "RuneArcane", glyph = "arcane", marker = "right", x = 540f, y = 16f, w = 120f, h = 120f, tint = new Color(0.78f, 0.6f, 1f) },
        new Slot { kind = SlotKind.Button, action = "Guard", glyph = "shield", x = 290f, y = 150f, w = 120f, h = 120f, tint = AcademyUi.Cyan },
        new Slot { kind = SlotKind.Button, action = "Secondary", glyph = "bolt", x = 420f, y = 150f, w = 120f, h = 120f, tint = AcademyUi.Violet },
        new Slot { kind = SlotKind.Button, action = "Primary", glyph = "sword", x = 290f, y = 280f, w = 150f, h = 150f, tint = AcademyUi.Gold },
        new Slot { kind = SlotKind.Button, action = "Dodge", glyph = "dash", x = 450f, y = 280f, w = 120f, h = 120f, tint = AcademyUi.Cyan },
    };

    public static int LocalPadCount => LocalArenaPads.Length;

    public static Rect LocalPadRect(int index, int player, Vector2 stage, Vector4 inset)
    {
        var slot = LocalArenaPads[index];
        float x = player == 0 ? inset.x + slot.x : stage.x - inset.z - slot.x - slot.w;
        float y = inset.y + slot.y;
        return Rect.MinMaxRect(x, y, x + slot.w, y + slot.h);
    }

    public static Rect LocalHalfRect(int player, Vector2 stage, Vector4 inset)
    {
        float left = inset.x;
        float right = stage.x - inset.z;
        float bottom = inset.y;
        float top = stage.y - inset.w;
        float middle = (left + right) * 0.5f;
        return player == 0
            ? Rect.MinMaxRect(left, bottom, middle, top)
            : Rect.MinMaxRect(middle, bottom, right, top);
    }

    private sealed class Pad
    {
        public Kind kind;
        public Fit fit = Fit.Corner;
        public Corner corner;
        public string action;
        public int player;
        public int split = -1;
        public int axisSign;
        public float head = 300f;
        public float throwRadius = 140f;
        public bool scales = true;
        public Vector2 offset;
        public Vector2 size = new Vector2(200, 200);
        public RectTransform zone;
        public RectTransform plate;
        public RectTransform knob;
        public Image rim;
        public Color idle = new Color(1f, 0.84f, 0.48f, 0.4f);
        public Color live = new Color(1f, 0.93f, 0.68f, 0.95f);
        public int touchId = int.MinValue;
        public bool down;
        public double anchorTime;
        public float weight;
        public Vector2 screen;
        public Vector2 origin;
        public Vector2 anchor;
    }

    private struct Finger
    {
        public int id;
        public Vector2 screen;
        public double started;
    }

    public static AetherTouchRig Instance { get; private set; }

    public int Mode { get; private set; } = -1;
    public int Players { get; private set; } = 1;

    private readonly List<Pad> pads = new List<Pad>();
    private readonly List<Finger> fingers = new List<Finger>();
    private readonly Dictionary<int, Vector2> synthetic = new Dictionary<int, Vector2>();
    private readonly Dictionary<int, Finger> alive = new Dictionary<int, Finger>();
    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private PointerEventData probe;
    private RectTransform layer;
    private Canvas canvas;
    private AetherInput input;
    private RectTransform trialRoot;
    private bool blocked;
    private Vector4 lastInset = new Vector4(-1f, -1f, -1f, -1f);

    public void Build(Canvas hud, AetherInput controls, RectTransform root, int mode, int players)
    {
        Instance = this;
        canvas = hud;
        input = controls;
        trialRoot = root;
        Mode = mode;
        Players = Mathf.Max(1, players);
        probe = new PointerEventData(EventSystem.current);
        AetherTouch.FitInset(canvas);
        layer = AcademyUi.Rect(hud.transform, "Touch layer", Vector2.zero, Vector2.zero);
        FitLayer(layer);
        if (mode == 0) BuildRhythm();
        else if (mode == 1) BuildArena();
        else BuildAgility();
        Button("Pause", "pause", null, 0, Corner.TopLeft, new Vector2(26, 26), 120, AcademyUi.Gold, null);
    }

    public int Count(string action, int player = 0)
    {
        int found = 0;
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].action == action && pads[i].player == player && pads[i].kind == Kind.Button) found++;
        return found;
    }

    public bool HasStick(int player = 0) => Has(Kind.Stick, player);

    public bool HasSurface(int player = 0) => Has(Kind.Surface, player);

    private bool Has(Kind kind, int player)
    {
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].kind == kind && pads[i].player == player) return true;
        return false;
    }

    public bool Down(string action, int player = 0)
    {
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].action == action && pads[i].player == player) return pads[i].down;
        return false;
    }

    public void SetBlocked(bool value)
    {
        if (blocked == value) return;
        blocked = value;
        if (value) ReleaseAll();
    }

    public void FeedTouch(int id, Vector2 screenPosition) => synthetic[id] = screenPosition;

    public void LiftTouch(int id) => synthetic.Remove(id);

    public void ClearFedTouches() => synthetic.Clear();

    public Vector2 StageSize
    {
        get
        {
            if (canvas == null) return Vector2.zero;
            float scale = Mathf.Max(0.01f, canvas.scaleFactor);
            return new Vector2(canvas.pixelRect.width / scale, canvas.pixelRect.height / scale);
        }
    }

    public Rect PadRect(string action, int player = 0) => Bounds(Kind.Button, action, player);
    public Rect StickRect(int player = 0) => Bounds(Kind.Stick, null, player);

    public Rect SurfaceRect(int player = 0) => Bounds(Kind.Surface, null, player);

    private Rect Bounds(Kind kind, string action, int player)
    {
        for (int i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            if (pad.player != player || pad.zone == null) continue;
            if (action != null ? pad.action != action : pad.kind != kind) continue;
            var corners = new Vector3[4];
            pad.zone.GetWorldCorners(corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
        return default;
    }

    private void Update()
    {
        if (input == null || canvas == null) return;
        AetherTouch.FitInset(canvas);
        if (AetherTouch.Inset != lastInset)
        {
            lastInset = AetherTouch.Inset;
            FitLayer(layer);
            for (int i = 0; i < pads.Count; i++) Place(pads[i]);
        }
        if (blocked)
        {
            ReleaseAll();
            input.BeginTouchFrame();
            return;
        }
        Collect();
        input.BeginTouchFrame();
        if (Mode == 1)
            for (int i = 0; i < Players; i++) input.SetTouchAxis("Aim", i, Vector2.zero);
        Bind();
        WriteAxes();
        for (int i = 0; i < pads.Count; i++) Write(pads[i]);
    }

    private void Collect()
    {
        fingers.Clear();
        alive.Clear();
        var screen = Touchscreen.current;
        if (screen != null)
            for (int i = 0; i < screen.touches.Count; i++)
            {
                var touch = screen.touches[i];
                if (!touch.isInProgress && !touch.press.wasPressedThisFrame) continue;
                Add(touch.touchId.ReadValue(), touch.position.ReadValue(), touch.startTime.ReadValue());
            }
        foreach (var pair in synthetic) Add(pair.Key, pair.Value);
    }

    private void Add(int id, Vector2 position, double started = 0)
    {
        fingers.Add(new Finger { id = id, screen = position, started = started });
        alive[id] = new Finger { id = id, screen = position };
    }

    private void Bind()
    {
        for (int i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            if (pad.touchId == int.MinValue) continue;
            if (!alive.TryGetValue(pad.touchId, out var finger))
            {
                if (pad.action == "Primary")
                {
                    input.SetTouchAxis("Aim", pad.player, pad.knob.anchoredPosition / pad.throwRadius);
                    input.CommitAttack(pad.player);
                }
                Release(pad);
                continue;
            }
            pad.screen = finger.screen;
        }
        for (int f = 0; f < fingers.Count; f++)
        {
            var finger = fingers[f];
            if (Claimed(finger.id)) continue;
            var pad = Pick(finger.screen);
            if (pad == null || Blocked(finger.screen)) continue;
            pad.touchId = finger.id;
            if (pad.action == "Pause" && AetheriaAudio.Instance != null)
                AetheriaAudio.Instance.PlaySfx("click");
            pad.screen = finger.screen;
            pad.origin = finger.screen;
            pad.anchor = finger.screen;
            pad.down = true;
            if (pad.fit == Fit.Split && finger.started > 0)
                input.LaneDelay[pad.split < 0 ? 0 : 1] = Math.Clamp(Time.realtimeSinceStartupAsDouble - finger.started, 0, 0.05);
            pad.anchorTime = Time.unscaledTimeAsDouble;
            if (pad.kind == Kind.Stick && pad.plate != null) pad.plate.anchoredPosition = StickHome(pad, finger.screen);
        }
    }

    private Vector2 StickHome(Pad pad, Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(pad.zone, screen, null, out var local);
        float half = pad.head * 0.5f;
        var rect = pad.zone.rect;
        return new Vector2(
            Mathf.Clamp(local.x, rect.xMin + half, rect.xMax - half),
            Mathf.Clamp(local.y, rect.yMin + half, rect.yMax - half));
    }

    private bool Claimed(int id)
    {
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].touchId == id) return true;
        return false;
    }

    private Pad Pick(Vector2 screen)
    {
        Pad surface = null;
        for (int i = pads.Count - 1; i >= 0; i--)
        {
            var pad = pads[i];
            if (pad.touchId != int.MinValue) continue;
            if (pad.zone == null || !RectTransformUtility.RectangleContainsScreenPoint(pad.zone, screen, null)) continue;
            if (pad.kind == Kind.Surface)
            {
                surface = pad;
                continue;
            }
            return pad;
        }
        return surface;
    }

    private bool Blocked(Vector2 screen)
    {
        if (EventSystem.current == null || probe == null) return false;
        probe.position = screen;
        hits.Clear();
        EventSystem.current.RaycastAll(probe, hits);
        for (int i = 0; i < hits.Count; i++)
        {
            var obj = hits[i].gameObject;
            if (obj == null) continue;
            var selectable = obj.GetComponentInParent<Selectable>(true);
            if (selectable != null && selectable.IsInteractable()) return true;
        }
        return false;
    }

    private void Write(Pad pad)
    {
        switch (pad.kind)
        {
            case Kind.Button:
                if (pad.action == "Primary" && pad.down)
                {
                    Vector2 drag = (pad.screen - pad.origin) / Mathf.Max(0.01f, canvas.scaleFactor);
                    pad.knob.anchoredPosition = Vector2.ClampMagnitude(drag, pad.throwRadius);
                    input.SetTouchAxis("Aim", pad.player, pad.knob.anchoredPosition / pad.throwRadius);
                }
                input.SetTouch(pad.action, pad.player, pad.down);
                break;
            case Kind.Stick:
                WriteStick(pad);
                break;
            case Kind.Surface:
                WriteSurface(pad);
                break;
        }
        Animate(pad);
    }

    private void WriteStick(Pad pad)
    {
        if (!pad.down) return;
        float scale = Mathf.Max(0.01f, canvas.scaleFactor);
        Vector2 delta = (pad.screen - pad.origin) / scale;
        Vector2 axis = delta / pad.throwRadius;
        if (axis.sqrMagnitude > 1f) axis /= axis.magnitude;
        input.SetTouchAxis("Move", pad.player, axis);
        if (pad.knob != null) pad.knob.anchoredPosition = axis * pad.head * 0.26f;
    }

    private void WriteSurface(Pad pad)
    {
        if (!pad.down || trialRoot == null) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(trialRoot, pad.screen, null, out var local);
        input.SetTouchAim(pad.player, local, true);
        Vector2 delta = (pad.screen - pad.anchor) / Mathf.Max(0.01f, canvas.scaleFactor);
        double now = Time.unscaledTimeAsDouble;
        bool flick = delta.magnitude >= SwipeThreshold && now - pad.anchorTime <= 0.22;
        if (delta.magnitude < SwipeThreshold) return;
        pad.anchor = pad.screen;
        pad.anchorTime = now;
        if (!flick) return;
        string rune = Mathf.Abs(delta.y) >= Mathf.Abs(delta.x)
            ? (delta.y > 0 ? "RuneFire" : "RuneIce")
            : "RuneArcane";
        input.PulseTouch(rune, pad.player);
        Flash(rune, pad.player);
    }

    private void Flash(string action, int player)
    {
        for (int i = 0; i < pads.Count; i++)
            if (pads[i].kind == Kind.Button && pads[i].action == action && pads[i].player == player) pads[i].weight = 1f;
    }

    private void Animate(Pad pad)
    {
        if (pad.rim == null) return;
        float target = pad.down ? 1f : 0f;
        pad.weight = Mathf.MoveTowards(pad.weight, target, Time.unscaledDeltaTime * 6f);
        if (pad.plate != null && pad.scales) pad.plate.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, pad.weight);
        pad.rim.color = Color.Lerp(pad.idle, pad.live, pad.weight);
        if (pad.kind == Kind.Stick && pad.knob != null) pad.knob.gameObject.SetActive(pad.down);
    }

    private void WriteAxes()
    {
        for (int player = 0; player < Players; player++)
        {
            float sum = 0f;
            bool any = false;
            for (int i = 0; i < pads.Count; i++)
            {
                var pad = pads[i];
                if (pad.kind != Kind.Axis || pad.player != player) continue;
                any = true;
                if (pad.down) sum += pad.axisSign;
            }
            if (any) input.SetTouchAxis("Move", player, new Vector2(Mathf.Clamp(sum, -1f, 1f), 0f));
        }
    }

    private void Release(Pad pad)
    {
        pad.touchId = int.MinValue;
        if (!pad.down) return;
        pad.down = false;
        switch (pad.kind)
        {
            case Kind.Axis:
                WriteAxes();
                break;
            case Kind.Stick:
                input.SetTouchAxis("Move", pad.player, Vector2.zero);
                break;
            case Kind.Surface:
                break;
            default:
                input.SetTouch(pad.action, pad.player, false);
                break;
        }
        if (pad.knob != null) pad.knob.anchoredPosition = Vector2.zero;
        if (pad.kind == Kind.Stick && pad.plate != null) pad.plate.anchoredPosition = Offstage;
    }

    private static readonly Vector2 Offstage = new Vector2(-20000f, -20000f);

    private void ReleaseAll()
    {
        for (int i = 0; i < pads.Count; i++) Release(pads[i]);
    }

    private void BuildAgility()
    {
        Axis("left", -1, Corner.BottomLeft, new Vector2(28, 46), new Vector2(212, 196), "НАЛЕВО");
        Axis("right", 1, Corner.BottomLeft, new Vector2(258, 46), new Vector2(212, 196), "НАПРАВО");
        Button("Jump", "jump", "ПРЫЖОК", 0, Corner.BottomRight, new Vector2(34, 46), 232, AcademyUi.Gold, null);
    }

    private void BuildArena()
    {
        if (Players > 1)
        {
            BuildLocalArena();
            return;
        }
        Stick(0, Corner.BottomLeft, new Vector2(20, 20), new Vector2(420, 330), 280f, 130f);
        Button("Primary", "sword", "АТАКА", 0, Corner.BottomRight, new Vector2(30, 48), 230, AcademyUi.Gold, null);
        Button("Dodge", "dash", "РЫВОК", 0, Corner.BottomRight, new Vector2(286, 48), 150, AcademyUi.Cyan, null);
        Button("Guard", "shield", "ЩИТ", 0, Corner.BottomRight, new Vector2(58, 324), 150, AcademyUi.Cyan, null);
        Button("Secondary", "bolt", "ЗАРЯД", 0, Corner.BottomRight, new Vector2(286, 244), 150, AcademyUi.Violet, null);
        Rune("RuneFire", "flame", "F", "up", 0, -160f, 26f, new Color(1f, 0.62f, 0.3f));
        Rune("RuneIce", "snow", "I", "down", 0, 0f, 26f, new Color(0.55f, 0.82f, 1f));
        Rune("RuneArcane", "arcane", "A", "right", 0, 160f, 26f, new Color(0.78f, 0.6f, 1f));
        Surface(0, 0);
        Hint("Коснитесь для атаки или потяните для прицела", new Vector2(0, -249f));
        Hint("FFF  Залп    ·    IIF  Щит    ·    FIA  Удар", new Vector2(0, -212f));
    }

    private void BuildLocalArena()
    {
        for (int player = 0; player < Players; player++)
        {
            Corner side = player == 0 ? Corner.BottomLeft : Corner.BottomRight;
            for (int i = 0; i < LocalArenaPads.Length; i++)
            {
                Slot slot = LocalArenaPads[i];
                if (slot.kind == SlotKind.Stick)
                    Stick(player, side, new Vector2(slot.x, slot.y), new Vector2(slot.w, slot.h), slot.head, slot.throwRadius);
                else Button(slot.action, slot.glyph, null, player, side, new Vector2(slot.x, slot.y), slot.w, slot.tint, slot.marker);
            }
            Surface(player, player);
        }
        Hint("СВОЙ КРАЙ ЭКРАНА — СВОЙ БОЕЦ: ХОД · АТАКА · РЫВОК · ЩИТ · ЗАРЯД · ОГОНЬ/ЛЁД/АРКАНА", new Vector2(0, 185f));
        Hint("СВАЙП В СВОЕЙ ПОЛОВИНЕ: ВВЕРХ = ОГОНЬ · ВНИЗ = ЛЁД · В СТОРОНУ = АРКАНА", new Vector2(0, 145f));
    }

    private void BuildRhythm()
    {
        Lane("RhythmLeft", 0, -1);
        Lane("RhythmRight", 0, 1);
    }

    private void Axis(string glyph, int sign, Corner corner, Vector2 offset, Vector2 size, string caption)
    {
        var pad = new Pad
        {
            kind = Kind.Axis,
            action = glyph,
            axisSign = sign,
            corner = corner,
            offset = offset,
            size = size,
            idle = new Color(1f, 0.84f, 0.48f, 0.34f),
            live = new Color(1f, 0.93f, 0.68f, 0.9f)
        };
        pad.zone = Zone(pad);
        pad.plate = AcademyUi.Image(pad.zone, "Touch " + glyph, Vector2.zero, size, Color.white, AcademyUi.Sprite("orn_rune")).rectTransform;
        pad.rim = pad.plate.GetComponent<Image>();
        var face = AcademyUi.Image(pad.zone, "Face", Vector2.zero, size * 0.79f, new Color(0.12f, 0.08f, 0.16f, 0.78f), UiKit.Circle);
        var art = AcademyUi.Image(pad.zone, "Glyph", Vector2.zero, size * 0.58f, AcademyUi.Gold, AetherTouch.Glyph(glyph));
        art.preserveAspect = true;
        Label(pad.zone, caption, new Vector2(0, -size.y * 0.5f - 16), size.x + 60f);
        pads.Add(pad);
    }

    private void Button(string action, string glyph, string caption, int player, Corner corner, Vector2 offset, float size, Color tint, string marker)
    {
        var pad = new Pad
        {
            kind = Kind.Button,
            action = action,
            player = player,
            corner = corner,
            offset = offset,
            size = new Vector2(size, size),
            idle = new Color(tint.r, tint.g, tint.b, 0.42f),
            live = new Color(Mathf.Min(1f, tint.r * 1.3f), Mathf.Min(1f, tint.g * 1.3f), Mathf.Min(1f, tint.b * 1.35f), 0.95f)
        };
        pad.zone = Zone(pad);
        pad.plate = AcademyUi.Image(pad.zone, "Touch " + action, Vector2.zero, pad.size, Color.white, AcademyUi.Sprite("orn_rune")).rectTransform;
        pad.rim = pad.plate.GetComponent<Image>();
        AcademyUi.Image(pad.zone, "Face", Vector2.zero, pad.size * 0.79f, new Color(0.12f, 0.08f, 0.16f, 0.84f), UiKit.Circle);
        float artScale = marker != null ? 0.42f : 0.5f;
        var art = AcademyUi.Image(pad.zone, "Glyph", Vector2.zero, pad.size * artScale, tint, AetherTouch.Glyph(glyph));
        art.preserveAspect = true;
        if (action == "Primary")
        {
            pad.knob = art.rectTransform;
            pad.throwRadius = size * 0.28f;
        }
        if (marker != null)
        {
            var mark = AcademyUi.Image(pad.zone, "Mark", new Vector2(0, pad.size.y * 0.33f), Vector2.one * pad.size * 0.24f,
                AcademyUi.Cream, AetherTouch.Glyph(marker));
            mark.preserveAspect = true;
        }
        if (caption != null) Label(pad.zone, caption, new Vector2(0, caption.Length > 2 ? -pad.size.y * 0.5f - 16 : -pad.size.y * 0.5f + 22), pad.size.x + 90f);
        pads.Add(pad);
    }

    private void Rune(string action, string glyph, string caption, string marker, int player, float x, float lift, Color tint)
    {
        Button(action, glyph, caption, player, Corner.BottomLeft, new Vector2(x, lift), 150, tint, marker);
        var pad = pads[pads.Count - 1];
        pad.fit = Fit.BottomRow;
        pad.offset = new Vector2(x, lift);
        Place(pad);
    }

    private void Stick(int player, Corner corner, Vector2 offset, Vector2 size, float head, float throwRadius)
    {
        var pad = new Pad
        {
            kind = Kind.Stick,
            player = player,
            corner = corner,
            offset = offset,
            size = size,
            head = head,
            throwRadius = throwRadius,
            scales = false,
            idle = new Color(1f, 0.84f, 0.48f, 0.34f),
            live = new Color(1f, 0.93f, 0.68f, 0.75f)
        };
        pad.zone = Zone(pad);
        pad.plate = AcademyUi.Image(pad.zone, "Stick base", Vector2.zero, Vector2.one * pad.head, Color.white, AetherTouch.Glyph("ring")).rectTransform;
        pad.rim = pad.plate.GetComponent<Image>();
        pad.plate.anchoredPosition = Offstage;
        pad.knob = AcademyUi.Image(pad.plate, "Stick knob", Vector2.zero, Vector2.one * (pad.head * 0.54f),
            new Color(0.95f, 0.84f, 0.58f, 0.6f), AcademyUi.Sprite("orn_rune")).rectTransform;
        pad.knob.gameObject.SetActive(false);
        AcademyUi.Ring(pad.zone, Vector2.zero, pad.head * 0.83f, new Color(1f, 0.84f, 0.48f, 0.48f));
        AcademyUi.Image(pad.zone, "Stick rest", Vector2.zero, Vector2.one * Mathf.Min(120f, pad.head * 0.43f), new Color(1f, 0.84f, 0.48f, 0.14f),
            AcademyUi.Sprite("orn_rune"));
        Label(pad.zone, "ХОД", new Vector2(size.x * 0.5f - 60f, size.y * 0.5f - 40f), 160f);
        pads.Add(pad);
    }

    private void Surface(int player, int half)
    {
        var pad = new Pad { kind = Kind.Surface, player = player, fit = Fit.Full };
        pad.zone = AcademyUi.Rect(layer, "Gesture surface", Vector2.zero, Vector2.zero);
        Place(pad);
        pads.Add(pad);
    }

    private void Lane(string action, int player, int side)
    {
        var pad = new Pad
        {
            kind = Kind.Button,
            action = action,
            player = player,
            fit = Fit.Split,
            split = side,
            scales = false,
            idle = side < 0 ? new Color(0.62f, 0.44f, 1f, 0.015f) : new Color(0.49f, 0.69f, 0.8f, 0.015f),
            live = side < 0 ? new Color(0.85f, 0.7f, 1f, 0.3f) : new Color(0.7f, 0.9f, 1f, 0.3f)
        };
        pad.zone = AcademyUi.Rect(layer, "Lane zone " + side, Vector2.zero, Vector2.zero);
        pad.rim = AcademyUi.Image(pad.zone, "Lane glow " + side, Vector2.zero, Vector2.zero, pad.idle);
        UiKit.Stretch(pad.rim.rectTransform);
        pad.plate = pad.zone;
        Place(pad);
        pads.Add(pad);
    }

    private void Hint(string value, Vector2 position)
    {
        float width = Players > 1 ? 1220 : 606;
        var ribbon = AcademyUi.Image(layer, "Hint ribbon", position, new Vector2(width, 37), AcademyUi.Ink);
        var label = AcademyUi.Text(ribbon.transform, value, Vector2.zero, new Vector2(width - 14, 36), 21, AcademyUi.Gold);
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
        label.fontSizeMax = 21;
        ribbon.CrossFadeAlpha(0f, 6f, true);
        label.CrossFadeAlpha(0f, 6f, true);
    }

    private void Label(RectTransform parent, string value, Vector2 position, float width)
    {
        AcademyUi.Text(parent, value, position, new Vector2(width, 34), 21, new Color(0.97f, 0.92f, 0.82f, 0.9f));
    }

    private RectTransform Zone(Pad pad)
    {
        var zone = AcademyUi.Rect(layer, "Touch zone " + (pad.action ?? pad.kind.ToString()), Vector2.zero, pad.size);
        pad.zone = zone;
        Place(pad);
        return zone;
    }

    private void Place(Pad pad)
    {
        if (pad.zone == null) return;
        switch (pad.fit)
        {
            case Fit.Full:
                pad.zone.anchorMin = Players > 1
                    ? (pad.player == 0 ? new Vector2(0f, 0f) : new Vector2(0.5f, 0f))
                    : Vector2.zero;
                pad.zone.anchorMax = Players > 1
                    ? (pad.player == 0 ? new Vector2(0.5f, 1f) : new Vector2(1f, 1f))
                    : Vector2.one;
                pad.zone.offsetMin = Vector2.zero;
                pad.zone.offsetMax = Vector2.zero;
                return;
            case Fit.Split:
                float divider = -220f + (AetherTouch.Inset.z - AetherTouch.Inset.x) * 0.5f;
                // Both inner edges use the same origin even at fractional canvas scales.
                pad.zone.pivot = new Vector2(pad.split < 0 ? 1f : 0f, 0.5f);
                pad.zone.anchorMin = new Vector2(pad.split < 0 ? 0f : 0.5f, 0f);
                pad.zone.anchorMax = new Vector2(pad.split < 0 ? 0.5f : 1f, 1f);
                pad.zone.offsetMin = new Vector2(pad.split < 0 ? 0f : divider, 0f);
                pad.zone.offsetMax = new Vector2(pad.split < 0 ? divider : 0f, 0f);
                return;
            case Fit.BottomRow:
                pad.zone.anchorMin = pad.zone.anchorMax = new Vector2(0.5f, 0f);
                pad.zone.pivot = new Vector2(0.5f, 0.5f);
                pad.zone.sizeDelta = pad.size;
                pad.zone.anchoredPosition = new Vector2(pad.offset.x, pad.offset.y + pad.size.y * 0.5f);
                return;
            default:
                Vector2 anchor = pad.corner switch
                {
                    Corner.BottomLeft => new Vector2(0f, 0f),
                    Corner.BottomRight => new Vector2(1f, 0f),
                    Corner.TopRight => new Vector2(1f, 1f),
                    _ => new Vector2(0f, 1f)
                };
                Vector2 sign = new Vector2(anchor.x > 0.5f ? -1f : 1f, anchor.y > 0.5f ? -1f : 1f);
                pad.zone.anchorMin = pad.zone.anchorMax = anchor;
                pad.zone.pivot = new Vector2(0.5f, 0.5f);
                pad.zone.sizeDelta = pad.size;
                pad.zone.anchoredPosition = sign * (pad.offset + pad.size * 0.5f);
                return;
        }
    }

    private static void FitLayer(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(AetherTouch.Inset.x, AetherTouch.Inset.y);
        rect.offsetMax = new Vector2(-AetherTouch.Inset.z, -AetherTouch.Inset.w);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        ReleaseAll();
        input?.ClearTouch();
        synthetic.Clear();
        if (layer != null) Destroy(layer.gameObject);
    }
}
