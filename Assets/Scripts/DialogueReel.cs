using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DialogueReel
{
	public struct Line
	{
		public string Speaker;

		public string Text;

		public string Portrait;

		public string Prop;

		public Line(string speaker, string text, string portrait)
		{
			Speaker = speaker;
			Text = text;
			Portrait = portrait;
			Prop = null;
		}

		public Line(string speaker, string text, string portrait, string prop)
		{
			Speaker = speaker;
			Text = text;
			Portrait = portrait;
			Prop = prop;
		}
	}

	private const float DimTarget = 0.46f;

	private const float AsideAlpha = 0.4f;

	private readonly List<Line> lines = new List<Line>();

	private readonly Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();

	private GameObject root;

	private Image dim;

	private Image leftFigure;

	private Image rightFigure;

	private RectTransform panelRect;

	private RectTransform nameTag;

	private CanvasGroup panelGroup;

	private TMP_Text nameLine;

	private TMP_Text bodyLine;

	private TMP_Text cue;

	private Image propIcon;

	private int index;

	private Action onClosed;

	private bool closing;

	private float dimAlpha;

	private float dimGoal;

	private float leftAlpha;

	private float leftGoal;

	private float rightAlpha;

	private float rightGoal;

	private float textAlpha;

	private float textGoal;

	private readonly Color nameColor = new Color(0.95f, 0.84f, 0.58f, 1f);

	private readonly Color bodyColor = new Color(0.97f, 0.92f, 0.82f, 0.96f);

	public bool Open { get; private set; }

	public void Build()
	{
		if (root != null)
		{
			return;
		}
		GameObject canvasObject = new GameObject("Dialogue", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		Canvas canvas = canvasObject.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 60;
		CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;
		RectTransform veil = UiKit.Stretch(canvasObject.transform, "Veil");
		dim = veil.gameObject.AddComponent<Image>();
		dim.color = new Color(0f, 0f, 0f, 0f);
		dim.raycastTarget = true;
		RectTransform stage = UiKit.Stretch(canvasObject.transform, "Stage");
		leftFigure = Figure(stage, "Hero");
		rightFigure = Figure(stage, "Other");
		panelRect = Panel(canvasObject.transform);
		DialogueReelDriver driver = canvasObject.AddComponent<DialogueReelDriver>();
		driver.Reel = this;
		root = canvasObject;
		root.SetActive(false);
		Open = false;
	}

	public bool Play(Line[] script, Action closed)
	{
		if (Open || script == null || script.Length == 0 || root == null)
		{
			return false;
		}
		lines.Clear();
		lines.AddRange(script);
		index = 0;
		onClosed = closed;
		closing = false;
		dimAlpha = 0f;
		dimGoal = DimTarget;
		leftAlpha = 0f;
		leftGoal = 0f;
		rightAlpha = 0f;
		rightGoal = 0f;
		textAlpha = 0f;
		textGoal = 1f;
		ClearFigure(leftFigure);
		ClearFigure(rightFigure);
		Open = true;
		Apply();
		root.SetActive(true);
		root.transform.SetAsLastSibling();
		ShowCurrent();
		return true;
	}

	public void Dismiss()
	{
		onClosed = null;
		closing = false;
		Hide();
	}

	public void Tick(float dt)
	{
		if (root == null || !root.activeSelf)
		{
			return;
		}
		float step = Mathf.Max(0f, dt);
		dimAlpha = Mathf.MoveTowards(dimAlpha, dimGoal, step * 1.7f);
		leftAlpha = Mathf.MoveTowards(leftAlpha, leftGoal, step * 2.6f);
		rightAlpha = Mathf.MoveTowards(rightAlpha, rightGoal, step * 2.6f);
		textAlpha = Mathf.MoveTowards(textAlpha, textGoal, step * 3.4f);
		Layout();
		Apply();
		if (closing && dimAlpha <= 0.01f && leftAlpha <= 0.01f && rightAlpha <= 0.01f && textAlpha <= 0.01f)
		{
			Action closed = onClosed;
			onClosed = null;
			closing = false;
			Hide();
			closed?.Invoke();
		}
	}

	private void Advance()
	{
		if (!Open || closing)
		{
			return;
		}
		if (index + 1 >= lines.Count)
		{
			Finish();
			return;
		}
		index++;
		ShowCurrent();
	}

	private void Skip()
	{
		if (Open && !closing)
		{
			Finish();
		}
	}

	private void Finish()
	{
		if (closing)
		{
			return;
		}
		closing = true;
		dimGoal = 0f;
		leftGoal = 0f;
		rightGoal = 0f;
		textGoal = 0f;
	}

	private void Hide()
	{
		Open = false;
		closing = false;
		lines.Clear();
		index = 0;
		dimGoal = 0f;
		leftGoal = 0f;
		rightGoal = 0f;
		textGoal = 0f;
		if (root != null)
		{
			root.SetActive(false);
		}
	}

	private void ShowCurrent()
	{
		Line line = lines[index];
		if (nameLine != null)
		{
			nameLine.text = "◆  " + (line.Speaker ?? "");
		}
		if (bodyLine != null)
		{
			bodyLine.text = line.Text ?? "";
		}
		Sprite prop = string.IsNullOrEmpty(line.Prop) ? null : LoadPortrait(line.Prop);
		if (propIcon != null)
		{
			propIcon.sprite = prop;
			propIcon.enabled = prop != null;
			propIcon.color = prop != null ? Color.white : new Color(1f, 1f, 1f, 0f);
		}
		if (bodyLine != null)
		{
			bodyLine.rectTransform.offsetMax = new Vector2(prop != null ? -168f : -56f, -74f);
		}
		textAlpha = 0f;
		textGoal = 1f;
		bool foe = IsFoe(line);
		Image speaker = foe ? rightFigure : leftFigure;
		Image aside = foe ? leftFigure : rightFigure;
		Sprite sprite = LoadPortrait(line.Portrait);
		if (speaker != null)
		{
			speaker.sprite = sprite;
			speaker.enabled = sprite != null;
			leftGoal = foe ? (leftFigure.sprite != null ? AsideAlpha : 0f) : (sprite != null ? 1f : 0f);
			rightGoal = foe ? (sprite != null ? 1f : 0f) : (rightFigure.sprite != null ? AsideAlpha : 0f);
			speaker.transform.SetAsLastSibling();
		}
		if (aside != null && aside.sprite == null)
		{
			aside.enabled = false;
		}
		Layout();
		Apply();
	}

	private static bool IsFoe(Line line)
	{
		if (!string.IsNullOrEmpty(line.Portrait) && line.Portrait.StartsWith("foe"))
		{
			return true;
		}
		return line.Speaker == "Противник";
	}

	private Sprite LoadPortrait(string key)
	{
		if (string.IsNullOrEmpty(key) || key.StartsWith("shade"))
		{
			return null;
		}
		if (portraits.TryGetValue(key, out Sprite cached))
		{
			return cached;
		}
		Sprite sprite = Resources.Load<Sprite>("Art/" + key);
		if (sprite == null)
		{
			Sprite[] all = Resources.LoadAll<Sprite>("Art/" + key);
			sprite = all != null && all.Length > 0 ? all[0] : null;
		}
		portraits[key] = sprite;
		return sprite;
	}

	private static void SafeInsets(out float left, out float right, out float bottom, out float top)
	{
		float width = Mathf.Max(1f, Screen.width);
		float height = Mathf.Max(1f, Screen.height);
		Rect area = Screen.safeArea;
		float scale = height / 1080f;
		left = Mathf.Max(0f, area.xMin / scale);
		right = Mathf.Max(0f, (width - area.xMax) / scale);
		bottom = Mathf.Max(0f, area.yMin / scale);
		top = Mathf.Max(0f, (height - area.yMax) / scale);
	}

	private void Layout()
	{
		if (root == null)
		{
			return;
		}
		Rect space = ((RectTransform)root.transform).rect;
		float width = Mathf.Max(320f, space.width);
		float height = Mathf.Max(320f, space.height);
		float margin = Mathf.Clamp(width * 0.025f, 16f, 48f);
		float panelH = Mathf.Clamp(height * 0.27f, 210f, 320f);
		float panelBottom = Mathf.Clamp(height * 0.025f, 12f, 32f);
		SafeInsets(out float safeLeft, out float safeRight, out float safeBottom, out float safeTop);
		margin = Mathf.Max(margin, safeLeft, safeRight);
		panelBottom = Mathf.Max(panelBottom, safeBottom);
		height = Mathf.Max(320f, height - safeTop);
		if (panelRect != null)
		{
			panelRect.anchorMin = new Vector2(0f, 0f);
			panelRect.anchorMax = new Vector2(1f, 0f);
			panelRect.pivot = new Vector2(0.5f, 0f);
			panelRect.offsetMin = new Vector2(margin, panelBottom);
			panelRect.offsetMax = new Vector2(-margin, panelBottom + panelH);
		}
		if (nameTag != null && panelRect != null)
		{
			float tagW = Mathf.Clamp(panelRect.rect.width * 0.42f, 180f, 360f);
			nameTag.sizeDelta = new Vector2(tagW, 56f);
		}
		float panelTop = panelBottom + panelH;
		Place(leftFigure, false, width, height, panelTop);
		Place(rightFigure, true, width, height, panelTop);
	}

	private static void Place(Image figure, bool right, float width, float height, float panelTop)
	{
		if (figure == null)
		{
			return;
		}
		float aspect = 1086f / 1448f;
		if (figure.sprite != null && figure.sprite.rect.height > 1f)
		{
			aspect = figure.sprite.rect.width / Mathf.Max(1f, figure.sprite.rect.height);
		}
		float figH = height * 1.08f;
		float figW = figH * aspect;
		float maxW = width * 0.56f;
		if (figW > maxW)
		{
			figW = maxW;
			figH = figW / Mathf.Max(0.01f, aspect);
		}
		RectTransform rect = figure.rectTransform;
		rect.anchorMin = new Vector2(right ? 1f : 0f, 0f);
		rect.anchorMax = rect.anchorMin;
		rect.pivot = new Vector2(0.5f, 0f);
		rect.sizeDelta = new Vector2(figW, figH);
		rect.anchoredPosition = new Vector2(right ? -figW * 0.46f : figW * 0.46f, panelTop - figH * 0.44f);
	}

	private void Apply()
	{
		float reveal = DimTarget <= 0f ? 1f : Mathf.Clamp01(dimAlpha / DimTarget);
		if (dim != null)
		{
			dim.color = new Color(0f, 0f, 0f, dimAlpha);
		}
		Tint(leftFigure, leftAlpha);
		Tint(rightFigure, rightAlpha);
		if (panelGroup != null)
		{
			panelGroup.alpha = reveal;
		}
		if (nameLine != null)
		{
			nameLine.color = new Color(nameColor.r, nameColor.g, nameColor.b, textAlpha);
		}
		if (bodyLine != null)
		{
			bodyLine.color = new Color(bodyColor.r, bodyColor.g, bodyColor.b, bodyColor.a * textAlpha);
		}
		if (cue != null)
		{
			float pulse = 0.4f + 0.6f * Mathf.PingPong(Time.unscaledTime * 1.3f, 1f);
			cue.color = new Color(nameColor.r, nameColor.g, nameColor.b, textAlpha * pulse);
		}
	}

	private static void Tint(Image figure, float alpha)
	{
		if (figure == null)
		{
			return;
		}
		figure.color = new Color(1f, 1f, 1f, alpha);
		figure.enabled = figure.sprite != null && alpha > 0.01f;
	}

	private static void ClearFigure(Image figure)
	{
		if (figure == null)
		{
			return;
		}
		figure.sprite = null;
		figure.color = new Color(1f, 1f, 1f, 0f);
		figure.enabled = false;
	}

	private static Image Figure(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		gameObject.transform.SetParent(parent, false);
		Image image = gameObject.GetComponent<Image>();
		image.preserveAspect = true;
		image.raycastTarget = false;
		image.color = new Color(1f, 1f, 1f, 0f);
		return image;
	}

	private RectTransform Panel(Transform parent)
	{
		GameObject card = new GameObject("Plate", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
		card.transform.SetParent(parent, false);
		Image plate = card.GetComponent<Image>();
		plate.sprite = UiKit.Panel;
		plate.type = Image.Type.Simple;
		plate.color = new Color(0.14f, 0.07f, 0.04f, 0.96f);
		plate.raycastTarget = true;
		Outline outline = card.AddComponent<Outline>();
		outline.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.55f);
		outline.effectDistance = new Vector2(2.5f, -2.5f);
		Shadow shadow = card.AddComponent<Shadow>();
		shadow.effectColor = new Color(0.04f, 0.015f, 0.01f, 0.7f);
		shadow.effectDistance = new Vector2(0f, -8f);
		Button next = card.GetComponent<Button>();
		next.targetGraphic = plate;
		ColorBlock colors = next.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = new Color(1f, 0.97f, 0.9f, 1f);
		colors.pressedColor = new Color(0.86f, 0.8f, 0.72f, 1f);
		colors.selectedColor = colors.highlightedColor;
		colors.fadeDuration = 0.08f;
		next.colors = colors;
		next.onClick.AddListener(Advance);
		panelGroup = card.GetComponent<CanvasGroup>();
		GameObject tag = new GameObject("Name", typeof(RectTransform), typeof(Image));
		tag.transform.SetParent(card.transform, false);
		nameTag = tag.GetComponent<RectTransform>();
		nameTag.anchorMin = new Vector2(0f, 1f);
		nameTag.anchorMax = new Vector2(0f, 1f);
		nameTag.pivot = new Vector2(0f, 0f);
		nameTag.anchoredPosition = new Vector2(28f, -10f);
		nameTag.sizeDelta = new Vector2(300f, 56f);
		Image tagPlate = tag.GetComponent<Image>();
		tagPlate.sprite = UiKit.Panel;
		tagPlate.color = new Color(0.24f, 0.12f, 0.06f, 0.98f);
		tagPlate.raycastTarget = false;
		Outline tagLine = tag.AddComponent<Outline>();
		tagLine.effectColor = new Color(0.86f, 0.68f, 0.34f, 0.7f);
		tagLine.effectDistance = new Vector2(1.5f, -1.5f);
		nameLine = UiKit.Label(tag.transform, "", 30, TextAnchor.MiddleLeft, nameColor, singleLine: true);
		nameLine.rectTransform.offsetMin = new Vector2(18f, 4f);
		nameLine.rectTransform.offsetMax = new Vector2(-16f, -4f);
		bodyLine = UiKit.Label(card.transform, "", 28, TextAnchor.UpperLeft, bodyColor);
		bodyLine.alignment = TextAlignmentOptions.TopLeft;
		bodyLine.textWrappingMode = TextWrappingModes.Normal;
		bodyLine.overflowMode = TextOverflowModes.Overflow;
		bodyLine.rectTransform.offsetMin = new Vector2(36f, 58f);
		bodyLine.rectTransform.offsetMax = new Vector2(-56f, -74f);
		Image rule = UiKit.Image(card.transform, "NameRule", new Color(0.86f, 0.68f, 0.34f, 0.75f));
		rule.raycastTarget = false;
		RectTransform ruleRect = rule.rectTransform;
		ruleRect.anchorMin = new Vector2(0.05f, 1f);
		ruleRect.anchorMax = new Vector2(0.95f, 1f);
		ruleRect.pivot = new Vector2(0.5f, 1f);
		ruleRect.anchoredPosition = new Vector2(0f, -64f);
		ruleRect.sizeDelta = new Vector2(0f, 2f);
		Elbow(card.transform, right: false, top: true);
		Elbow(card.transform, right: true, top: true);
		Elbow(card.transform, right: false, top: false);
		Elbow(card.transform, right: true, top: false);
		propIcon = UiKit.Image(card.transform, "Prop", Color.white, raycast: false);
		propIcon.preserveAspect = true;
		propIcon.enabled = false;
		RectTransform propRect = propIcon.rectTransform;
		propRect.anchorMin = new Vector2(1f, 0.5f);
		propRect.anchorMax = new Vector2(1f, 0.5f);
		propRect.pivot = new Vector2(1f, 0.5f);
		propRect.anchoredPosition = new Vector2(-28f, 10f);
		propRect.sizeDelta = new Vector2(120f, 120f);
		cue = UiKit.Label(card.transform, "Дальше", 22, TextAnchor.MiddleRight, nameColor, singleLine: true);
		cue.raycastTarget = false;
		RectTransform cueRect = cue.rectTransform;
		cueRect.anchorMin = new Vector2(1f, 0f);
		cueRect.anchorMax = new Vector2(1f, 0f);
		cueRect.pivot = new Vector2(1f, 0f);
		cueRect.anchoredPosition = new Vector2(-22f, 14f);
		cueRect.sizeDelta = new Vector2(132f, 36f);
		PlaceSkip(card.transform);
		return card.GetComponent<RectTransform>();
	}

	private static void Elbow(Transform parent, bool right, bool top)
	{
		float x = right ? 1f : 0f;
		float y = top ? 1f : 0f;
		Image across = UiKit.Image(parent, "Elbow", new Color(0.9f, 0.74f, 0.4f, 0.9f));
		across.raycastTarget = false;
		RectTransform acrossRect = across.rectTransform;
		acrossRect.anchorMin = new Vector2(x, y);
		acrossRect.anchorMax = new Vector2(x, y);
		acrossRect.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
		acrossRect.anchoredPosition = new Vector2(right ? -10f : 10f, top ? -10f : 10f);
		acrossRect.sizeDelta = new Vector2(28f, 3f);
		Image down = UiKit.Image(parent, "Elbow", new Color(0.9f, 0.74f, 0.4f, 0.9f));
		down.raycastTarget = false;
		RectTransform downRect = down.rectTransform;
		downRect.anchorMin = new Vector2(x, y);
		downRect.anchorMax = new Vector2(x, y);
		downRect.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
		downRect.anchoredPosition = new Vector2(right ? -10f : 10f, top ? -10f : 10f);
		downRect.sizeDelta = new Vector2(3f, 22f);
	}

	private void PlaceSkip(Transform parent)
	{
		GameObject buttonObject = new GameObject("Skip", typeof(RectTransform), typeof(Image), typeof(Button));
		buttonObject.transform.SetParent(parent, false);
		RectTransform rect = buttonObject.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(0f, 0f);
		rect.anchorMax = new Vector2(0f, 0f);
		rect.pivot = new Vector2(0f, 0f);
		rect.anchoredPosition = new Vector2(18f, 12f);
		rect.sizeDelta = new Vector2(210f, 64f);
		Image image = buttonObject.GetComponent<Image>();
		image.sprite = UiKit.Panel;
		image.color = new Color(0.1f, 0.05f, 0.03f, 0.55f);
		image.raycastTarget = true;
		Button button = buttonObject.GetComponent<Button>();
		button.targetGraphic = image;
		ColorBlock colors = button.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = new Color(1f, 0.94f, 0.84f, 1f);
		colors.pressedColor = new Color(0.75f, 0.68f, 0.58f, 1f);
		colors.selectedColor = colors.highlightedColor;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		button.onClick.AddListener(Skip);
		TMP_Text label = UiKit.Label(buttonObject.transform, "Пропустить", 20, TextAnchor.MiddleCenter, new Color(0.96f, 0.9f, 0.78f, 0.9f), singleLine: true);
		label.rectTransform.offsetMin = new Vector2(8f, 2f);
		label.rectTransform.offsetMax = new Vector2(-8f, -2f);
		buttonObject.transform.SetAsLastSibling();
	}
}

public sealed class DialogueReelDriver : MonoBehaviour
{
	[System.NonSerialized] public DialogueReel Reel;

	private void Update()
	{
		if (Reel != null)
		{
			Reel.Tick(Time.unscaledDeltaTime);
		}
	}
}
