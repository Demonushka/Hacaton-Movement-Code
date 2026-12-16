using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Каталог и хранилище подсистемы алхимии: 10 ингредиентов, 10 зелий, 10 рецептов по три
/// ингредиента, правила открытия уровней и подсказок, сопоставление состава с рецептом
/// и сохранение прогресса в PlayerPrefs.
/// </summary>
/// <remarks>
/// Состояние статическое и общее: перед чтением прогресса обязателен Load(), иначе Owned = 0
/// и все уровни кроме первого закрыты. Класс не создаёт объекты сцены и не рисует интерфейс.
/// Используется в AlchemyCampaign, TrailGame, GameShell, AlchemyBook и AlchemyShelf.
/// </remarks>
public static class AlchemyLab
{
	/// <summary>Исполняемое действие одного ингредиента в «битовой» алхимии ядра.</summary>
	/// <remarks>Пороги и длительности совпадают с текстами How[] каталога.</remarks>
	public sealed class Step
	{
		public int Id;

		public float Progress;

		public bool Done;

		private float hold;

		private int phase;

		private bool pressed;

		private float pressTime;

		private bool tooLong;

		/// <summary>Сбрасывает состояние шага и берёт в работу ингредиент id.</summary>
		/// <param name="id">Номер ингредиента 1..10.</param>
		public void Begin(int id)
		{
			Id = id;
			Progress = 0f;
			Done = false;
			hold = 0f;
			phase = 0;
			pressed = false;
			pressTime = 0f;
			tooLong = false;
		}

		/// <summary>Продвигает распознавание действия по каналам; при успехе ставит Done = true.</summary>
		/// <param name="a">Калиброванное значение канала A (0..1).</param>
		/// <param name="b">Калиброванное значение канала B (0..1).</param>
		/// <param name="dt">Дельта времени в секундах, отрицательные значения обрезаются до 0.</param>
		/// <remarks>Вызывать один раз за кадр; Progress пригоден для индикатора.</remarks>
		public void Tick(float a, float b, float dt)
		{
			if (!Done)
			{
				dt = Mathf.Max(0f, dt);
				switch (Id)
				{
				case 1:
					Hold(a, 2f, dt);
					break;
				case 2:
					Hold(b, 1f, dt);
					break;
				case 3:
					Strong(a, dt);
					break;
				case 4:
					Hold(b, 2f, dt);
					break;
				case 5:
					Pulse(a, dt, finish: true);
					break;
				case 6:
					HoldThen(a, b, dt);
					break;
				case 7:
					PulseThen(a, b, dt);
					break;
				case 8:
					Hold(b, 3f, dt);
					break;
				case 9:
					Strong(b, dt);
					break;
				default:
					Alternate(a, b, dt);
					break;
				}
			}
		}

		private void Hold(float value, float need, float dt)
		{
			if (value >= 0.4f)
			{
				hold += dt;
			}
			else if (value < 0.25f)
			{
				hold = 0f;
			}
			Progress = Mathf.Clamp01(hold / need);
			if (hold >= need)
			{
				Done = true;
			}
		}

		private void Strong(float value, float dt)
		{
			if (value >= 0.8f)
			{
				hold += dt;
			}
			else
			{
				hold = 0f;
			}
			Progress = Mathf.Clamp01(hold / 0.2f);
			if (hold >= 0.2f)
			{
				Done = true;
			}
		}

		private void HoldThen(float first, float second, float dt)
		{
			float num = ((phase == 0) ? first : second);
			if (num >= 0.4f)
			{
				hold += dt;
			}
			else if (num < 0.25f)
			{
				hold = 0f;
			}
			float num2 = Mathf.Clamp01(hold / 1f);
			Progress = ((phase == 0) ? (num2 * 0.5f) : (0.5f + num2 * 0.5f));
			if (!(hold < 1f))
			{
				if (phase == 0)
				{
					phase = 1;
					hold = 0f;
				}
				else
				{
					Done = true;
					Progress = 1f;
				}
			}
		}

