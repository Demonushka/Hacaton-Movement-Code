using System;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Events;
using TMPro;
using UnityEngine.UI;

public sealed class AlchemyBook : MonoBehaviour
{
	private enum Motion
	{
		None,
		Open,
		Turn,
		Close
	}

	private const float OpenTime = 0.22f;

	private const float TurnTime = 0.58f;

	private const float CloseTime = 0.18f;

	private const float IconSize = 136f;

	private const float IconX = -132f;

	private Texture2D[] pages;

	private AudioSource voice;

	private AudioClip openClip;

	private AudioClip turnClip;

	private AudioClip closeClip;

	private RectTransform icon;

	private Image iconPlate;

	private RectTransform overlay;

	private Image dim;

	private RectTransform book;

	private RawImage face;

	private RawImage underRight;

	private RawImage underLeft;

	private RawImage overRight;

	private RawImage overLeft;

	private Button previous;

	private Button next;

	private Button close;

	private TMP_Text recipeText;

	private readonly Image[] captionPlates = new Image[4];

	private readonly TMP_Text[] captionLines = new TMP_Text[4];

	private float iconAspect = 0.83f;

	private bool available;

	private bool shown;

	private Motion motion;

	private float anim;

	private int page;

	private int turnDir = 1;

	private const int Leaves = 5;

	private TMP_Text readerTitle;

	private TMP_Text readerBody;

	public bool IsOpen
	{
		get
		{
			if (!shown)
			{
				return motion != Motion.None;
			}
			return true;
		}
	}

	public bool Busy => motion != Motion.None;

