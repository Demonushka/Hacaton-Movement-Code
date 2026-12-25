using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class AcademyUi
{
    public static readonly Color Ink = new Color(0.105f, 0.078f, 0.155f, 0.94f);
    public static readonly Color Gold = new Color(0.95f, 0.84f, 0.58f);
    public static readonly Color Cream = new Color(0.97f, 0.92f, 0.82f);
    public static readonly Color Violet = new Color(0.79f, 0.61f, 1f);
    public static readonly Color Cyan = new Color(0.44f, 0.87f, 0.91f);
    private static readonly Dictionary<string, Sprite> Art = new Dictionary<string, Sprite>();

    public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>();
        Place(rect, position, size);
        return rect;
    }

    public static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static Image Image(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        var image = UiKit.Image(parent, name, color);
        image.sprite = sprite != null ? sprite : UiKit.Panel;
        Place(image.rectTransform, position, size);
        return image;
    }

    public static TMP_Text Text(Transform parent, string value, Vector2 position, Vector2 size, int fontSize = 26, Color? color = null)
    {
        var rect = Rect(parent, "Text", position, size);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = UiKit.FontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = color ?? Cream;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }

    // Row-major order in the 5 x 5 academy_icons sheet.
    public enum Emblem
    {
        Play, Settings, Book, Letter, Exit,
        Back, Next, Potion, Swords, Wing,
        Home, Retry, Keys, Sound, Muted,
        Wand, Touch, Flag, Pause, Shield,
        Pair, Close, Chest, Help, Gem
    }

    public static Sprite Icon(Emblem emblem)
    {
        int i = (int)emblem;
        return Illustration("academy_icons", i % 5 * 128, i / 5 * 128, 128, 128);
    }

    public static Button Button(Transform parent, string value, Vector2 position, Vector2 size, UnityAction clicked)
    {
        var image = Image(parent, value, position, size, Color.white, Sprite("orn_tab"));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.87f, 0.83f, 0.94f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.75f, 0.62f, 0.78f);
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("click");
            clicked?.Invoke();
        });
        Emblem symbol = value == "Пауза" ? Emblem.Pause : value == "К маяку" ? Emblem.Flag : Emblem.Home;
        float side = Mathf.Min(38f, size.y * 0.62f);
        var badge = Image(image.transform, "Emblem", new Vector2(-size.x * 0.38f + side / 2, 0),
            Vector2.one * side, Color.white, Icon(symbol));
        badge.raycastTarget = false;
        var caption = Text(image.transform, value, new Vector2(side / 2 + 3, 0),
            size - new Vector2(side + 42, 8), 25, Gold);
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 17;
        caption.fontSizeMax = 25;
        var outline = image.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.55f);
        outline.effectDistance = new Vector2(1, -1);
        return button;
    }

    public static Image Bar(Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var track = Image(parent, "Bar track", position, size, new Color(0.1f, 0.06f, 0.03f, 0.92f));
        var fill = Image(track.transform, "Fill", Vector2.zero, size, color);
        fill.rectTransform.pivot = new Vector2(0, 0.5f);
        fill.rectTransform.anchorMin = fill.rectTransform.anchorMax = new Vector2(0, 0.5f);
        return fill;
    }

    public static void Fill(Image fill, float fraction)
    {
        fill.rectTransform.localScale = new Vector3(Mathf.Clamp01(fraction), 1, 1);
    }

    private static Sprite halo;
    public static Sprite Halo
    {
        get
        {
            if (halo != null) return halo;
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x - 47.5f, y - 47.5f).magnitude / 48;
                    float alpha = 1 - Mathf.SmoothStep(0, 1, distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            halo = UnityEngine.Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
            return halo;
        }
    }

    // Coordinates in the painted sheets are measured from the top left.
    public static Sprite Illustration(string sheet, int x, int y, int width, int height)
    {
        string key = sheet + "_" + x + "_" + y + "_" + width + "_" + height;
        if (Art.TryGetValue(key, out var cached) && cached != null) return cached;
        var texture = Resources.Load<Texture2D>("Art/" + sheet);
        var rect = new Rect(x, texture.height - y - height, width, height);
        var sprite = UnityEngine.Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        Art[key] = sprite;
        return sprite;
    }

    public static Sprite Sprite(string key)
    {
        if (Art.TryGetValue(key, out var cached)) return cached;
        Sprite best = null;
        float area = 0;
        foreach (var sprite in Resources.LoadAll<Sprite>("Art/" + key))
        {
            float candidate = sprite.rect.width * sprite.rect.height;
            if (candidate <= area) continue;
            best = sprite;
            area = candidate;
        }
        if (best == null)
        {
            var texture = Resources.Load<Texture2D>("Art/" + key);
            if (texture != null)
                best = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }
        Art[key] = best;
        return best;
    }

    // Decorative rings share the same small texture as the touch controls.
    public static RectTransform Ring(Transform parent, Vector2 centre, float diameter, Color tint)
    {
        var rim = Image(parent, "Sigil", centre, Vector2.one * diameter, tint, AetherTouch.Glyph(diameter >= 180 ? "inlay" : "ring"));
        rim.raycastTarget = false;
        return rim.rectTransform;
    }

    public static void Diamond(Transform parent, Vector2 centre, float size, Color tint)
    {
        var gem = Image(parent, "Inlay", centre, Vector2.one * size, tint);
        gem.raycastTarget = false;
        gem.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
    }

    public static void Cover(Image image)
    {
        image.raycastTarget = false;
        var fit = image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }

    public static Image Background(Transform parent, string key, float alpha = 0.48f)
    {
        var image = UiKit.Image(parent, "Academy background", new Color(1, 1, 1, alpha));
        image.sprite = Sprite(key);
        UiKit.Stretch(image.rectTransform);
        return image;
    }
}
