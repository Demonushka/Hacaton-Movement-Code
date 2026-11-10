using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public sealed class AlchemyShelf : MonoBehaviour
{
	private enum Motion
	{
		None,
		Open,
		Close
	}

	private const float Aspect = 819f / 545f;

	private const float IconSize = 136f;

	private const float OpenTime = 0.22f;

	private const float CloseTime = 0.18f;

	private const float IconX = -276f;

	private static readonly float[] SlotX = { 0.1512f, 0.2965f, 0.4381f, 0.5785f, 0.7238f };

	private RectTransform icon;

	private RectTransform overlay;

	private Image dim;

	private RectTransform board;

	private readonly Image[] bottles = new Image[10];

	private TMP_Text detail;

	private bool available;

	private bool shown;

	private Motion motion;

	private float anim;

	public bool IsOpen => shown || motion != Motion.None;

	public void Build(Transform canvas)
	{
		Sprite shelf = Load("potion_shelf");
		icon = MakeIcon(canvas, shelf);
		overlay = UiKit.Stretch(canvas, "Alchemy Shelf");
		dim = UiKit.Image(overlay, "Dim", new Color(1f, 1f, 1f, 0f), raycast: true);
		UiKit.Stretch(dim.rectTransform);
		Button dimClose = dim.gameObject.AddComponent<Button>();
		dimClose.targetGraphic = dim;
		ColorBlock dimColors = dimClose.colors;
		dimColors.normalColor = new Color(1f, 1f, 1f, 0f);
		dimColors.highlightedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.pressedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.selectedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.fadeDuration = 0f;
		dimClose.colors = dimColors;
		dimClose.onClick.AddListener(Close);
		GameObject boardObject = new GameObject("Board", typeof(RectTransform), typeof(Image));
		boardObject.transform.SetParent(overlay, false);
		board = boardObject.GetComponent<RectTransform>();
		board.anchorMin = new Vector2(0.5f, 0.5f);
		board.anchorMax = new Vector2(0.5f, 0.5f);
		board.pivot = new Vector2(0.5f, 0.5f);
		Image face = boardObject.GetComponent<Image>();
		face.sprite = shelf;
		face.preserveAspect = true;
		face.raycastTarget = false;
		face.color = shelf != null ? Color.white : new Color(1f, 1f, 1f, 0f);
		for (int i = 0; i < bottles.Length; i++)
		{
			int potion = i + 1;
			int column = i % 5;
			bool top = i < 5;
			Image bottle = UiKit.Image(board, "Potion " + potion, new Color(1f, 1f, 1f, 0f), raycast: true);
			bottle.preserveAspect = true;
			RectTransform rect = bottle.rectTransform;
			float x = SlotX[column];
			float y = top ? 0.529f : 0.221f;
			float height = 0.188f;
			rect.anchorMin = new Vector2(x, y);
			rect.anchorMax = new Vector2(x + 0.125f, y + height);
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
			Button button = bottle.gameObject.AddComponent<Button>();
			button.targetGraphic = bottle;
			button.navigation = new Navigation { mode = Navigation.Mode.None };
			ColorBlock colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = Color.white;
			colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
			colors.selectedColor = Color.white;
			colors.fadeDuration = 0.08f;
			button.colors = colors;
			int pick = potion;
			button.onClick.AddListener(() => Select(pick));
			bottles[i] = bottle;
		}
		detail = UiKit.Label(overlay, "Хранилище", 24, TextAnchor.MiddleCenter, new Color(0.98f, 0.93f, 0.82f, 1f));
		RectTransform detailRect = detail.rectTransform;
		detailRect.anchorMin = new Vector2(0.08f, 1f);
		detailRect.anchorMax = new Vector2(0.78f, 1f);
		detailRect.pivot = new Vector2(0.5f, 1f);
		detailRect.anchoredPosition = new Vector2(0f, -12f);
		detailRect.sizeDelta = new Vector2(0f, 88f);
		detail.alignment = TextAlignmentOptions.TopLeft;
		detail.overflowMode = TextOverflowModes.Overflow;
		overlay.gameObject.SetActive(false);
		shown = false;
		SetAvailable(false);
	}

	public void SetAvailable(bool on)
	{
		available = on && board != null;
		if (icon == null)
		{
			return;
		}
		bool show = available && !IsOpen;
		if (icon.gameObject.activeSelf != show)
		{
			icon.localScale = Vector3.one;
			icon.gameObject.SetActive(show);
		}
	}

	public void PlaceDock(float reveal, float shownX = IconX)
	{
		if (icon == null)
		{
			return;
		}
		icon.anchorMin = new Vector2(1f, 0f);
		icon.anchorMax = new Vector2(1f, 0f);
		icon.pivot = new Vector2(1f, 0f);
		icon.sizeDelta = new Vector2(IconSize, IconSize);
		icon.anchoredPosition = new Vector2(shownX, 16f);
		float fade = Smooth(Mathf.Clamp01(reveal));
		CanvasGroup group = icon.GetComponent<CanvasGroup>();
		if (group == null)
		{
			group = icon.gameObject.AddComponent<CanvasGroup>();
		}
		group.alpha = fade;
		group.blocksRaycasts = fade > 0.55f;
		group.interactable = fade > 0.55f;
	}

	public void Tick(float dt)
	{
		Fit();
		if (shown && overlay != null)
		{
			overlay.SetAsLastSibling();
		}
		if (motion == Motion.None)
		{
			return;
		}
		anim += dt / (motion == Motion.Open ? OpenTime : CloseTime);
		float u = Mathf.Clamp01(anim);
		float shownFade = motion == Motion.Open ? Smooth(u) : 1f - Smooth(u);
		if (board != null)
		{
			board.localScale = Vector3.one;
		}
		CanvasGroup fade = OverlayFade();
		if (fade != null)
		{
			fade.alpha = shownFade;
		}
		if (dim != null)
		{
			dim.color = new Color(1f, 1f, 1f, 0f);
		}
		if (u < 1f)
		{
			return;
		}
		if (motion == Motion.Close)
		{
			shown = false;
			if (overlay != null)
			{
				overlay.gameObject.SetActive(false);
			}
		}
		motion = Motion.None;
		if (board != null)
		{
			board.localScale = Vector3.one;
		}
		SetAvailable(available);
	}

	public void Open()
	{
		if (!available || motion != Motion.None || shown || overlay == null)
		{
			return;
		}
		shown = true;
		overlay.SetAsLastSibling();
		overlay.gameObject.SetActive(true);
		Paint();
		Fit();
		motion = Motion.Open;
		anim = 0f;
		if (board != null)
		{
			board.localScale = Vector3.one;
		}
		CanvasGroup fade = OverlayFade();
		if (fade != null)
		{
			fade.alpha = 0f;
		}
		if (icon != null)
		{
			icon.localScale = Vector3.one;
			icon.gameObject.SetActive(false);
		}
	}

	public void Close()
	{
		if (shown && motion == Motion.None)
		{
			motion = Motion.Close;
			anim = 0f;
		}
	}

	private CanvasGroup OverlayFade()
	{
		if (overlay == null)
		{
			return null;
		}
		CanvasGroup group = overlay.GetComponent<CanvasGroup>();
		if (group == null)
		{
			group = overlay.gameObject.AddComponent<CanvasGroup>();
		}
		return group;
	}

	public void Dismiss()
	{
		motion = Motion.None;
		shown = false;
		anim = 0f;
		if (overlay != null)
		{
			overlay.gameObject.SetActive(false);
		}
		if (board != null)
		{
			board.localScale = Vector3.one;
		}
		SetAvailable(available);
	}

	private void Paint()
	{
		int owned = 0;
		for (int i = 0; i < bottles.Length; i++)
		{
			bool has = AlchemyLab.Has(i + 1);
			if (has)
			{
				owned++;
			}
			Image bottle = bottles[i];
			if (bottle == null)
			{
				continue;
			}
			bottle.sprite = has ? Load("potion_" + (i + 1)) : null;
			bottle.color = bottle.sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
		}
		if (detail != null)
		{
			detail.text = "Хранилище\nОткрыто " + owned + " из 10";
		}
	}

	private void Select(int potion)
	{
		if (detail == null || motion != Motion.None)
		{
			return;
		}
		if (!AlchemyLab.Has(potion))
		{
			detail.text = "Не найдено\nЭто зелье ещё не открыто.";
			return;
		}
		detail.text = AlchemyLab.PotionName(potion) + "\n" + AlchemyLab.Purpose(potion) + "\n" + AlchemyLab.DiscoveryText(potion);
	}

	private void Fit()
	{
		if (board == null || overlay == null)
		{
			return;
		}
		float width = overlay.rect.width;
		float height = overlay.rect.height;
		if (width < 32f || height < 32f)
		{
			return;
		}
		float availW = width * 0.98f;
		float availH = height * 0.86f;
		float boardW = availW;
		float boardH = boardW / Aspect;
		if (boardH > availH)
		{
			boardH = availH;
			boardW = boardH * Aspect;
		}
		board.sizeDelta = new Vector2(boardW, boardH);
		board.anchoredPosition = new Vector2(0f, -height * 0.03f);
	}

	private RectTransform MakeIcon(Transform canvas, Sprite shelf)
	{
		Button button = UiKit.RoundIcon(canvas, shelf, Open, IconSize, Color.white);
		button.gameObject.name = "Shelf Icon";
		button.navigation = new Navigation { mode = Navigation.Mode.None };
		LayoutElement layout = button.GetComponent<LayoutElement>();
		if (layout != null)
		{
			layout.ignoreLayout = true;
		}
		RectTransform rect = button.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(1f, 0f);
		rect.anchorMax = new Vector2(1f, 0f);
		rect.pivot = new Vector2(1f, 0f);
		rect.anchoredPosition = new Vector2(IconX, 16f);
		rect.sizeDelta = new Vector2(IconSize, IconSize);
		rect.localScale = Vector3.one;
		UiKit.EmphasizeCircle(button);
		button.gameObject.AddComponent<BookIconPress>();
		return rect;
	}

	private static Sprite Load(string key)
	{
		Sprite sprite = Resources.Load<Sprite>("Art/" + key);
		if (sprite != null)
		{
			return sprite;
		}
		Sprite[] all = Resources.LoadAll<Sprite>("Art/" + key);
		if (all == null)
		{
			return null;
		}
		for (int i = 0; i < all.Length; i++)
		{
			if (all[i] != null)
			{
				return all[i];
			}
		}
		return null;
	}

	private static float Smooth(float u)
	{
		float t = Mathf.Clamp01(u);
		return t * t * t * (t * (t * 6f - 15f) + 10f);
	}
}
