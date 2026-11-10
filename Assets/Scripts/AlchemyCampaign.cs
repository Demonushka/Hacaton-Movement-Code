using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class AlchemyCampaign : MonoBehaviour
{
	public bool Busy { get; private set; }

	public bool ShowingMap { get; private set; }

	public bool UseLegacyMap = true;

	public string Heading { get; private set; } = "Алхимия";

	public string Banner { get; private set; } = "";

	public string Coach { get; private set; } = "";

	private GameObject root;

	private GameObject mapPage;

	private GameObject brewPage;

	private GameObject finalePage;

	private RectTransform brewPanel;

	private TMP_Text potLine;

	private TMP_Text noteLine;

	private readonly Button[] chips = new Button[10];

	private readonly List<int> pot = new List<int>(3);

	private AlchemyActState act;

	private AlchemyActs.ListenState listen;

	private int level;

	private int selected;

	private bool cooked;

	private bool stir;

	private string note = "";

	private string taken = "";

	public System.Action OnLeave;

	public System.Action OnExit;

	public System.Action<int> OnLevelStarted;

	public System.Action<int> OnIngredient;

	public bool ResultOpen { get; private set; }

	public bool RewardOpen { get; private set; }

	public bool ResultOk { get; private set; }

	public string ResultTitle { get; private set; } = "";

	public string ResultBody { get; private set; } = "";

	public bool CanNext
	{
		get
		{
			return ResultOk && level < 10 && AlchemyLab.LevelOpen(level + 1);
		}
	}

	public void Build(Transform parent)
	{
		AlchemyLab.Load();
		root = new GameObject("Alchemy Campaign", typeof(RectTransform));
		root.transform.SetParent(parent, false);
		RectTransform rect = root.GetComponent<RectTransform>();
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		mapPage = Card(root.transform, "Levels");
		BuildMap(mapPage.transform);
		brewPage = new GameObject("Brew", typeof(RectTransform));
		brewPage.transform.SetParent(root.transform, false);
		RectTransform brewRect = brewPage.GetComponent<RectTransform>();
		brewRect.anchorMin = Vector2.zero;
		brewRect.anchorMax = Vector2.one;
		brewRect.offsetMin = Vector2.zero;
		brewRect.offsetMax = Vector2.zero;
		Image veil = brewPage.AddComponent<Image>();
		veil.color = new Color(0f, 0f, 0f, 0f);
		veil.raycastTarget = false;
		brewPanel = Panel(brewPage.transform, "Brew Panel");
		BuildBrew(brewPanel);
		finalePage = Card(root.transform, "Finale");
		BuildFinale(finalePage.transform);
		root.SetActive(false);
		Busy = false;
	}

	public void OpenMap()
	{
		if (root == null)
		{
			return;
		}
		AlchemyLab.Load();
		Busy = true;
		root.SetActive(true);
		root.transform.SetAsLastSibling();
		mapPage.SetActive(UseLegacyMap);
		brewPage.SetActive(false);
		ShowingMap = true;
		finalePage.SetActive(false);
		RefreshMap();
		Heading = "Алхимия";
		Banner = "Десять зелий. Первые три уровня показывают рецепт. Дальше состав ищите сами.";
		note = "";
	}

	public void Hide()
	{
		Busy = false;
		ShowingMap = false;
		if (root != null)
		{
			root.SetActive(false);
		}
	}

	public void OpenLevel(int index)
	{
		StartLevel(index);
	}

	public void RequestLeave()
	{
		Leave();
	}

	public void CloseLab()
	{
		ResultOpen = false;
		RewardOpen = false;
		ShowingMap = false;
		Busy = false;
		pot.Clear();
		if (root != null)
		{
			root.SetActive(false);
		}
	}

	public void RetryLevel()
	{
		if (level < 1)
		{
			return;
		}
		ResultOpen = false;
		RewardOpen = false;
		StartLevel(level);
	}

	public void NextLevel()
	{
		if (!CanNext)
		{
			return;
		}
		ResultOpen = false;
		RewardOpen = false;
		StartLevel(level + 1);
	}

	public bool TakeReward()
	{
		if (!RewardOpen)
		{
			return false;
		}
		bool next = CanNext;
		RewardOpen = false;
		ResultOpen = false;
		return next;
	}

	public int RewardLevel => level;

	public void Place(bool controlsOnRight)
	{
		if (brewPanel == null)
		{
			return;
		}
		if (controlsOnRight)
		{
			brewPanel.anchorMin = new Vector2(0.02f, 0.06f);
			brewPanel.anchorMax = new Vector2(0.42f, 0.9f);
		}
		else
		{
			brewPanel.anchorMin = new Vector2(0.56f, 0.16f);
			brewPanel.anchorMax = new Vector2(0.98f, 0.9f);
		}
		brewPanel.offsetMin = Vector2.zero;
		brewPanel.offsetMax = Vector2.zero;
	}

	public bool TakeStir()
	{
		bool flag = stir;
		stir = false;
		return flag;
	}

	public void Tick(float dt, float channelA, float channelB)
	{
		if (!Busy || cooked || ResultOpen || pot.Count >= 3)
		{
			return;
		}
		int num = AlchemyActs.Listen(ref listen, channelA, channelB, dt);
		if (num >= 1)
		{
			pot.Add(num);
			taken = "Принято: " + AlchemyLab.Name(num) + ".";
			selected = 0;
			act = default(AlchemyActState);
			stir = true;
			if (pot.Count < 3 && OnIngredient != null)
			{
				OnIngredient(num);
			}
		}
		Coach = (string.IsNullOrEmpty(taken) ? "" : taken + "\n") + PotLine() + "\n" + AlchemyActs.Describe(listen, channelA, channelB);
		Banner = RecipeHint();
		if (pot.Count >= 3)
		{
			Finish();
		}
	}

	private string PotLine()
	{
		if (pot.Count == 0)
		{
			return "В котле пока пусто.";
		}
		string[] names = new string[pot.Count];
		for (int i = 0; i < pot.Count; i++)
		{
			names[i] = AlchemyLab.Name(pot[i]);
		}
		return "В котле: " + string.Join(", ", names) + ".";
	}

	private void Finish()
	{
		if (ResultOpen)
		{
			return;
		}
		if (pot.Count == 0)
		{
			note = "Котёл пуст. Сначала добавьте ингредиенты.";
			PaintBrew();
			return;
		}
		bool flag = AlchemyLab.MatchesLevel(level, pot);
		ResultOk = flag;
		RewardOpen = false;
		if (flag)
		{
			bool fresh = !AlchemyLab.Has(level);
			if (fresh)
			{
				AlchemyLab.Collect(level);
			}
			cooked = true;
			stir = true;
			ResultTitle = AlchemyLab.PotionName(level);
			ResultBody = "Состав совпал с рецептом. Уровень пройден.";
			RewardOpen = fresh && AlchemyLab.Has(level);
		}
		else
		{
			stir = false;
			ResultTitle = AlchemyLab.UnstableName(pot);
			ResultBody = "Состав не совпал с рецептом. " + PotLine() + " Можно сварить заново.";
		}
		ResultOpen = true;
		ShowingMap = false;
		selected = 0;
		act = default(AlchemyActState);
		listen = default(AlchemyActs.ListenState);
		Heading = "Алхимия · " + level + "/10";
		Banner = RecipeHint();
		if (brewPage != null)
		{
			brewPage.SetActive(false);
		}
		if (mapPage != null)
		{
			mapPage.SetActive(false);
		}
		if (finalePage != null)
		{
			finalePage.SetActive(false);
		}
	}

	private void ClearPot()
	{
		pot.Clear();
		selected = 0;
		act = default(AlchemyActState);
		cooked = false;
		note = "Котёл пуст. Можно собирать состав заново.";
		PaintBrew();
	}

	private void StartLevel(int index)
	{
		if (!AlchemyLab.LevelOpen(index))
		{
			return;
		}
		level = index;
		ShowingMap = false;
		ResultOpen = false;
		RewardOpen = false;
		Busy = true;
		if (root != null)
		{
			root.SetActive(true);
		}
		selected = 0;
		cooked = false;
		pot.Clear();
		act = default(AlchemyActState);
		note = "";
		taken = "";
		Coach = "";
		listen = default(AlchemyActs.ListenState);
		mapPage.SetActive(false);
		finalePage.SetActive(false);
		if (brewPage != null)
		{
			brewPage.SetActive(false);
		}
		Heading = "Алхимия · " + index + "/10";
		Banner = RecipeHint();
		PaintBrew();
		OnLevelStarted?.Invoke(level);
	}

	private void ExitLab()
	{
		CloseLab();
		if (OnExit != null)
		{
			OnExit();
			return;
		}
		OpenMap();
	}

	private string RecipeHint()
	{
		int[] array = AlchemyLab.RecipeOf(level);
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = AlchemyLab.Name(array[i]);
		}
		return AlchemyLab.PotionName(level) + ": " + string.Join(", ", array2);
	}

	private void PaintBrew()
	{
		if (potLine != null)
		{
			potLine.text = RecipeHint();
		}
		if (noteLine != null)
		{
			noteLine.text = note ?? "";
			LayoutElement layoutElement = noteLine.GetComponent<LayoutElement>();
			if (layoutElement != null)
			{
				float num = (string.IsNullOrEmpty(note) ? 0f : 36f);
				layoutElement.minHeight = num;
				layoutElement.preferredHeight = num;
			}
		}
		for (int j = 0; j < chips.Length; j++)
		{
			if (!(chips[j] == null))
			{
				int num = j + 1;
				bool flag = pot.Contains(num);
				bool flag2 = selected == num;
				Color color = (flag ? new Color(0.28f, 0.42f, 0.24f, 0.96f) : (flag2 ? new Color(0.72f, 0.46f, 0.16f, 0.98f) : new Color(0.36f, 0.2f, 0.08f, 0.94f)));
				Tint(chips[j], color);
			}
		}
		if (!ResultOpen)
		{
			Banner = RecipeHint();
		}
	}

	private void Choose(int id)
	{
		if (cooked || ResultOpen)
		{
			return;
		}
		if (pot.Count >= 6)
		{
			note = "В котле уже шесть компонентов. Завершите варку или начните сначала.";
			PaintBrew();
			return;
		}
		selected = id;
		act = default(AlchemyActState);
		act.Id = id;
		note = "Выбран " + AlchemyLab.Name(id) + ". Выполните действие из книги, затем он попадёт в котёл.";
		PaintBrew();
	}

	private void RefreshMap()
	{
		Button[] componentsInChildren = mapPage.GetComponentsInChildren<Button>(true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			string text = componentsInChildren[i].name;
			if (!text.StartsWith("Level "))
			{
				continue;
			}
			if (!int.TryParse(text.Substring(6), out int num))
			{
				continue;
			}
			bool flag = AlchemyLab.LevelOpen(num);
			bool flag2 = AlchemyLab.Has(num);
			componentsInChildren[i].interactable = flag;
			TMP_Text componentInChildren = componentsInChildren[i].GetComponentInChildren<TMP_Text>();
			if (componentInChildren != null)
			{
				string text2 = num + ". ";
				if (!flag)
				{
					text2 += "Закрыт";
				}
				else
				{
					text2 += AlchemyLab.PotionName(num);
					if (flag2)
					{
						text2 += " · Готово";
					}
				}
				componentInChildren.text = text2;
			}
			Color color = ((!flag) ? new Color(0.22f, 0.14f, 0.08f, 0.72f) : (flag2 ? new Color(0.3f, 0.42f, 0.24f, 0.96f) : (AlchemyLab.IsLesson(num) ? new Color(0.62f, 0.4f, 0.14f, 0.96f) : new Color(0.4f, 0.22f, 0.1f, 0.96f))));
			Tint(componentsInChildren[i], color);
		}
	}

	private void BuildMap(Transform parent)
	{
		UiKit.Label(parent, "Обучение", 24, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f));
		for (int i = 1; i <= 3; i++)
		{
			int num = i;
			Button button = UiKit.Button(parent, i + ".", () =>
			{
				StartLevel(num);
			}, 22, 52f);
			button.name = "Level " + i;
		}
		UiKit.Label(parent, "Опыты", 24, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.58f, 1f));
		for (int j = 4; j <= 10; j++)
		{
			int num2 = j;
			Button button2 = UiKit.Button(parent, j + ".", () =>
			{
				StartLevel(num2);
			}, 22, 52f);
			button2.name = "Level " + j;
		}
		UiKit.Button(parent, "К дворам", Leave, 22, 52f);
	}

	private void BuildBrew(Transform parent)
	{
		potLine = UiKit.Label(parent, "", 18, TextAnchor.UpperLeft, new Color(0.97f, 0.92f, 0.82f, 0.96f));
		LayoutElement recipeLayout = potLine.GetComponent<LayoutElement>();
		recipeLayout.minHeight = 104f;
		recipeLayout.preferredHeight = 104f;
		noteLine = UiKit.Label(parent, "", 18, TextAnchor.UpperLeft, new Color(0.95f, 0.84f, 0.58f, 0.95f));
		noteLine.GetComponent<LayoutElement>().minHeight = 0f;
		for (int i = 1; i <= 10; i++)
		{
			int num = i;
			Button button = UiKit.Button(parent, AlchemyLab.Name(i), () =>
			{
				Choose(num);
			}, 18, 40f);
			chips[i - 1] = button;
		}
		UiKit.Button(parent, "Завершить варку", Finish, 20, 48f);
		UiKit.Button(parent, "Сначала", ClearPot, 20, 44f);
		UiKit.Button(parent, "К уровням", ExitLab, 20, 44f);
	}

	private void BuildFinale(Transform parent)
	{
		UiKit.Label(parent, "Кампания алхимии пройдена", 28, TextAnchor.MiddleCenter, new Color(0.95f, 0.84f, 0.58f, 1f));
		UiKit.Label(parent, "Десять зелий приготовлены. Новых уровней нет.", 22, TextAnchor.MiddleCenter, new Color(0.97f, 0.92f, 0.82f, 0.94f));
		UiKit.Button(parent, "К уровням", OpenMap, 22, 52f);
		UiKit.Button(parent, "К дворам", Leave, 22, 56f);
	}

	private static void Tint(Button button, Color color)
	{
		if (button == null)
		{
			return;
		}
		ColorBlock colors = button.colors;
		colors.normalColor = color;
		colors.highlightedColor = color;
		colors.selectedColor = color;
		colors.pressedColor = color * 0.85f;
		colors.disabledColor = color * 0.7f;
		button.colors = colors;
	}

	private void Leave()
	{
		Hide();
		OnLeave?.Invoke();
	}

	private static GameObject Card(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
		gameObject.transform.SetParent(parent, false);
		RectTransform rect = gameObject.GetComponent<RectTransform>();
		rect.anchorMin = new Vector2(0.18f, 0.08f);
		rect.anchorMax = new Vector2(0.82f, 0.92f);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		Image image = gameObject.GetComponent<Image>();
		image.color = new Color(0.16f, 0.09f, 0.04f, 0.94f);
		VerticalLayoutGroup layout = gameObject.GetComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(18, 18, 16, 16);
		layout.spacing = 6f;
		layout.childAlignment = TextAnchor.UpperCenter;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		return gameObject;
	}

	private static RectTransform Panel(Transform parent, string name)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
		gameObject.transform.SetParent(parent, false);
		RectTransform rect = gameObject.GetComponent<RectTransform>();
		Image image = gameObject.GetComponent<Image>();
		image.color = new Color(0.1f, 0.06f, 0.03f, 0.9f);
		VerticalLayoutGroup layout = gameObject.GetComponent<VerticalLayoutGroup>();
		layout.padding = new RectOffset(10, 10, 8, 8);
		layout.spacing = 4f;
		layout.childAlignment = TextAnchor.UpperCenter;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;
		return rect;
	}
}