	public void Build(Transform canvas)
	{
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Expected Obj, but got Unknown
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_0279: Unknown result type (might be due to invalid IL or missing references)
		//IL_0293: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Expected Obj, but got Unknown
		//IL_0400: Unknown result type (might be due to invalid IL or missing references)
		//IL_040a: Expected Obj, but got Unknown
		//IL_0436: Unknown result type (might be due to invalid IL or missing references)
		//IL_0440: Expected Obj, but got Unknown
		//IL_046c: Unknown result type (might be due to invalid IL or missing references)
		//IL_047c: Unknown result type (might be due to invalid IL or missing references)
		Texture2D spread = Resources.Load<Texture2D>("Art/book_spread_2");
		if (spread == null)
		{
			Debug.LogWarning("Книга: в Resources/Art нет book_spread_2.");
			return;
		}
		pages = new Texture2D[1] { spread };
		voice = ((Component)this).gameObject.AddComponent<AudioSource>();
		voice.playOnAwake = false;
		voice.spatialBlend = 0f;
		openClip = Rustle(0.34f, 90f, 11);
		turnClip = Rustle(0.2f, 150f, 29);
		closeClip = Rustle(0.3f, 70f, 47);
		icon = MakeIcon(canvas);
		overlay = UiKit.Stretch(canvas, "Alchemy Book");
		dim = UiKit.Image((Transform)(object)overlay, "Dim", new Color(1f, 1f, 1f, 0f), raycast: true);
		UiKit.Stretch(((Graphic)dim).rectTransform);
		Button dimClose = ((Component)dim).gameObject.AddComponent<Button>();
		((Selectable)dimClose).targetGraphic = (Graphic)(object)dim;
		ColorBlock dimColors = ((Selectable)dimClose).colors;
		dimColors.normalColor = new Color(1f, 1f, 1f, 0f);
		dimColors.highlightedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.pressedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.selectedColor = new Color(1f, 1f, 1f, 0f);
		dimColors.fadeDuration = 0f;
		((Selectable)dimClose).colors = dimColors;
		((UnityEvent)dimClose.onClick).AddListener((UnityAction)Close);
		Texture2D val = pages[0];
		float num = (float)((Texture)val).width / (float)Mathf.Max(1, ((Texture)val).height);
		float num2 = 1500f;
		float num3 = num2 / num;
		if (num3 > 900f)
		{
			num3 = 900f;
			num2 = num3 * num;
		}
		GameObject val2 = new GameObject("Folio", new Type[1] { typeof(RectTransform) });
		val2.transform.SetParent((Transform)(object)overlay, false);
		book = val2.GetComponent<RectTransform>();
		RectTransform val3 = book;
		Vector2 anchorMin = (book.anchorMax = new Vector2(0.5f, 0.5f));
		val3.anchorMin = anchorMin;
		book.pivot = new Vector2(0.5f, 0.5f);
		book.sizeDelta = new Vector2(num2, num3);
		book.anchoredPosition = Vector2.zero;
		face = Half(book, "Face", (Texture)(object)pages[0], 0f, 1f);
		((Graphic)face).raycastTarget = true;
		Button faceClose = ((Component)face).gameObject.AddComponent<Button>();
		((Selectable)faceClose).targetGraphic = (Graphic)(object)face;
		ColorBlock faceColors = ((Selectable)faceClose).colors;
		faceColors.normalColor = Color.white;
		faceColors.highlightedColor = Color.white;
		faceColors.pressedColor = Color.white;
		faceColors.selectedColor = Color.white;
		faceColors.fadeDuration = 0f;
		((Selectable)faceClose).colors = faceColors;
		((UnityEvent)faceClose.onClick).AddListener((UnityAction)Close);
		underLeft = Half(book, "Under Left", (Texture)(object)pages[0], 0f, 0.5f);
		underRight = Half(book, "Under Right", (Texture)(object)pages[0], 0.5f, 0.5f);
		overLeft = Half(book, "Over Left", (Texture)(object)pages[0], 0f, 0.5f);
		overRight = Half(book, "Over Right", (Texture)(object)pages[0], 0.5f, 0.5f);
		Spine(overLeft, left: true);
		Spine(overRight, left: false);
		HideTurn();
		previous = null;
		next = null;
		close = null;
		BuildReader();
		recipeText = UiKit.Label((Transform)(object)book, "", 18, (TextAnchor)0, new Color(0.98f, 0.93f, 0.82f, 0.96f));
		if (recipeText != null)
		{
			RectTransform recipeRect = recipeText.rectTransform;
			recipeRect.anchorMin = new Vector2(0.12f, 0.74f);
			recipeRect.anchorMax = new Vector2(0.88f, 0.96f);
			recipeRect.offsetMin = Vector2.zero;
			recipeRect.offsetMax = Vector2.zero;
			recipeText.alignment = TextAlignmentOptions.TopLeft;
			recipeText.fontSize = 18f;
		}
		BuildCaptions();
		((Component)overlay).gameObject.SetActive(false);
		shown = false;
		FitBook();
		SetAvailable(on: false);
	}

	public void SetRecipe(string text)
	{
		if (recipeText != null)
		{
			recipeText.text = "";
			recipeText.gameObject.SetActive(false);
		}
	}

	public void SetAvailable(bool on)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		available = on && pages != null && (Object)(object)pages[0] != (Object)null;
		if (!((Object)(object)icon == (Object)null))
		{
			bool flag = available && !IsOpen;
			if (((Component)icon).gameObject.activeSelf != flag)
			{
				((Transform)icon).localScale = Vector3.one;
				((Component)icon).gameObject.SetActive(flag);
			}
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
		FitBook();
		if (shown && overlay != null)
		{
			overlay.SetAsLastSibling();
		}
		if (pages == null || motion == Motion.None)
		{
			return;
		}
		float num;
		if (motion == Motion.Open)
		{
			num = OpenTime;
		}
		else
		{
			num = ((motion == Motion.Turn) ? TurnTime : CloseTime);
		}
		anim += dt / num;
		float num2 = Mathf.Clamp01(anim);
		float eased = Smooth(num2);
		if (motion == Motion.Open)
		{
			PoseOpen(eased);
		}
		else if (motion == Motion.Close)
		{
			PoseOpen(1f - eased);
		}
		else
		{
			PoseTurn(eased);
		}
		if (!(num2 < 1f))
		{
			if (motion == Motion.Close)
			{
				shown = false;
				((Component)overlay).gameObject.SetActive(false);
			}
			motion = Motion.None;
			Settle();
			SetAvailable(available);
		}
	}

