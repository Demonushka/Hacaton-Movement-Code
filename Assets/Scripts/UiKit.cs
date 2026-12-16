using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Процедурная фабрика интерфейса проекта: палитра, кириллический TMP-шрифт,
/// генерируемые спрайты и готовые элементы UGUI (подпись, кнопка, индикатор канала,
/// ползунок, круглая иконка). Префабы не используются - весь интерфейс строится кодом.
/// </summary>
/// <remarks>
/// Класс статический; кэшируются только шрифт и спрайты. Вызывать из главного потока Unity.
/// Все построители добавляют LayoutElement и рассчитывают на layout-группу у родителя.
/// Используется в TrailGame, AlchemyCampaign, AlchemyBook, AlchemyShelf и DialogueReel.
/// </remarks>
public static class UiKit
{
	public static readonly Color Ink = new Color(0.11f, 0.07f, 0.05f, 0.94f);

	public static readonly Color Cream = new Color(0.97f, 0.92f, 0.84f, 1f);

	public static readonly Color Gold = new Color(0.89f, 0.58f, 0.24f, 1f);

	public static readonly Color Blue = new Color(0.45f, 0.66f, 0.78f, 1f);

	public static readonly Color Green = new Color(0.47f, 0.78f, 0.52f, 1f);

	public static readonly Color Violet = new Color(0.74f, 0.52f, 0.78f, 1f);

	public static readonly Color Soil = new Color(0.29f, 0.17f, 0.12f, 1f);

	public static readonly Color Rim = new Color(0.839f, 0.651f, 0.302f, 0.7f);

	public static readonly Color Well = new Color(0.286f, 0.2f, 0.149f, 0.96f);

	public static readonly Color PlateEdge = new Color(0.84f, 0.65f, 0.3f, 0.95f);

	public static readonly Color PlateInk = new Color(0.15f, 0.08f, 0.05f, 0.94f);

	private static TMP_FontAsset fontAsset;

	private static Sprite circle;

	private static Sprite heart;

	private static Sprite panel;

	private const string Glyphs = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789—·.,!?:;%«»-–+/ ";

	/// <summary>
	/// TMP-шрифт с кириллицей: создаётся один раз из Resources/Fonts/UiCyrillic
	/// (атлас 2048x2048, SDFAA) и кэшируется.
	/// </summary>
	/// <returns>Готовый TMP_FontAsset или null, если нет шрифта либо шейдера TextMeshPro/Mobile/Distance Field.</returns>
	/// <remarks>При неудаче пишет Debug.LogError; весь текст интерфейса в этом случае не отобразится.</remarks>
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

	/// <summary>Белая текстура 4x4 со скруглёнными углами - фон панелей и кнопок. Генерируется один раз.</summary>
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

