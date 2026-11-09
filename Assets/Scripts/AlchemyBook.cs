using System;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Events;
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

	private const float OpenTime = 0.62f;

	private const float TurnTime = 0.48f;

	private const float CloseTime = 0.46f;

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

	private bool available;

	private bool shown;

	private Motion motion;

	private float anim;

	private int page;

	private int turnTo;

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
		pages = new Texture2D[2]
		{
			Resources.Load<Texture2D>("Art/book_spread_1"),
			Resources.Load<Texture2D>("Art/book_spread_2")
		};
		if ((Object)(object)pages[0] == (Object)null && (Object)(object)pages[1] == (Object)null)
		{
			Debug.LogWarning((object)"Книга: в Resources/Art нет book_spread_1 и book_spread_2.");
			return;
		}
		if ((Object)(object)pages[0] == (Object)null)
		{
			pages[0] = pages[1];
		}
		if ((Object)(object)pages[1] == (Object)null)
		{
			pages[1] = pages[0];
		}
		voice = ((Component)this).gameObject.AddComponent<AudioSource>();
		voice.playOnAwake = false;
		voice.spatialBlend = 0f;
		openClip = Rustle(0.34f, 90f, 11);
		turnClip = Rustle(0.2f, 150f, 29);
		closeClip = Rustle(0.3f, 70f, 47);
		icon = MakeIcon(canvas);
		overlay = UiKit.Stretch(canvas, "Alchemy Book");
		dim = UiKit.Image((Transform)(object)overlay, "Dim", new Color(0.02f, 0.01f, 0.01f, 0f), raycast: true);
		UiKit.Stretch(((Graphic)dim).rectTransform);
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
		RawImage val5 = Half(book, "Shadow", (Texture)(object)pages[0], 0f, 1f);
		((Graphic)val5).color = new Color(0f, 0f, 0f, 0.45f);
		((Graphic)val5).rectTransform.anchorMin = new Vector2(-0.02f, -0.03f);
		((Graphic)val5).rectTransform.anchorMax = new Vector2(1.03f, 1.01f);
		((Graphic)val5).raycastTarget = false;
		face = Half(book, "Face", (Texture)(object)pages[0], 0f, 1f);
		underLeft = Half(book, "Under Left", (Texture)(object)pages[1], 0f, 0.5f);
		underRight = Half(book, "Under Right", (Texture)(object)pages[1], 0.5f, 0.5f);
		overLeft = Half(book, "Over Left", (Texture)(object)pages[0], 0f, 0.5f);
		overRight = Half(book, "Over Right", (Texture)(object)pages[0], 0.5f, 0.5f);
		Spine(overLeft, left: true);
		Spine(overRight, left: false);
		HideTurn();
		previous = Zone(book, "Prev", 0f, 0.12f, 0.1f, 0.9f, () =>
		{
			Turn(-1);
		});
		next = Zone(book, "Next", 0.9f, 0.12f, 1f, 0.9f, () =>
		{
			Turn(1);
		});
		close = Zone(book, "Close", 0.4f, 0f, 0.6f, 0.14f, Close);
		((Transform)UiKit.Label(((Component)close).transform, "Закрыть", 18, (TextAnchor)4, new Color(0.98f, 0.9f, 0.62f, 0.95f), singleLine: true).rectTransform).localScale = Vector3.one;
		((Component)overlay).gameObject.SetActive(false);
		shown = false;
		SetAvailable(on: false);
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

	public void Tick(float dt)
	{
		if (pages == null || motion == Motion.None)
		{
			return;
		}
		float num;
		if (motion == Motion.Open)
		{
			num = 0.62f;
		}
		else
		{
			num = ((motion == Motion.Turn) ? 0.48f : 0.46f);
		}
		anim += dt / num;
		float num2 = Mathf.Clamp01(anim);
		if (motion == Motion.Open)
		{
			PoseOpen(EaseOutBack(num2));
		}
		else if (motion == Motion.Close)
		{
			PoseOpen(1f - Smooth(num2));
		}
		else
		{
			PoseTurn(Smooth(num2));
		}
		if (!(num2 < 1f))
		{
			if (motion == Motion.Turn)
			{
				page = turnTo;
			}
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
			((Transform)overlay).SetAsLastSibling();
			((Component)overlay).gameObject.SetActive(true);
			Settle();
			motion = Motion.Open;
			anim = 0f;
			PoseOpen(0f);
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
			if (num >= 0 && num < pages.Length)
			{
				turnTo = num;
				motion = Motion.Turn;
				anim = 0f;
				ShowTurn(page, num);
				Play(turnClip);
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
			face.texture = (Texture)(object)pages[page];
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
			((Graphic)dim).color = new Color(0.02f, 0.01f, 0.01f, 0.62f);
		}
		if ((Object)(object)previous != (Object)null)
		{
			((Selectable)previous).interactable = page > 0;
		}
		if ((Object)(object)next != (Object)null)
		{
			((Selectable)next).interactable = page < pages.Length - 1;
		}
	}

	private void PoseOpen(float u)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)book == (Object)null))
		{
			float num = Mathf.Lerp(0.05f, 1f, u);
			float num2 = Mathf.Lerp(0.42f, 1f, Smooth(Mathf.Clamp01(u)));
			float num3 = Mathf.Sin(Mathf.Clamp01(u) * MathF.PI) * 3.2f;
			((Transform)book).localScale = new Vector3(num, num2, 1f);
			((Transform)book).localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(7f, 0f, u) + num3 * (1f - u));
			book.anchoredPosition = Vector2.Lerp(new Vector2(520f, -360f), Vector2.zero, Smooth(Mathf.Clamp01(u)));
			if ((Object)(object)dim != (Object)null)
			{
				((Graphic)dim).color = new Color(0.02f, 0.01f, 0.01f, Mathf.Lerp(0f, 0.62f, Smooth(Mathf.Clamp01(u))));
			}
		}
	}

	private void PoseTurn(float t)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)face != (Object)null)
		{
			((Component)face).gameObject.SetActive(false);
		}
		if ((Object)(object)overRight != (Object)null)
		{
			((Transform)((Graphic)overRight).rectTransform).localScale = new Vector3(1f - t, 1f, 1f);
		}
		if ((Object)(object)overLeft != (Object)null)
		{
			((Transform)((Graphic)overLeft).rectTransform).localScale = new Vector3(t, 1f, 1f);
		}
	}

	private void ShowTurn(int from, int to)
	{
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)face != (Object)null)
		{
			((Component)face).gameObject.SetActive(false);
		}
		Paint(underLeft, (Texture)(object)pages[to], 0f, 0.5f);
		Paint(underRight, (Texture)(object)pages[to], 0.5f, 0.5f);
		Paint(overLeft, (Texture)(object)pages[to], 0f, 0.5f);
		Paint(overRight, (Texture)(object)pages[from], 0.5f, 0.5f);
		SetOn(underLeft, on: true);
		SetOn(underRight, on: true);
		SetOn(overLeft, on: true);
		SetOn(overRight, on: true);
		((Transform)((Graphic)overLeft).rectTransform).localScale = new Vector3(0f, 1f, 1f);
		((Transform)((Graphic)overRight).rectTransform).localScale = Vector3.one;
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
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Expected Obj, but got Unknown
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		Image val = UiKit.Image(canvas, "Book Icon", new Color(0.36f, 0.16f, 0.07f, 0.94f), raycast: true);
		RectTransform rectTransform = ((Graphic)val).rectTransform;
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(1f, 0f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(1f, 0f);
		rectTransform.anchoredPosition = new Vector2(-28f, 28f);
		rectTransform.sizeDelta = new Vector2(168f, 112f);
		((Transform)rectTransform).localScale = Vector3.one;
		iconPlate = val;
		Button val3 = ((Component)val).gameObject.AddComponent<Button>();
		((Selectable)val3).targetGraphic = (Graphic)(object)val;
		ColorBlock colors = ((Selectable)val3).colors;
		colors.normalColor = new Color(0.46f, 0.22f, 0.08f, 0.96f);
		colors.highlightedColor = new Color(0.72f, 0.42f, 0.16f, 1f);
		colors.pressedColor = new Color(0.28f, 0.12f, 0.05f, 1f);
		colors.selectedColor = colors.highlightedColor;
		colors.fadeDuration = 0.08f;
		((Selectable)val3).colors = colors;
		((UnityEvent)val3.onClick).AddListener((UnityAction)Open);
		((Component)val).gameObject.AddComponent<BookIconPress>();
		GameObject val4 = new GameObject("Thumb", new Type[2]
		{
			typeof(RectTransform),
			typeof(RawImage)
		});
		val4.transform.SetParent(((Component)val).transform, false);
		RawImage component = val4.GetComponent<RawImage>();
		component.texture = (Texture)(object)pages[0];
		((Graphic)component).raycastTarget = false;
		RectTransform rectTransform2 = ((Graphic)component).rectTransform;
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		rectTransform2.offsetMin = new Vector2(8f, 8f);
		rectTransform2.offsetMax = new Vector2(-8f, -8f);
		Image val5 = UiKit.Image(((Component)val).transform, "Edge", new Color(0.95f, 0.8f, 0.42f, 0.9f));
		((Graphic)val5).raycastTarget = false;
		UiKit.Stretch(((Graphic)val5).rectTransform);
		((Graphic)val5).rectTransform.offsetMin = new Vector2(3f, 3f);
		((Graphic)val5).rectTransform.offsetMax = new Vector2(-3f, -3f);
		Image val6 = UiKit.Image(((Component)val5).transform, "Hole", new Color(0.36f, 0.16f, 0.07f, 1f));
		((Graphic)val6).raycastTarget = false;
		UiKit.Stretch(((Graphic)val6).rectTransform);
		((Graphic)val6).rectTransform.offsetMin = new Vector2(2f, 2f);
		((Graphic)val6).rectTransform.offsetMax = new Vector2(-2f, -2f);
		((Component)component).transform.SetAsLastSibling();
		return rectTransform;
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
		return t * t * (3f - 2f * t);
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
