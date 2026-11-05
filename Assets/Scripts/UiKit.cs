using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class UiKit
{
    public static readonly Color Ink = new Color(0.11f, 0.07f, 0.05f, 0.94f);
    public static readonly Color Cream = new Color(0.97f, 0.92f, 0.84f, 1f);
    public static readonly Color Gold = new Color(0.89f, 0.58f, 0.24f, 1f);
    public static readonly Color Blue = new Color(0.45f, 0.66f, 0.78f, 1f);
    public static readonly Color Violet = new Color(0.74f, 0.52f, 0.78f, 1f);
    public static readonly Color Soil = new Color(0.29f, 0.17f, 0.12f, 1f);

    static Font font;
    static Sprite circle;
    static Sprite panel;

    public static Font Font
    {
        get
        {
            if (font != null) return font;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
            {
                const string glyphs =
                    "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя" +
                    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                    " .,!?:;…—-«»\"'()/ %+·\n";
                font.RequestCharactersInTexture(glyphs, 128, FontStyle.Normal);
            }
            return font;
        }
    }

    public static Sprite Panel
    {
        get
        {
            if (panel != null) return panel;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            panel = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100);
            return panel;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var pixels = new Color32[n * n];
            float radius = (n - 1) * 0.5f;
            var center = new Vector2(radius, radius);
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / radius;
                    byte a = (byte)(Mathf.Clamp01(1f - Mathf.SmoothStep(0.78f, 1f, d)) * 255);
                    pixels[y * n + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100);
            return circle;
        }
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Image(Transform parent, string name, Color color, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = Panel;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static Text Label(Transform parent, string value, int size, TextAnchor align, Color color)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = Font;
        text.text = value;
        const int atlas = 128;
        int drawn = Mathf.Max(size, 48);
        text.fontSize = atlas;
        text.alignment = align;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.resizeTextForBestFit = false;
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one * (drawn / (float)atlas);
        int breaks = string.IsNullOrEmpty(value) ? 1 : Mathf.Max(1, value.Split('\n').Length);
        var layout = go.AddComponent<LayoutElement>();
        layout.minHeight = drawn * 1.45f * breaks;
        layout.preferredHeight = -1f;
        layout.flexibleWidth = 1;
        return text;
    }

    public static Button Button(Transform parent, string label, UnityAction onClick)
    {
        var image = Image(parent, label, Color.white, true);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.28f, 0.15f, 0.09f, 0.94f);
        colors.highlightedColor = new Color(0.48f, 0.28f, 0.16f, 0.96f);
        colors.pressedColor = new Color(0.16f, 0.09f, 0.06f, 0.96f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        var text = Label(image.transform, label, 52, TextAnchor.MiddleCenter, Cream);
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(12, 6);
        rt.offsetMax = new Vector2(-12, -6);

        var layout = image.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 156;
        layout.minHeight = 140;
        layout.flexibleWidth = 1;
        return button;
    }

    public static Bar VerticalBar(Transform parent, string name, Color fill)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(100, 220);

        var background = Image(root.transform, "Background", new Color(0.08f, 0.05f, 0.04f, 0.9f), true);
        Stretch(background.rectTransform);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        var fillAreaRt = fillArea.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = Vector2.zero;
        fillAreaRt.anchorMax = Vector2.one;
        fillAreaRt.offsetMin = new Vector2(8, 8);
        fillAreaRt.offsetMax = new Vector2(-8, -8);

        var fillImage = Image(fillArea.transform, "Fill", fill);
        var fillRt = fillImage.rectTransform;
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        var handleAreaRt = handleArea.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(4, 8);
        handleAreaRt.offsetMax = new Vector2(-4, -8);

        var handle = Image(handleArea.transform, "Handle", Cream, true);
        var handleRt = handle.rectTransform;
        handleRt.sizeDelta = new Vector2(0, 44);

        var mark = Image(background.transform, "Threshold", Cream);
        var markRt = mark.rectTransform;
        markRt.anchorMin = new Vector2(0f, 0.3f);
        markRt.anchorMax = new Vector2(1f, 0.3f);
        markRt.sizeDelta = new Vector2(10, 3);
        markRt.anchoredPosition = Vector2.zero;

        var slider = root.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.BottomToTop;
        slider.minValue = 0;
        slider.maxValue = 255;
        slider.wholeNumbers = true;
        var drag = root.AddComponent<SliderDragRelay>();

        var layout = root.AddComponent<LayoutElement>();
        layout.preferredWidth = 180;
        layout.minWidth = 140;
        layout.preferredHeight = 420;
        layout.flexibleHeight = 1;
        layout.flexibleWidth = 1;

        return new Bar { Slider = slider, Mark = markRt, Drag = drag };
    }

    public static Slider HorizontalSlider(Transform parent, float min, float max, float value)
    {
        var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.transform.SetParent(parent, false);
        var slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = true;
        slider.value = value;
        Tint(go.transform, "Background", new Color(0.16f, 0.10f, 0.08f, 1f));
        Tint(go.transform, "Fill Area/Fill", Gold);
        Tint(go.transform, "Handle Slide Area/Handle", Cream);
        var layout = go.AddComponent<LayoutElement>();
        layout.preferredHeight = 88;
        layout.minHeight = 88;
        var handle = go.transform.Find("Handle Slide Area/Handle") as RectTransform;
        if (handle != null) handle.sizeDelta = new Vector2(64, 0);
        layout.flexibleWidth = 1;
        return slider;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void Column(RectTransform rt)
    {
        var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 16;
        layout.padding = new RectOffset(20, 20, 16, 16);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    static void Tint(Transform root, string path, Color color)
    {
        var child = root.Find(path);
        if (child == null) return;
        var image = child.GetComponent<Image>();
        if (image != null) image.color = color;
    }
}

public sealed class Bar
{
    public Slider Slider;
    public RectTransform Mark;
    public SliderDragRelay Drag;
}

public sealed class SliderDragRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool Dragging;

    public void OnPointerDown(PointerEventData eventData) => Dragging = true;
    public void OnPointerUp(PointerEventData eventData) => Dragging = false;
    void OnDisable() => Dragging = false;
}