		private void Pulse(float value, float dt, bool finish)
		{
			if (!pressed)
			{
				if (value >= 0.35f)
				{
					pressed = true;
					pressTime = 0f;
					tooLong = false;
				}
				return;
			}
			pressTime += dt;
			if (pressTime > 0.5f)
			{
				tooLong = true;
			}
			Progress = (tooLong ? 0f : (Mathf.Clamp01(pressTime / 0.35f) * (finish ? 1f : 0.45f)));
			if (value >= 0.22f)
			{
				return;
			}
			pressed = false;
			bool num = !tooLong && pressTime >= 0.2f && pressTime <= 0.5f;
			pressTime = 0f;
			tooLong = false;
			if (num)
			{
				if (finish)
				{
					Done = true;
					Progress = 1f;
				}
				else
				{
					phase = 1;
				}
			}
		}

		private void PulseThen(float first, float second, float dt)
		{
			float num = ((phase == 0) ? first : second);
			if (!pressed)
			{
				if (num >= 0.35f)
				{
					pressed = true;
					pressTime = 0f;
					tooLong = false;
				}
				return;
			}
			pressTime += dt;
			if (pressTime > 0.5f)
			{
				tooLong = true;
			}
			float num2 = (tooLong ? 0f : Mathf.Clamp01(pressTime / 0.35f));
			Progress = ((phase == 0) ? (num2 * 0.5f) : (0.5f + num2 * 0.5f));
			if (num >= 0.22f)
			{
				return;
			}
			pressed = false;
			bool num3 = !tooLong && pressTime >= 0.2f && pressTime <= 0.5f;
			pressTime = 0f;
			tooLong = false;
			if (num3)
			{
				if (phase == 0)
				{
					phase = 1;
					Progress = 0.5f;
				}
				else
				{
					Done = true;
					Progress = 1f;
				}
			}
		}

		private void Alternate(float a, float b, float dt)
		{
			float num = ((phase % 2 == 0) ? a : b);
			if (num >= 0.8f)
			{
				hold += dt;
			}
			else if (num < 0.5f)
			{
				hold = 0f;
			}
			float num2 = Mathf.Clamp01(hold / 1f);
			Progress = Mathf.Clamp01(((float)phase + num2) / 3f);
			if (!(hold < 1f))
			{
				phase++;
				hold = 0f;
				if (phase >= 3)
				{
					Done = true;
					Progress = 1f;
				}
			}
		}
	}

	public const int Count = 10;

	public const int LessonCount = 3;

	private const float HoldOn = 0.4f;

	private const float HoldOff = 0.25f;

	private const float StrongOn = 0.8f;

	private const float PulseOn = 0.35f;

	private const float PulseOff = 0.22f;

	private static readonly string[] Names = new string[10] { "Лунный гриб", "Магическая пыль", "Огненный цветок", "Ледяной кристалл", "Теневая трава", "Эфирная эссенция", "Звёздная пыль", "Корень мандрагоры", "Солнечный лепесток", "Кровь дракона" };

	private static readonly string[] Lore = new string[10] { "Гриб, наполненный магией ночи.", "Частицы древней магии.", "Цветок, сохраняющий тепло пламени.", "Кристалл с холодной энергией.", "Растение из сумрачных лесов.", "Концентрированная магическая энергия.", "Частицы упавших звёзд.", "Корень с необычной жизненной силой.", "Лепесток, наполненный светом.", "Редкий алхимический компонент." };

	private static readonly string[] How = new string[10] { "Сжать канал A и удерживать 2 сек.", "Сжать канал B и удерживать 1 сек.", "Сильно сжать канал A, 80–100%.", "Сжать канал B и удерживать 2 сек.", "Удержите каналы A и B вместе около 40% одну секунду.", "Удержите каналы A и B вместе около 60% одну секунду.", "Удержите каналы A и B вместе около 80% одну секунду.", "Удерживать канал B 3 сек.", "Сильно сжать канал B, 80–100%.", "Удержите каналы A и B вместе от 90% одну секунду." };