	/// <summary>Круг с антиалиасингом - основа круглых иконок и индикаторов. Генерируется один раз.</summary>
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
					byte a = (byte)(Mathf.Clamp01(1f - Mathf.SmoothStep(0.88f, 1f, t)) * 255f);
					array[i * 64 + j] = new Color32(255, 255, 255, a);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			circle = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
			return circle;
		}
	}

	/// <summary>Спрайт сердца для индикатора здоровья в боевом режиме. Генерируется один раз.</summary>
	public static Sprite Heart
	{
		get
		{
			if (heart != null)
			{
				return heart;
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			Color32[] array = new Color32[4096];
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float x = (j - 31.5f) / 22f;
					float y = (i - 28f) / 22f;
					float a = x * x + y * y - 1f;
					float v = a * a * a - x * x * y * y * y;
					array[i * 64 + j] = v <= 0f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply();
			texture2D.filterMode = FilterMode.Bilinear;
			heart = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
			return heart;
		}
	}

	/// <summary>Создаёт пустой контейнер с RectTransform, растянутый на весь родитель.</summary>
	/// <param name="parent">Родительский объект (обычно safe-area канваса).</param>
	/// <param name="name">Имя создаваемого объекта в иерархии.</param>
	/// <returns>RectTransform нового контейнера с нулевыми отступами и якорями 0..1.</returns>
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

	/// <summary>Создаёт Image со спрайтом Panel и заданным цветом.</summary>
	/// <param name="parent">Родительский объект.</param>
	/// <param name="name">Имя объекта; используется и как идентификатор при поиске по имени.</param>
	/// <param name="color">Цвет заливки.</param>
	/// <param name="raycast">true, если по картинке нужно кликать; для декора оставить false.</param>
	/// <returns>Созданный компонент Image.</returns>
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

	/// <summary>Создаёт текстовый элемент с проектным шрифтом, растянутый на родителя.</summary>
	/// <param name="parent">Родительский объект, желательно с layout-группой.</param>
	/// <param name="value">Текст; null заменяется пустой строкой.</param>
	/// <param name="size">Условный размер: фактический fontSize = max(22, round(size * 1.4)).</param>
	/// <param name="align">Выравнивание, переводится в TextAlignmentOptions.</param>
	/// <param name="color">Цвет текста.</param>
	/// <param name="singleLine">true - без переноса и с выходом за границы; false - перенос и усечение.</param>
	/// <returns>TMP_Text с добавленными LayoutElement (minHeight = fontSize * 1.35) и TextBlock.</returns>
	/// <remarks>Высоту длинного текста вызывающий правит через LayoutElement (см. AlchemyCampaign.PaintBrew).</remarks>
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
		component.fontSize = Mathf.Max(22, Mathf.RoundToInt(size * 1.4f));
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

	/// <summary>Создаёт кнопку: подложка, фирменная ColorBlock, подпись и LayoutElement.</summary>
	/// <param name="parent">Родительский объект с layout-группой.</param>
	/// <param name="label">Одновременно текст кнопки и имя GameObject - используется как идентификатор.</param>
	/// <param name="onClick">Обработчик нажатия, добавляется в button.onClick.</param>
	/// <param name="fontSize">Условный размер подписи (см. Label).</param>
	/// <param name="height">Базовая высота; фактическая minHeight = height * 1.25.</param>
	/// <returns>Готовый компонент Button.</returns>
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
		RectTransform rectTransform = Label(image.transform, label, fontSize, TextAnchor.MiddleCenter, Cream, singleLine: false).rectTransform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = new Vector2(18f, 8f);
		rectTransform.offsetMax = new Vector2(-18f, -8f);
		LayoutElement layoutElement = image.gameObject.AddComponent<LayoutElement>();
		layoutElement.preferredHeight = height * 1.25f;
		layoutElement.minHeight = height * 1.25f;
		layoutElement.flexibleWidth = 1f;
		return button;
	}

	/// <summary>Создаёт вертикальный индикатор канала: Slider 0..255, фон, заполнение, ручка, метка порога.</summary>
	/// <param name="parent">Родительский объект с layout-группой.</param>
	/// <param name="name">Имя корневого объекта индикатора.</param>
	/// <param name="fill">Цвет заполнения и ручки.</param>
	/// <returns>Bar - обёртка над Slider, RectTransform метки порога и SliderDragRelay.</returns>
	/// <remarks>SliderDragRelay даёт флаг Dragging: индикатор работает как ползунок-заменитель датчика.</remarks>
	public static Bar VerticalBar(Transform parent, string name, Color fill)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Slider));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(128f, 240f);
		Image image = Image(gameObject.transform, "Background", PlateEdge, raycast: true);
		Stretch(image.rectTransform);
		Image well = Image(image.transform, "Well", new Color(0.07f, 0.04f, 0.03f, 0.97f), raycast: false);
		Stretch(well.rectTransform);
		well.rectTransform.offsetMin = new Vector2(1.5f, 1.5f);
		well.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);
		GameObject gameObject2 = new GameObject("Fill Area", typeof(RectTransform));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(5f, 5f);
		component.offsetMax = new Vector2(-5f, -5f);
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
		Image image2 = Image(gameObject3.transform, "Handle", fill, raycast: true);
		RectTransform rectTransform2 = image2.rectTransform;
		rectTransform2.sizeDelta = new Vector2(0f, 36f);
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
		layoutElement.preferredWidth = 152f;
		layoutElement.minWidth = 124f;
		layoutElement.preferredHeight = 240f;
		layoutElement.minHeight = 180f;
		layoutElement.flexibleHeight = 1f;
		layoutElement.flexibleWidth = 1f;
		return new Bar
		{
			Slider = component3,
			Mark = rectTransform3,
			Drag = drag
		};
	}

	/// <summary>Создаёт горизонтальный целочисленный ползунок в палитре проекта.</summary>
	/// <param name="parent">Родительский объект с layout-группой.</param>
	/// <param name="min">Нижняя граница значения.</param>
	/// <param name="max">Верхняя граница значения.</param>
	/// <param name="value">Начальное значение.</param>
	/// <returns>Созданный Slider (preferredHeight = 88).</returns>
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

	/// <summary>Растягивает существующий RectTransform на весь родитель: якоря 0..1, отступы 0.</summary>
	/// <param name="rt">Целевой RectTransform.</param>
	public static void Stretch(RectTransform rt)
	{
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
	}

	/// <summary>Добавляет VerticalLayoutGroup с проектными отступами (spacing 16, padding 20/20/16/16).</summary>
	/// <param name="rt">RectTransform контейнера, которому нужна колоночная раскладка.</param>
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

	/// <summary>Оформляет Image как пластину: рамка PlateEdge и внутренний PlateWell с отступом inset.</summary>
	/// <param name="plate">Целевой Image; null - выход без изменений.</param>
	/// <param name="inset">Отступ внутренней части в пикселях.</param>
	/// <remarks>Идемпотентен: существующий дочерний PlateWell переиспользуется.</remarks>
	public static void DressPlate(Image plate, float inset = 3f)
	{
		if (plate == null)
		{
			return;
		}
		plate.sprite = Panel;
		plate.color = PlateEdge;
		Transform existing = plate.transform.Find("PlateWell");
		Image well = existing != null ? existing.GetComponent<Image>() : Image(plate.transform, "PlateWell", PlateInk, raycast: false);
		well.sprite = Panel;
		well.color = PlateInk;
		well.raycastTarget = false;
		RectTransform fill = well.rectTransform;
		Stretch(fill);
		fill.offsetMin = new Vector2(inset, inset);
		fill.offsetMax = new Vector2(-inset, -inset);
		fill.SetAsFirstSibling();
	}

	/// <summary>Оформляет Image как круг с ободком Rim и внутренним Well.</summary>
	/// <param name="plate">Целевой Image.</param>
	/// <param name="inset">Доля размера, на которую внутренняя часть меньше ободка.</param>
	public static void DressCircle(Image plate, float inset = 0.035f)
	{
		DressCircle(plate, inset, Rim, Well);
	}

	/// <summary>Оформляет Image как круг с произвольными цветами ободка и внутренней части.</summary>
	/// <param name="plate">Целевой Image.</param>
	/// <param name="inset">Доля размера внутренней части.</param>
	/// <param name="rim">Цвет ободка.</param>
	/// <param name="wellColor">Цвет внутренней части.</param>
	/// <remarks>Идемпотентен: существующий дочерний Fill переиспользуется.</remarks>
	public static void DressCircle(Image plate, float inset, Color rim, Color wellColor)
	{
		plate.sprite = Circle;
		plate.preserveAspect = true;
		plate.color = rim;
		Transform existing = plate.transform.Find("Fill");
		Image well = existing != null ? existing.GetComponent<Image>() : Image(plate.transform, "Fill", wellColor, raycast: false);
		well.sprite = Circle;
		well.preserveAspect = true;
		well.color = wellColor;
		well.raycastTarget = false;
		RectTransform fill = well.rectTransform;
		fill.anchorMin = new Vector2(inset, inset);
		fill.anchorMax = new Vector2(1f - inset, 1f - inset);
		fill.offsetMin = Vector2.zero;
		fill.offsetMax = Vector2.zero;
		fill.SetAsFirstSibling();
	}

	/// <summary>Выделяет круглую кнопку золотым ободком (inset 0.1).</summary>
	/// <param name="target">Любой компонент; берётся Image с того же объекта. null или отсутствие Image - выход.</param>
	public static void EmphasizeCircle(Component target)
	{
		Image plate = target != null ? target.GetComponent<Image>() : null;
		if (plate == null)
		{
			return;
		}
		DressCircle(plate, 0.1f, new Color(0.95f, 0.78f, 0.4f, 1f), new Color(0.1f, 0.055f, 0.03f, 0.98f));
	}

	/// <summary>Создаёт круглую кнопку-иконку с глифом цвета Cream.</summary>
	/// <param name="parent">Родительский объект.</param>
	/// <param name="glyph">Спрайт пиктограммы; при null иконка остаётся пустым кругом.</param>
	/// <param name="onClick">Обработчик нажатия.</param>
	/// <param name="size">Диаметр кнопки в пикселях.</param>
	/// <returns>Готовый Button с фиксированным размером (не растягивается layout-группой).</returns>
	public static Button RoundIcon(Transform parent, Sprite glyph, UnityAction onClick, float size = 88f)
	{
		return RoundIcon(parent, glyph, onClick, size, Cream);
	}

	/// <summary>Создаёт круглую кнопку-иконку с произвольным цветом глифа.</summary>
	/// <param name="parent">Родительский объект.</param>
	/// <param name="glyph">Спрайт пиктограммы; при null глиф отключается.</param>
	/// <param name="onClick">Обработчик нажатия.</param>
	/// <param name="size">Диаметр кнопки в пикселях.</param>
	/// <param name="glyphColor">Цвет пиктограммы.</param>
	/// <returns>Готовый Button; позицию вызывающий задаёт сам.</returns>
	public static Button RoundIcon(Transform parent, Sprite glyph, UnityAction onClick, float size, Color glyphColor)
	{
		Image plate = Image(parent, "Icon", Rim, raycast: true);
		DressCircle(plate);
		RectTransform rect = plate.rectTransform;
		rect.sizeDelta = new Vector2(size, size);
		LayoutElement layout = plate.gameObject.AddComponent<LayoutElement>();
		layout.minWidth = size;
		layout.minHeight = size;
		layout.preferredWidth = size;
		layout.preferredHeight = size;
		layout.flexibleWidth = 0f;
		layout.flexibleHeight = 0f;
		layout.ignoreLayout = false;
		Button button = plate.gameObject.AddComponent<Button>();
		button.targetGraphic = plate;
		ColorBlock colors = button.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = new Color(1f, 0.95f, 0.85f, 1f);
		colors.pressedColor = new Color(0.82f, 0.78f, 0.7f, 1f);
		colors.selectedColor = Color.white;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		button.onClick.AddListener(onClick);
		Image art = Image(plate.transform, "Glyph", glyphColor, raycast: false);
		if (glyph != null)
		{
			art.sprite = glyph;
		}
		else
		{
			art.enabled = false;
		}
		art.preserveAspect = true;
		art.rectTransform.anchorMin = new Vector2(0.22f, 0.22f);
		art.rectTransform.anchorMax = new Vector2(0.78f, 0.78f);
		art.rectTransform.offsetMin = Vector2.zero;
		art.rectTransform.offsetMax = Vector2.zero;
		art.transform.SetAsLastSibling();
		return button;
	}

	/// <summary>Пиктограмма паузы (две вертикальные полосы). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite PauseGlyph => pauseGlyph != null ? pauseGlyph : (pauseGlyph = DrawBars(18, 14, 10, 36, 36, 14, 10, 36));

	/// <summary>Пиктограмма воспроизведения (треугольник). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite PlayGlyph => playGlyph != null ? playGlyph : (playGlyph = DrawPlay());

	/// <summary>Пиктограмма настроек (ползунки). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite SlidersGlyph => slidersGlyph != null ? slidersGlyph : (slidersGlyph = DrawSliders());

	/// <summary>Пиктограмма «назад» (стрелка). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite BackGlyph
	{
		get
		{
			if (backGlyph == null || backGlyphRev != 2)
			{
				backGlyph = DrawBack();
				backGlyphRev = 2;
			}
			return backGlyph;
		}
	}

	/// <summary>Пиктограмма справки (вопросительный знак). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite HelpGlyph => helpGlyph != null ? helpGlyph : (helpGlyph = DrawHelp());

	/// <summary>Пиктограмма «ещё» (три точки). Рисуется попиксельно и кэшируется.</summary>
	public static Sprite MoreGlyph => moreGlyph != null ? moreGlyph : (moreGlyph = DrawDots());

	private static Sprite pauseGlyph;

	private static Sprite playGlyph;

	private static Sprite slidersGlyph;

	private static Sprite backGlyph;

	private static int backGlyphRev;

	private static Sprite helpGlyph;

	private static Sprite moreGlyph;

	private static Sprite DrawBars(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh)
	{
		return Draw((tex) =>
		{
			Stamp(tex, ax, ay, aw, ah);
			Stamp(tex, bx, by, bw, bh);
		});
	}

	private static Sprite DrawPlay()
	{
		return Draw((tex) =>
		{
			for (int y = 14; y < 50; y++)
			{
				float u = (y - 14) / 36f;
				int left = 20;
				int right = 20 + Mathf.RoundToInt((u < 0.5f ? u * 2f : (1f - u) * 2f) * 26f);
				Stamp(tex, left, y, Mathf.Max(2, right - left), 1);
			}
		});
	}

	private static Sprite DrawSliders()
	{
		return Draw((tex) =>
		{
			Stamp(tex, 16, 12, 8, 40);
			Stamp(tex, 40, 12, 8, 40);
			Stamp(tex, 13, 36, 14, 10);
			Stamp(tex, 37, 20, 14, 10);
		});
	}

	private static Sprite DrawBack()
	{
		return Draw((tex) =>
		{
			Stamp(tex, 24, 29, 30, 6);
			for (int i = 0; i <= 14; i++)
			{
				Stamp(tex, 12 + i, 32 + i - 2, 6, 5);
				Stamp(tex, 12 + i, 32 - i - 2, 6, 5);
			}
		});
	}

	private static Sprite DrawHelp()
	{
		return Draw((tex) =>
		{
			Stamp(tex, 22, 40, 20, 8);
			Stamp(tex, 34, 28, 8, 14);
			Stamp(tex, 26, 24, 16, 8);
			Stamp(tex, 28, 12, 8, 8);
		});
	}

	private static Sprite DrawDots()
	{
		return Draw((tex) =>
		{
			Stamp(tex, 10, 26, 12, 12);
			Stamp(tex, 26, 26, 12, 12);
			Stamp(tex, 42, 26, 12, 12);
		});
	}

	private static Sprite Draw(Action<Texture2D> paint)
	{
		Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
		texture.wrapMode = TextureWrapMode.Clamp;
		texture.filterMode = FilterMode.Bilinear;
		Color[] pixels = new Color[64 * 64];
		texture.SetPixels(pixels);
		paint(texture);
		texture.Apply();
		return Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static void Stamp(Texture2D texture, int x, int y, int w, int h)
	{
		Color color = Cream;
		int x1 = Mathf.Min(texture.width - 1, x + w - 1);
		int y1 = Mathf.Min(texture.height - 1, y + h - 1);
		for (int j = Mathf.Max(0, y); j <= y1; j++)
		{
			for (int i = Mathf.Max(0, x); i <= x1; i++)
			{
				texture.SetPixel(i, j, color);
			}
		}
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
