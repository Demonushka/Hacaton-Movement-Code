using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class UiKit
{
	public static readonly Color Ink = new Color(0.11f, 0.07f, 0.05f, 0.94f);

	public static readonly Color Cream = new Color(0.97f, 0.92f, 0.84f, 1f);

	public static readonly Color Gold = new Color(0.89f, 0.58f, 0.24f, 1f);

	public static readonly Color Blue = new Color(0.45f, 0.66f, 0.78f, 1f);

	public static readonly Color Violet = new Color(0.74f, 0.52f, 0.78f, 1f);

	public static readonly Color Soil = new Color(0.29f, 0.17f, 0.12f, 1f);

	private static TMP_FontAsset fontAsset;

	private static Sprite circle;

	private static Sprite panel;

	private const string Glyphs = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789—·.,!?:;%«»-–+/ ";

	public static TMP_FontAsset FontAsset
	{
		get
		{
			if (fontAsset != null)
			{
				return fontAsset;
			}
			Font font = Resources.Load<Font>("Fonts/UiCyrillic");
			if (font == null)
			{
				font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			}
			if (font == null || Shader.Find("TextMeshPro/Mobile/Distance Field") == null)
			{
				Debug.LogError("Trail UI font failed: need Fonts/UiCyrillic and the TMP distance-field shader.");
				return null;
			}
			fontAsset = TMP_FontAsset.CreateFontAsset(font, 42, 5, GlyphRenderMode.SDFAA, 2048, 2048);
			if (fontAsset == null)
			{
				return null;
			}
			fontAsset.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789—·.,!?:;%«»-–+/ ");
			Texture2D atlasTexture = fontAsset.atlasTexture;
			if (atlasTexture != null)
			{
				atlasTexture.filterMode = FilterMode.Bilinear;
				atlasTexture.anisoLevel = 0;
			}
			Material material = fontAsset.material;
			if (material != null)
			{
				material.SetFloat("_Sharpness", 0.55f);
				material.SetFloat("_PerspectiveFilter", 0f);
				material.SetFloat("_OutlineWidth", 0f);
				material.SetFloat("_OutlineSoftness", 0f);
			}
			return fontAsset;
		}
	}

	public static Sprite Panel
	{
		get
		{
			if (panel != null)
			{
				return panel;
			}
			Texture2D texture2D = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false);
			Color32[] array = new Color32[16];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new Color32(255, 255, 255, 255);
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			texture2D.filterMode = FilterMode.Bilinear;
			panel = Sprite.Create(texture2D, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
			return panel;
		}
	}

	public static Sprite Circle
	{
		get
		{
			if (circle != null)
			{
				return circle;
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			Color32[] array = new Color32[4096];
			float num = 31.5f;
			Vector2 b = new Vector2(num, num);
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float t = Vector2.Distance(new Vector2(j, i), b) / num;
					byte a = (byte)(Mathf.Clamp01(1f - Mathf.SmoothStep(0.78f, 1f, t)) * 255f);
					array[i * 64 + j] = new Color32(255, 255, 255, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			circle = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
			return circle;
		}
	}

	public static RectTransform Stretch(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		return component;
	}

	public static Image Image(Transform parent, string name, Color color, bool raycast = false)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Image component = gameObject.GetComponent<Image>();
		component.sprite = Panel;
		component.type = UnityEngine.UI.Image.Type.Simple;
		component.color = color;
		component.raycastTarget = raycast;
		return component;
	}

	public static TMP_Text Label(Transform parent, string value, int size, TextAnchor align, Color color, bool singleLine = false)
	{
		GameObject gameObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		TextMeshProUGUI component = gameObject.GetComponent<TextMeshProUGUI>();
		TMP_FontAsset tMP_FontAsset = (component.font = FontAsset);
		if (tMP_FontAsset != null && tMP_FontAsset.material != null)
		{
			component.fontSharedMaterial = tMP_FontAsset.material;
		}
		component.text = value ?? "";
		component.fontSize = Mathf.Max(8, size);
		component.alignment = ToAlign(align);
		component.color = color;
		component.richText = false;
		component.enableAutoSizing = false;
		component.textWrappingMode = ((!singleLine) ? TextWrappingModes.Normal : TextWrappingModes.NoWrap);
		component.overflowMode = ((!singleLine) ? TextOverflowModes.Truncate : TextOverflowModes.Overflow);
		component.raycastTarget = false;
		component.extraPadding = true;
		component.margin = Vector4.zero;
		component.lineSpacing = 0f;
		component.parseCtrlCharacters = true;
		RectTransform rectTransform = component.rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		rectTransform.localScale = Vector3.one;
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = component.fontSize * 1.35f;
		layoutElement.preferredHeight = layoutElement.minHeight;
		layoutElement.flexibleWidth = 1f;
		layoutElement.flexibleHeight = 0f;
		gameObject.AddComponent<TextBlock>();
		return component;
	}

	private static TextAlignmentOptions ToAlign(TextAnchor align)
	{
		return align switch
		{
			TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft, 
			TextAnchor.UpperCenter => TextAlignmentOptions.Top, 
			TextAnchor.UpperRight => TextAlignmentOptions.TopRight, 
			TextAnchor.MiddleLeft => TextAlignmentOptions.Left, 
			TextAnchor.MiddleRight => TextAlignmentOptions.Right, 
			TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft, 
			TextAnchor.LowerCenter => TextAlignmentOptions.Bottom, 
			TextAnchor.LowerRight => TextAlignmentOptions.BottomRight, 
			_ => TextAlignmentOptions.Center, 
		};
	}

	public static Button Button(Transform parent, string label, UnityAction onClick, int fontSize = 26, float height = 72f)
	{
		Image image = Image(parent, label, Color.white, raycast: true);
		Button button = image.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.normalColor = new Color(0.28f, 0.15f, 0.09f, 0.94f);
		colors.highlightedColor = new Color(0.48f, 0.28f, 0.16f, 0.96f);
		colors.pressedColor = new Color(0.16f, 0.09f, 0.06f, 0.96f);
		colors.selectedColor = colors.highlightedColor;
		colors.fadeDuration = 0.16f;
		button.colors = colors;
		button.onClick.AddListener(onClick);
		RectTransform rectTransform = Label(image.transform, label, fontSize, TextAnchor.MiddleCenter, Cream, singleLine: true).rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = new Vector2(16f, 4f);
		rectTransform.offsetMax = new Vector2(-16f, -4f);
		LayoutElement layoutElement = image.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = height;
		layoutElement.minHeight = height;
		layoutElement.flexibleWidth = 1f;
		return button;
	}

	public static Bar VerticalBar(Transform parent, string name, Color fill)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Slider));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 160f);
		Image image = Image(gameObject.transform, "Background", new Color(0.08f, 0.05f, 0.04f, 0.9f), raycast: true);
		Stretch(image.rectTransform);
		GameObject gameObject2 = new GameObject("Fill Area", typeof(RectTransform));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(8f, 8f);
		component.offsetMax = new Vector2(-8f, -8f);
		RectTransform rectTransform = Image(gameObject2.transform, "Fill", fill).rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		GameObject gameObject3 = new GameObject("Handle Slide Area", typeof(RectTransform));
		gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component2 = gameObject3.GetComponent<RectTransform>();
		component2.anchorMin = Vector2.zero;
		component2.anchorMax = Vector2.one;
		component2.offsetMin = new Vector2(4f, 8f);
		component2.offsetMax = new Vector2(-4f, -8f);
		Image image2 = Image(gameObject3.transform, "Handle", Cream, raycast: true);
		RectTransform rectTransform2 = image2.rectTransform;
		rectTransform2.sizeDelta = new Vector2(0f, 28f);
		RectTransform rectTransform3 = Image(image.transform, "Threshold", Cream).rectTransform;
		rectTransform3.anchorMin = new Vector2(0f, 0.3f);
		rectTransform3.anchorMax = new Vector2(1f, 0.3f);
		rectTransform3.sizeDelta = new Vector2(10f, 3f);
		rectTransform3.anchoredPosition = Vector2.zero;
		Slider component3 = gameObject.GetComponent<Slider>();
		component3.fillRect = rectTransform;
		component3.handleRect = rectTransform2;
		component3.targetGraphic = image2;
		component3.direction = Slider.Direction.BottomToTop;
		component3.minValue = 0f;
		component3.maxValue = 255f;
		component3.wholeNumbers = true;
		SliderDragRelay drag = gameObject.AddComponent<SliderDragRelay>();
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredWidth = 120f;
		layoutElement.minWidth = 96f;
		layoutElement.preferredHeight = 160f;
		layoutElement.minHeight = 120f;
		layoutElement.flexibleHeight = 1f;
		layoutElement.flexibleWidth = 1f;
		return new Bar
		{
			Slider = component3,
			Mark = rectTransform3,
			Drag = drag
		};
	}

	public static Slider HorizontalSlider(Transform parent, float min, float max, float value)
	{
		GameObject gameObject = DefaultControls.CreateSlider(default);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		Slider component = gameObject.GetComponent<Slider>();
		component.minValue = min;
		component.maxValue = max;
		component.wholeNumbers = true;
		component.value = value;
		Tint(gameObject.transform, "Background", new Color(0.16f, 0.1f, 0.08f, 1f));
		Tint(gameObject.transform, "Fill Area/Fill", Gold);
		Tint(gameObject.transform, "Handle Slide Area/Handle", Cream);
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = 88f;
		layoutElement.minHeight = 88f;
		RectTransform rectTransform = gameObject.transform.Find("Handle Slide Area/Handle") as RectTransform;
		if (rectTransform != null)
		{
			rectTransform.sizeDelta = new Vector2(72f, 0f);
		}
		layoutElement.flexibleWidth = 1f;
		return component;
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
		VerticalLayoutGroup verticalLayoutGroup = rt.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 16f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 16, 16);
		verticalLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
	}

	private static void Tint(Transform root, string path, Color color)
	{
		Transform transform = root.Find(path);
		if (!(transform == null))
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.color = color;
			}
		}
	}
}