	public static readonly string[] PotionNames = new string[10] { "Лунная роса", "Искра очага", "Теневой настой", "Солнечный бальзам", "Эфирный свет", "Кровь и лёд", "Ночной огонь", "Корень звёзд", "Пыльца дракона", "Венец алхимика" };

	public static readonly string[] PotionPurpose = new string[10] { "Тихий ночной сбор.", "Согревает очаг.", "Укрывает в сумраке.", "Мягкий дневной свет.", "Собранный магический свет.", "Холодный стойкий отвар.", "Тёплое пламя для темноты.", "Крепкий звёздный отвар.", "Редкая сияющая пыльца.", "Итоговое зелье кампании." };

	public static readonly string[] Discovery = new string[10]
	{
		"Нежный серебристый настой, вобравший силу ночного света. Его капли мерцают в темноте и помогают сохранять ясность мысли.",
		"Тёплое зелье, в котором живёт крошечный огонь очага. Оно светится ровным янтарным светом и пахнет домом после долгой дороги.",
		"Тёмный отвар из сумрачных трав. В закрытой склянке он держит тишину леса и не выпускает свет наружу.",
		"Светлое зелье, согретое полуденным солнцем. Золотистые капли пахнут тёплыми травами академии.",
		"Прозрачный настой, в котором собрано мягкое магическое сияние. В темноте склянка светится сама, без пламени.",
		"Холодный отвар, где жар и стужа стоят рядом и не гасят друг друга. Склянка остаётся прохладной даже у огня.",
		"Тёмное зелье с тихим внутренним пламенем. Оно горит без дыма и освещает только то, что находится совсем рядом.",
		"Густой отвар из звёздной пыли и корня мандрагоры. На дне склянки медленно кружатся крошечные искры.",
		"Редкое зелье с лёгким золотым блеском. Пыльца держится в жидкости и переливается, если повернуть склянку.",
		"Итоговое зелье десяти опытов. В нём сходятся ночь, огонь и холод, и склянка светится спокойным ровным светом."
	};

	private static readonly int[][] Recipes = new int[10][]
	{
		new int[3] { 1, 2, 4 },
		new int[3] { 3, 7, 9 },
		new int[3] { 4, 5, 8 },
		new int[3] { 2, 3, 9 },
		new int[3] { 2, 6, 7 },
		new int[3] { 4, 8, 10 },
		new int[3] { 1, 3, 5 },
		new int[3] { 6, 7, 8 },
		new int[3] { 2, 5, 9 },
		new int[3] { 1, 4, 6 }
	};

	private static readonly string[] UnstableNames = new string[8] { "Мутный осадок", "Кислая жижа", "Серый пар", "Лопнувшая пена", "Горькая муть", "Треснувшая склянка", "Холодный дым", "Ржавый отвар" };

	public static int OpenLevel = 1;

	public static int Owned;

	public static int Practice;

	public static readonly int[] Fails = new int[10];

	public static readonly int[] Hints = new int[10];

	private const string OpenKey = "tt_potion_open";

	private const string OwnedKey = "tt_potion_bits";

	private const string FailsKey = "tt_potion_fails";

	private const string HintsKey = "tt_potion_hints";

	private const string PracticeKey = "tt_brew_practice";

	/// <summary>Название ингредиента.</summary>
	/// <param name="id">Номер ингредиента; clamp-ится к 1..10.</param>
	/// <returns>Название из каталога Names.</returns>
	public static string Name(int id)
	{
		return Names[Mathf.Clamp(id, 1, 10) - 1];
	}

	/// <summary>Проверяет, является ли уровень обучающим (1..3) - там рецепт показывается открыто.</summary>
	/// <param name="level">Номер уровня.</param>
	/// <returns>true для уровней 1..3.</returns>
	public static bool IsLesson(int level)
	{
		if (level >= 1)
		{
			return level <= 3;
		}
		return false;
	}