	public void Open()
	{
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		if (available && !Busy && !shown && !((Object)(object)overlay == (Object)null))
		{
			shown = true;
			overlay.SetAsLastSibling();
			overlay.gameObject.SetActive(true);
			FitBook();
			Settle();
			motion = Motion.Open;
			anim = 0f;
			PoseOpen(0f);
			PlaceCaptions();
			Play(openClip);
			if ((Object)(object)icon != (Object)null)
			{
				((Transform)icon).localScale = Vector3.one;
				((Component)icon).gameObject.SetActive(false);
			}
		}
	}

	public void Close()
	{
		if (shown && !Busy)
		{
			motion = Motion.Close;
			anim = 0f;
			PlaceCaptions();
			Play(closeClip);
		}
	}

	public void Dismiss()
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		motion = Motion.None;
		shown = false;
		anim = 0f;
		if ((Object)(object)overlay != (Object)null)
		{
			((Component)overlay).gameObject.SetActive(false);
		}
		if ((Object)(object)book != (Object)null)
		{
			((Transform)book).localScale = Vector3.one;
			((Transform)book).localEulerAngles = Vector3.zero;
		}
		SetAvailable(available);
	}

	private void Turn(int dir)
	{
		if (shown && !Busy)
		{
			int num = page + dir;
			if (pages != null && num >= 0 && num < pages.Length)
			{
				page = num;
				Settle();
			}
		}
	}

	private void Settle()
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		HideTurn();
		if ((Object)(object)face != (Object)null)
		{
			face.texture = (Texture)(object)pages[Mathf.Clamp(page, 0, pages.Length - 1)];
			((Component)face).gameObject.SetActive(true);
			((Transform)((Graphic)face).rectTransform).localScale = Vector3.one;
		}
		if ((Object)(object)book != (Object)null)
		{
			((Transform)book).localScale = Vector3.one;
			((Transform)book).localEulerAngles = Vector3.zero;
			book.anchoredPosition = Vector2.zero;
		}
		if ((Object)(object)dim != (Object)null)
		{
			((Graphic)dim).color = new Color(1f, 1f, 1f, 0f);
		}
		if ((Object)(object)previous != (Object)null)
		{
			((Selectable)previous).interactable = page > 0;
		}
		if ((Object)(object)next != (Object)null)
		{
			((Selectable)next).interactable = pages != null && page < pages.Length - 1;
		}
		PaintReader();
	}

	private void BuildReader()
	{
		Image plate = UiKit.Image((Transform)(object)book, "Reader", new Color(0.96f, 0.9f, 0.74f, 0.96f), raycast: false);
		RectTransform plateRect = ((Graphic)plate).rectTransform;
		plateRect.anchorMin = Vector2.zero;
		plateRect.anchorMax = Vector2.one;
		plateRect.offsetMin = Vector2.zero;
		plateRect.offsetMax = Vector2.zero;
		readerTitle = UiKit.Label(((Component)plate).transform, "Ингредиенты", 34, (TextAnchor)4, new Color(0.36f, 0.16f, 0.07f, 1f), singleLine: true);
		RectTransform titleRect = readerTitle.rectTransform;
		titleRect.anchorMin = new Vector2(0.04f, 0.84f);
		titleRect.anchorMax = new Vector2(0.96f, 0.98f);
		titleRect.offsetMin = Vector2.zero;
		titleRect.offsetMax = Vector2.zero;
		readerTitle.alignment = TextAlignmentOptions.Center;
		readerBody = UiKit.Label(((Component)plate).transform, "", 26, (TextAnchor)0, new Color(0.29f, 0.15f, 0.08f, 1f));
		RectTransform bodyRect = readerBody.rectTransform;
		bodyRect.anchorMin = new Vector2(0.06f, 0.16f);
		bodyRect.anchorMax = new Vector2(0.94f, 0.82f);
		bodyRect.offsetMin = Vector2.zero;
		bodyRect.offsetMax = Vector2.zero;
		readerBody.alignment = TextAlignmentOptions.TopLeft;
		readerBody.overflowMode = TextOverflowModes.Overflow;
		((Component)plate).gameObject.SetActive(false);
	}

	private void PaintReader()
	{
		if (readerBody == null)
		{
			return;
		}
		int first = page * 2 + 1;
		string text = "";
		for (int id = first; id <= first + 1 && id <= 10; id++)
		{
			string line = AlchemyLab.GestureLine(id);
			string name = AlchemyLab.Name(id);
			string how = line.StartsWith(name) ? line.Substring(name.Length).TrimStart('.', ' ') : line;
			text += id + ". " + name + "\n" + how + "\n\n";
		}
		readerBody.text = text.TrimEnd();
		if (readerTitle != null)
		{
			readerTitle.text = "Ингредиенты  " + (page + 1) + "/" + Leaves;
		}
	}

	private void BuildCaptions()
	{
		string[] lines = new string[4]
		{
			"A и B\nоколо 40%\n1 секунда",
			"A и B\nоколо 60%\n1 секунда",
			"A и B\nоколо 80%\n1 секунда",
			"A и B\nот 90%\n1 секунда"
		};
		for (int i = 0; i < captionPlates.Length; i++)
		{
			Image plate = UiKit.Image((Transform)(object)book, "Caption " + i, new Color(0.99f, 0.79f, 0.6f, 1f), raycast: false);
			TMP_Text line = UiKit.Label(((Component)plate).transform, lines[i], 15, (TextAnchor)4, new Color(0.29f, 0.15f, 0.08f, 1f));
			RectTransform lineRect = line.rectTransform;
			lineRect.anchorMin = Vector2.zero;
			lineRect.anchorMax = Vector2.one;
			lineRect.offsetMin = new Vector2(4f, 2f);
			lineRect.offsetMax = new Vector2(-4f, -2f);
			line.alignment = TextAlignmentOptions.Center;
			((Component)plate).gameObject.SetActive(false);
			captionPlates[i] = plate;
			captionLines[i] = line;
		}
	}

	private void PlaceCaptions()
	{
		bool show = false;
		for (int i = 0; i < captionPlates.Length; i++)
		{
			if (captionPlates[i] == null)
			{
				continue;
			}
			((Component)captionPlates[i]).gameObject.SetActive(show);
			if (!show)
			{
				continue;
			}
			float x0;
			float y0;
			float x1;
			float y1;
			if (page == 0)
			{
				switch (i)
				{
				case 0:
					x0 = 0.369f; y0 = 0.119f; x1 = 0.51f; y1 = 0.303f;
					break;
				case 1:
					x0 = 0.763f; y0 = 0.69f; x1 = 0.985f; y1 = 0.874f;
					break;
				case 2:
					x0 = 0.763f; y0 = 0.541f; x1 = 0.985f; y1 = 0.713f;
					break;
				default:
					x0 = 0.763f; y0 = 0.094f; x1 = 0.985f; y1 = 0.289f;
					break;
				}
			}
			else
			{
				switch (i)
				{
				case 0:
					x0 = 0.366f; y0 = 0.083f; x1 = 0.507f; y1 = 0.257f;
					break;
				case 1:
					x0 = 0.769f; y0 = 0.661f; x1 = 0.983f; y1 = 0.78f;
					break;
				case 2:
					x0 = 0.769f; y0 = 0.494f; x1 = 0.983f; y1 = 0.637f;
					break;
				default:
					x0 = 0.769f; y0 = 0.073f; x1 = 0.983f; y1 = 0.239f;
					break;
				}
			}
			RectTransform rect = ((Graphic)captionPlates[i]).rectTransform;
			rect.anchorMin = new Vector2(x0, y0);
			rect.anchorMax = new Vector2(x1, y1);
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}
	}

	private void FitBook()
	{
		if (book == null || overlay == null || pages == null || pages[0] == null)
		{
			return;
		}
		float num = overlay.rect.width;
		float num2 = overlay.rect.height;
		if (num < 32f || num2 < 32f)
		{
			return;
		}
		float aspect = (float)((Texture)pages[0]).width / (float)Mathf.Max(1, ((Texture)pages[0]).height);
		float width = num * 0.98f;
		float height = width / Mathf.Max(0.01f, aspect);
		float limit = num2 * 0.96f;
		if (height > limit)
		{
			height = limit;
			width = height * aspect;
		}
		book.sizeDelta = new Vector2(width, height);
	}

	private void PoseOpen(float u)
	{
		if (book == null)
		{
			return;
		}
		book.localScale = Vector3.one;
		book.localEulerAngles = Vector3.zero;
		book.anchoredPosition = Vector2.zero;
		HideTurn();
		if (face != null)
		{
			face.gameObject.SetActive(true);
		}
		CanvasGroup fade = OverlayFade();
		if (fade != null)
		{
			fade.alpha = Mathf.Clamp01(u);
		}
		if (dim != null)
		{
			dim.color = new Color(1f, 1f, 1f, 0f);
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

	private static void Spread(RawImage image, float amount, bool left)
	{
		if (image == null)
		{
			return;
		}
		RectTransform rectTransform = image.rectTransform;
		rectTransform.pivot = new Vector2(left ? 1f : 0f, 0.5f);
		rectTransform.localScale = new Vector3(amount, 1f, 1f);
	}

	private void PoseTurn(float t)
	{
		if (face != null)
		{
			face.gameObject.SetActive(false);
		}
		RawImage rawImage = ((turnDir > 0) ? overRight : overLeft);
		if (rawImage != null)
		{
			rawImage.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 0.02f, t), 1f, 1f);
		}
	}

	private void ShowTurn(int from, int to)
	{
		turnDir = ((to >= from) ? 1 : -1);
		if (face != null)
		{
			face.gameObject.SetActive(false);
		}
		Paint(underLeft, pages[to], 0f, 0.5f);
		Paint(underRight, pages[to], 0.5f, 0.5f);
		SetOn(underLeft, on: true);
		SetOn(underRight, on: true);
		if (turnDir > 0)
		{
			Paint(overRight, pages[from], 0.5f, 0.5f);
			SetOn(overRight, on: true);
			SetOn(overLeft, on: false);
			overRight.rectTransform.localScale = Vector3.one;
			return;
		}
		Paint(overLeft, pages[from], 0f, 0.5f);
		SetOn(overLeft, on: true);
		SetOn(overRight, on: false);
		overLeft.rectTransform.localScale = Vector3.one;
	}

	private void HideTurn()
	{
		SetOn(underLeft, on: false);
		SetOn(underRight, on: false);
		SetOn(overLeft, on: false);
		SetOn(overRight, on: false);
	}

	private RectTransform MakeIcon(Transform canvas)
	{
		Button button = UiKit.RoundIcon(canvas, LoadArt("book_icon"), Open, IconSize, Color.white);
		button.gameObject.name = "Book Icon";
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
		iconAspect = 1f;
		iconPlate = button.GetComponent<Image>();
		UiKit.EmphasizeCircle(button);
		button.gameObject.AddComponent<BookIconPress>();
		return rect;
	}

	private static Sprite LoadArt(string key)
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

	private static void Mark(Transform parent, string name, Color color, float x0, float y0, float x1, float y1)
	{
		Image image = UiKit.Image(parent, name, color);
		image.raycastTarget = false;
		RectTransform rectTransform = image.rectTransform;
		rectTransform.anchorMin = new Vector2(x0, y0);
		rectTransform.anchorMax = new Vector2(x1, y1);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
	}

	private static RawImage Half(RectTransform parent, string name, Texture tex, float u, float w)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		GameObject val = new GameObject(name, new Type[2]
		{
			typeof(RectTransform),
			typeof(RawImage)
		});
		val.transform.SetParent((Transform)(object)parent, false);
		RawImage component = val.GetComponent<RawImage>();
		RectTransform rectTransform = ((Graphic)component).rectTransform;
		rectTransform.anchorMin = new Vector2(u, 0f);
		rectTransform.anchorMax = new Vector2(u + w, 1f);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		((Transform)rectTransform).localScale = Vector3.one;
		Paint(component, tex, u, w);
		((Graphic)component).raycastTarget = name == "Face";
		return component;
	}

	private static void Spine(RawImage image, bool left)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		((Graphic)image).rectTransform.pivot = new Vector2(left ? 1f : 0f, 0.5f);
	}

	private static void Paint(RawImage image, Texture tex, float u, float w)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)image == (Object)null))
		{
			image.texture = tex;
			image.uvRect = new Rect(u, 0f, w, 1f);
			((Graphic)image).color = Color.white;
		}
	}

	private static void SetOn(RawImage image, bool on)
	{
		if ((Object)(object)image != (Object)null)
		{
			((Component)image).gameObject.SetActive(on);
		}
	}

	private static Button Zone(RectTransform parent, string name, float x0, float y0, float x1, float y1, UnityAction click)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		Image val = UiKit.Image((Transform)(object)parent, name, new Color(1f, 1f, 1f, 0f), raycast: true);
		RectTransform rectTransform = ((Graphic)val).rectTransform;
		rectTransform.anchorMin = new Vector2(x0, y0);
		rectTransform.anchorMax = new Vector2(x1, y1);
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		Button val2 = ((Component)val).gameObject.AddComponent<Button>();
		((Selectable)val2).targetGraphic = (Graphic)(object)val;
		ColorBlock colors = ((Selectable)val2).colors;
		colors.normalColor = new Color(1f, 1f, 1f, 0f);
		colors.highlightedColor = new Color(1f, 0.9f, 0.55f, 0.16f);
		colors.pressedColor = new Color(1f, 0.8f, 0.4f, 0.28f);
		colors.selectedColor = colors.highlightedColor;
		colors.fadeDuration = 0.06f;
		((Selectable)val2).colors = colors;
		((UnityEvent)val2.onClick).AddListener(click);
		return val2;
	}

	private void Play(AudioClip clip)
	{
		if ((Object)(object)voice != (Object)null && (Object)(object)clip != (Object)null)
		{
			voice.PlayOneShot(clip, 0.45f);
		}
	}

	private static float Smooth(float t)
	{
		float u = Mathf.Clamp01(t);
		return u * u * u * (u * (u * 6f - 15f) + 10f);
	}

	private static float EaseOutBack(float t)
	{
		float num = Mathf.Clamp01(t) - 1f;
		return 1f + 2.55f * num * num * num + 1.55f * num * num;
	}

	private static AudioClip Rustle(float seconds, float tone, int seed)
	{
		int num = Mathf.Max(1, Mathf.RoundToInt(22050f * seconds));
		float[] array = new float[num];
		System.Random random = new System.Random(seed);
		for (int i = 0; i < num; i++)
		{
			float num2 = (float)i / (float)num;
			float num3 = Mathf.Sin(num2 * MathF.PI) * Mathf.Exp((0f - num2) * 4f);
			float num4 = (float)random.NextDouble() * 2f - 1f;
			array[i] = (num4 * 0.7f + Mathf.Sin(num2 * tone) * 0.3f) * num3 * 0.4f;
		}
		AudioClip val = AudioClip.Create("book", num, 1, 22050, false);
		val.SetData(array, 0);
		return val;
	}
}