	/// <summary>Текст карточки ингредиента: название, лор и способ показать его каналами.</summary>
	/// <param name="id">Номер ингредиента 1..10.</param>
	/// <returns>Многострочный текст карточки.</returns>
	public static string Card(int id)
	{
		int num = Mathf.Clamp(id, 1, 10) - 1;
		return Names[num] + "\n" + Lore[num] + "\n" + How[num];
	}

	/// <summary>Короткая строка рецепта: название ингредиента и требуемый жест.</summary>
	/// <param name="id">Номер ингредиента 1..10.</param>
	/// <returns>Строка вида «Название. Способ.».</returns>
	public static string GestureLine(int id)
	{
		return Name(id) + ". " + How[Mathf.Clamp(id, 1, 10) - 1];
	}

	/// <summary>Назначение зелья.</summary>
	/// <param name="potion">Номер зелья 1..10.</param>
	/// <returns>Текст назначения.</returns>
	public static string Purpose(int potion)
	{
		return PotionPurpose[Mathf.Clamp(potion, 1, 10) - 1];
	}

	/// <summary>Художественный текст открытия зелья - показывается на полке и в карточке награды.</summary>
	/// <param name="potion">Номер зелья 1..10.</param>
	/// <returns>Текст открытия.</returns>
	public static string DiscoveryText(int potion)
	{
		return Discovery[Mathf.Clamp(potion, 1, 10) - 1];
	}

	/// <summary>Состав рецепта уровня.</summary>
	/// <param name="level">Номер уровня 1..10.</param>
	/// <returns>Копия массива ингредиентов; для неверного уровня - пустой массив. Копию можно менять.</returns>
	public static int[] RecipeOf(int level)
	{
		if (level < 1 || level > 10)
		{
			return Array.Empty<int>();
		}
		return (int[])Recipes[level - 1].Clone();
	}

	/// <summary>Многострочная карточка рецепта: название зелья, назначение и по строке на ингредиент.</summary>
	/// <param name="level">Номер уровня 1..10.</param>
	/// <returns>Текст карточки или пустая строка для неверного уровня.</returns>
	public static string RecipeCard(int level)
	{
		int[] array = RecipeOf(level);
		if (array.Length == 0)
		{
			return "";
		}
		string text = PotionName(level) + "\n" + Purpose(level);
		for (int i = 0; i < array.Length; i++)
		{
			text = text + "\n" + GestureLine(array[i]) + " · 1";
		}
		return text;
	}

	/// <summary>Сверяет сваренный состав с рецептом уровня без учёта порядка ингредиентов.</summary>
	/// <param name="level">Номер уровня 1..10.</param>
	/// <param name="ids">Состав из котла.</param>
	/// <returns>true, если длина совпадает с рецептом и наборы ингредиентов равны; null и неверная длина - false.</returns>
	public static bool MatchesLevel(int level, IList<int> ids)
	{
		int[] array = RecipeOf(level);
		if (array.Length == 0 || ids == null || ids.Count != array.Length)
		{
			return false;
		}
		int[] array2 = new int[ids.Count];
		for (int i = 0; i < ids.Count; i++)
		{
			array2[i] = ids[i];
		}
		Array.Sort(array);
		Array.Sort(array2);
		return Same(array2, array);
	}

	/// <summary>Строка рецепта для обучающего уровня.</summary>
	/// <param name="level">Номер уровня.</param>
	/// <returns>«Зелье: инг1, инг2, инг3.» для уровней 1..3, иначе пустая строка.</returns>
	public static string LessonRecipe(int level)
	{
		if (!IsLesson(level))
		{
			return "";
		}
		int[] array = Recipes[level - 1];
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = Name(array[i]);
		}
		return PotionName(level) + ": " + string.Join(", ", array2) + ".";
	}

	/// <summary>Дописывает рецепт обучающего уровня в список вызывающего.</summary>
	/// <param name="level">Номер уровня 1..3.</param>
	/// <param name="into">Целевой список; null - молчаливый выход.</param>
	public static void CopyLesson(int level, List<int> into)
	{
		if (into == null)
		{
			return;
		}
		into.Clear();
		if (IsLesson(level))
		{
			int[] array = Recipes[level - 1];
			for (int i = 0; i < array.Length; i++)
			{
				into.Add(array[i]);
			}
		}
	}

	/// <summary>Подпись кнопки уровня для карты алхимии.</summary>
	/// <param name="level">Номер уровня.</param>
	/// <param name="open">Уровень открыт.</param>
	/// <param name="owned">Зелье уже собрано.</param>
	/// <returns>Текст подписи с пометкой «Закрыт» или «Готово».</returns>
	public static string LevelCaption(int level, bool open, bool owned)
	{
		if (level < 1 || level > 10)
		{
			return "";
		}
		if (IsLesson(level))
		{
			if (!open)
			{
				return "Урок " + level + " · закрыт";
			}
			string text = "Урок " + level + " · " + PotionName(level);
			if (!owned)
			{
				return text;
			}
			return text + " · Готово";
		}
		int num = level - 3;
		if (!open)
		{
			return "Свободная " + num + " · закрыта";
		}
		if (owned)
		{
			return "Свободная " + num + " · " + PotionName(level);
		}
		return "Свободная варка " + num;
	}

	/// <summary>Название зелья.</summary>
	/// <param name="potion">Номер зелья; clamp-ится к 1..10.</param>
	/// <returns>Название из PotionNames.</returns>
	public static string PotionName(int potion)
	{
		return PotionNames[Mathf.Clamp(potion, 1, 10) - 1];
	}

	/// <summary>Проверяет, собрано ли зелье (бит potion-1 в маске Owned).</summary>
	/// <param name="potion">Номер зелья 1..10.</param>
	/// <returns>true, если зелье собрано; вне диапазона - false.</returns>
	public static bool Has(int potion)
	{
		if (potion < 1 || potion > 10)
		{
			return false;
		}
		return (Owned & (1 << potion - 1)) != 0;
	}

	/// <summary>Проверяет, доступен ли уровень: уровень 1 открыт всегда, уровни 2..10 - после сбора предыдущего зелья.</summary>
	/// <param name="level">Номер уровня.</param>
	/// <returns>true, если уровень можно запускать.</returns>
	public static bool LevelOpen(int level)
	{
		switch (level)
		{
		default:
			return false;
		case 1:
			return true;
		case 2:
		case 3:
		case 4:
		case 5:
		case 6:
		case 7:
		case 8:
		case 9:
		case 10:
			return Has(level - 1);
		}
	}

	/// <summary>Проверяет, собраны ли все десять зелий - условие финала кампании.</summary>
	/// <returns>true, если собраны все.</returns>
	public static bool AllCollected()
	{
		for (int i = 1; i <= 10; i++)
		{
			if (!Has(i))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>По составу из ровно трёх ингредиентов находит номер рецепта.</summary>
	/// <param name="ids">Состав из котла.</param>
	/// <returns>Номер рецепта 1..10 или 0, если совпадений нет либо длина не равна трём.</returns>
	public static int Match(IList<int> ids)
	{
		if (ids == null || ids.Count != 3)
		{
			return 0;
		}
		int[] array = new int[ids.Count];
		for (int i = 0; i < ids.Count; i++)
		{
			array[i] = ids[i];
		}
		Array.Sort(array);
		for (int j = 0; j < Recipes.Length; j++)
		{
			int[] array2 = (int[])Recipes[j].Clone();
			Array.Sort(array2);
			if (Same(array, array2))
			{
				return j + 1;
			}
		}
		return 0;
	}

	/// <summary>Детерминированное название неудачного отвара по составу - один и тот же состав даёт одно и то же имя.</summary>
	/// <param name="ids">Состав из котла; null трактуется как пустой.</param>
	/// <returns>Одно из восьми названий («Мутный осадок», «Кислая жижа», ...).</returns>
	public static string UnstableName(IList<int> ids)
	{
		int num = 17;
		int[] array = ((ids == null) ? Array.Empty<int>() : new int[ids.Count]);
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = ids[i];
		}
		Array.Sort(array);
		for (int j = 0; j < array.Length; j++)
		{
			num = num * 31 + array[j];
		}
		if (num < 0)
		{
			num = -num;
		}
		return UnstableNames[num % UnstableNames.Length];
	}

	/// <summary>Подсказка по уровню, растущая с числом провалов.</summary>
	/// <param name="level">Номер уровня 1..10.</param>
	/// <returns>Пустая строка без подсказок; 1 - число ингредиентов; 2 - плюс первый ингредиент; 3 - плюс второй.</returns>
	public static string Hint(int level)
	{
		if (level < 1 || level > 10)
		{
			return "";
		}
		int num = Hints[level - 1];
		if (num <= 0)
		{
			return "";
		}
		int[] array = Recipes[level - 1];
		string text = "Подсказка: ингредиентов " + array.Length + ".";
		if (num >= 2)
		{
			text = text + " Один из них — " + Name(array[0]) + ".";
		}
		if (num >= 3 && array.Length > 1)
		{
			text = text + " Ещё один — " + Name(array[1]) + ".";
		}
		return text;
	}

	/// <summary>Читает прогресс из PlayerPrefs и чинит согласованность: добирает биты зелий до OpenLevel и поднимает OpenLevel по собранным подряд.</summary>
	/// <remarks>Обязателен перед любым чтением прогресса; вызывается в AlchemyCampaign.Build и OpenMap.</remarks>
	public static void Load()
	{
		OpenLevel = Mathf.Clamp(PlayerPrefs.GetInt("tt_potion_open", 1), 1, 11);
		Owned = PlayerPrefs.GetInt("tt_potion_bits", 0);
		Parse(PlayerPrefs.GetString("tt_potion_fails", ""), Fails);
		Parse(PlayerPrefs.GetString("tt_potion_hints", ""), Hints);
		Practice = Mathf.Max(0, PlayerPrefs.GetInt("tt_brew_practice", 0));
		for (int i = 1; i < OpenLevel && i <= 10; i++)
		{
			Owned |= 1 << i - 1;
		}
		int num = 1;
		for (int j = 1; j <= 10 && Has(j); j++)
		{
			num = j + 1;
		}
		if (num > OpenLevel)
		{
			OpenLevel = num;
		}
	}

	/// <summary>Пишет прогресс в PlayerPrefs и фиксирует его на диске (PlayerPrefs.Save).</summary>
	public static void Save()
	{
		PlayerPrefs.SetInt("tt_potion_open", OpenLevel);
		PlayerPrefs.SetInt("tt_potion_bits", Owned);
		PlayerPrefs.SetString("tt_potion_fails", Join(Fails));
		PlayerPrefs.SetString("tt_potion_hints", Join(Hints));
		PlayerPrefs.SetInt("tt_brew_practice", Practice);
		PlayerPrefs.Save();
	}

	/// <summary>Засчитывает зелье: ставит бит в Owned, пересчитывает OpenLevel и сохраняет прогресс.</summary>
	/// <param name="potion">Номер зелья 1..10.</param>
	/// <returns>true, если зелье собрано впервые; false, если уже собрано или номер вне диапазона.</returns>
	/// <remarks>Единственная точка, где маска зелий и OpenLevel меняются согласованно. Прямо в Owned не писать.</remarks>
	public static bool Collect(int potion)
	{
		if (potion < 1 || potion > 10 || Has(potion))
		{
			return false;
		}
		Owned |= 1 << potion - 1;
		int num = 1;
		for (int i = 1; i <= 10 && Has(i); i++)
		{
			num = i + 1;
		}
		if (num > OpenLevel)
		{
			OpenLevel = num;
		}
		Save();
		return true;
	}

	/// <summary>Увеличивает счётчик тренировочных варок и сохраняет прогресс.</summary>
	public static void NotePractice()
	{
		Practice++;
		Save();
	}

	/// <summary>Засчитывает провал уровня и при необходимости повышает уровень подсказки (3 провала - 1, 5 - 2, 7 - 3).</summary>
	/// <param name="level">Номер уровня 1..10; вне диапазона ничего не делается.</param>
	/// <remarks>Подсказка только растёт. В текущей сборке из игрового цикла не вызывается.</remarks>
	public static void NoteFail(int level)
	{
		if (level >= 1 && level <= 10)
		{
			Fails[level - 1]++;
			int num = Fails[level - 1];
			int num2 = 0;
			if (num >= 3)
			{
				num2 = 1;
			}
			if (num >= 5)
			{
				num2 = 2;
			}
			if (num >= 7)
			{
				num2 = 3;
			}
			if (num2 > Hints[level - 1])
			{
				Hints[level - 1] = num2;
			}
			Save();
		}
	}

	/// <summary>Самопроверка таблиц каталога: уникальность рецептов, корректность идентификаторов, отсутствие дублей.</summary>
	/// <param name="error">Описание первой найденной проблемы; при успехе - пустая строка.</param>
	/// <returns>true, если данные согласованы.</returns>
	/// <remarks>Вызывать из редактора или тестов до релиза.</remarks>
	public static bool SelfCheck(out string error)
	{
		HashSet<string> hashSet = new HashSet<string>();
		for (int i = 0; i < Recipes.Length; i++)
		{
			int[] array = Recipes[i];
			if (array.Length != 3)
			{
				error = "рецепт " + (i + 1) + " не из трёх ингредиентов";
				return false;
			}
			string item = JoinIds(array);
			if (!hashSet.Add(item))
			{
				error = "повтор набора у зелья " + (i + 1);
				return false;
			}
			if (Match(array) != i + 1)
			{
				error = "набор зелья " + (i + 1) + " не находится";
				return false;
			}
			int[] array2 = (int[])array.Clone();
			Array.Reverse(array2);
			if (Match(array2) != i + 1)
			{
				error = "порядок ломает зелье " + (i + 1);
				return false;
			}
		}
		if (Match(new int[3] { 1, 2, 3 }) != 0)
		{
			error = "чужой набор принят за зелье";
			return false;
		}
		for (int j = 0; j < 3; j++)
		{
			if (Recipes[j].Length != 3)
			{
				error = "урок " + (j + 1) + " не из трёх ингредиентов";
				return false;
			}
		}
		if (UnstableName(new int[3] { 3, 1, 2 }) != UnstableName(new int[3] { 2, 3, 1 }))
		{
			error = "нестабильное зелье зависит от порядка";
			return false;
		}
		error = null;
		return true;
	}

	private static bool Same(int[] sorted, int[] recipe)
	{
		if (sorted.Length != recipe.Length)
		{
			return false;
		}
		for (int i = 0; i < sorted.Length; i++)
		{
			if (sorted[i] != recipe[i])
			{
				return false;
			}
		}
		return true;
	}

	private static string JoinIds(int[] ids)
	{
		int[] array = (int[])ids.Clone();
		Array.Sort(array);
		return Join(array);
	}

	private static string Join(int[] values)
	{
		string[] array = new string[values.Length];
		for (int i = 0; i < values.Length; i++)
		{
			array[i] = values[i].ToString();
		}
		return string.Join(",", array);
	}

	private static void Parse(string raw, int[] into)
	{
		for (int i = 0; i < into.Length; i++)
		{
			into[i] = 0;
		}
		if (!string.IsNullOrEmpty(raw))
		{
			string[] array = raw.Split(',');
			for (int j = 0; j < into.Length && j < array.Length; j++)
			{
				int.TryParse(array[j], out into[j]);
			}
		}
	}
}
