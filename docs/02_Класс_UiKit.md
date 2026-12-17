# Класс `UiKit`

**Файл:** `Assets/Scripts/UiKit.cs` (617 строк), объявление — `UiKit.cs:8`:

```csharp
public static class UiKit
```

**Назначение.** Процедурная фабрика интерфейса: весь UGUI в проекте строится кодом, без префабов и без ассетов интерфейса. `UiKit` отвечает за три вещи — (1) единая палитра и шрифт с кириллицей, (2) генерация спрайтов в рантайме (панель, круг, сердце, глифы кнопок), (3) создание готовых элементов (подпись, кнопка, индикатор канала, ползунок, круглая иконка) с правильными якорями и `LayoutElement`, чтобы элемент сразу жил в `VerticalLayoutGroup`.

**Где используется** (5 файлов, то есть три разные подсистемы):

| Файл | Что строит через `UiKit` |
| --- | --- |
| `TrailGame.cs` | HUD, страницы меню/карты/настроек/помощи, индикаторы каналов, круглые иконки (`UiKit.RoundIcon(safe, UiKit.MoreGlyph, ToggleLabTools, 108f)` — `TrailGame.cs:1057`) |
| `AlchemyCampaign.cs` | карта уровней и панель варки: `UiKit.Label` (`:484`, `:509`, `:513`), `UiKit.Button` (`:488`, `:498`, `:504`, `:518`, `:524–526`) |
| `AlchemyBook.cs` | книга рецептов, кнопки-зоны страниц |
| `AlchemyShelf.cs` | полка собранных зелий |
| `DialogueReel.cs` | диалоговое окно, портрет, реквизит |

Класс статический, состояния почти не имеет: кэшируются только `fontAsset`, `panel`, `circle`, `heart` и спрайты глифов (`UiKit.cs:32–38`). Потокобезопасность не требуется — вызывать только из главного потока Unity.

---

## Публичные поля и свойства

### Палитра (`UiKit.cs:10–30`)

| Поле | Значение | Где применяется |
| --- | --- | --- |
| `Ink` | `(0.11, 0.07, 0.05, 0.94)` | тёмная основа панелей |
| `Cream` | `(0.97, 0.92, 0.84, 1)` | основной цвет текста и глифов |
| `Gold` | `(0.89, 0.58, 0.24, 1)` | акценты, заполнение ползунков |
| `Blue`, `Green`, `Violet` | — | подсветка состояний и каналов |
| `Soil` | `(0.29, 0.17, 0.12, 1)` | фон «земли» в ловкости |
| `Rim` / `Well` | `(0.839, 0.651, 0.302, 0.7)` / `(0.286, 0.2, 0.149, 0.96)` | ободок и «колодец» круглых иконок |
| `PlateEdge` / `PlateInk` | `(0.84, 0.65, 0.3, 0.95)` / `(0.15, 0.08, 0.05, 0.94)` | рамка и внутренность пластин |

### `FontAsset` — `TMP_FontAsset` (`UiKit.cs:42`)

Ленивая генерация TMP-шрифта из `Resources/Fonts/UiCyrillic` (атлас 2048×2048, `SDFAA`, sampling 42, padding 5) с добавлением полного набора кириллицы, латиницы, цифр и знаков (`Glyphs`, `UiKit.cs:40`).

- **Возвращает:** готовый `TMP_FontAsset` или `null`.
- **Ошибки:** если нет ни `Fonts/UiCyrillic`, ни шейдера `TextMeshPro/Mobile/Distance Field`, пишется `Debug.LogError("Trail UI font failed: …")` и возвращается `null` — весь текст в интерфейсе пропадёт. Это единственная «аварийная» точка класса.
- **Условие:** первый вызов дорогой (создание атласа), дальше результат кэшируется. Поэтому `Label` всегда берёт шрифт через это свойство, а не напрямую.

### Спрайты

| Свойство | Строка | Что генерирует |
| --- | --- | --- |
| `Panel` | `:84` | белая текстура 4×4 со скруглёнными углами — фон панелей и кнопок |
| `Circle` | `:106` | круг с антиалиасингом — основа иконок и сердец |
| `Heart` | `:134` | сердце для индикатора здоровья (бой) |
| `PauseGlyph`, `PlayGlyph`, `SlidersGlyph`, `BackGlyph`, `HelpGlyph`, `MoreGlyph` | `:474–495` | пиктограммы кнопок, рисуются попиксельно (`DrawBars`, `DrawPlay`, `DrawSliders`, `DrawBack`, `DrawHelp`, `DrawDots`, `Draw`, `Stamp`) |

Все спрайты кэшируются; `null` не возвращают.

---

## Публичные методы

### `Stretch(Transform parent, string name) → RectTransform` · `UiKit.cs:163`

Создаёт пустой `GameObject` с `RectTransform` и растягивает его на весь родитель (`anchorMin=0`, `anchorMax=1`, `offsetMin/Max=0`).

- **Параметры:** `parent` — родитель (обычно `safe` — safe-area канваса), `name` — имя объекта в иерархии.
- **Условия:** `parent` не должен быть `null` — будет `NullReferenceException` внутри `SetParent`.
- **Когда использовать:** первый вызов при построении любой страницы — контейнер, в который потом кладутся элементы.

### `Stretch(RectTransform rt) → void` · `UiKit.cs:353`

Перегрузка: растягивает уже существующий `RectTransform`. Используется для подгонки готовых элементов (`UiKit.cs:273`, `:277`, `:387`).

### `Image(Transform parent, string name, Color color, bool raycast = false) → Image` · `UiKit.cs:175`

Создаёт `Image` со спрайтом `Panel`, типом `Simple` и заданным цветом.

- **`raycast`:** `true` только если по картинке нужно кликать (подложка кнопки). По умолчанию `false` — элемент не перехватывает ввод, это важно: лишний `raycastTarget` ломает прокрутку и нажатия соседних кнопок.
- **Возвращает:** компонент `Image`, у которого уже настроен `rectTransform` (без якорей — их задаёт вызывающий).

### `Label(Transform parent, string value, int size, TextAnchor align, Color color, bool singleLine = false) → TMP_Text` · `UiKit.cs:187`

Главный текстовый элемент.

- **Параметры:** `value` — текст (`null` заменяется на `""`), `size` — размер шрифта в «условных» единицах: фактический `fontSize = max(22, round(size * 1.4))` (`UiKit.cs:198`), то есть 18 → 25, 26 → 36; `align` — `TextAnchor`, переводится в `TextAlignmentOptions` через `ToAlign` (`:226`); `singleLine` — `true`: `NoWrap` + `Overflow`, `false`: перенос + `Truncate`.
- **Что делает дополнительно:** ставит `FontAsset` и его материал, выключает `richText` и автосайзинг, растягивает `rectTransform` на родителя, добавляет `LayoutElement` (`minHeight = preferredHeight = fontSize * 1.35`, `flexibleWidth = 1`) и компонент `TextBlock` для подгонки многострочного текста.
- **Важно:** высота задаётся через `LayoutElement`, поэтому в `VerticalLayoutGroup` подпись занимает ровно строку. Если текст длинный, высоту нужно править вручную — так сделано в `AlchemyCampaign.PaintBrew()` (`AlchemyCampaign.cs:398–404`), где `noteLine` поднимается до 36 px только при непустой подсказке.

### `Button(Transform parent, string label, UnityAction onClick, int fontSize = 26, float height = 72f) → Button` · `UiKit.cs:242`

Кнопка «всё в одном»: подложка `Image` (raycast `true`), компонент `Button`, фирменная `ColorBlock` (`normal 0.28/0.15/0.09`, `highlighted 0.48/0.28/0.16`, `pressed 0.16/0.09/0.06`, `fadeDuration 0.16`), подпись через `Label(..., MiddleCenter, Cream)` с отступами 18/8 px и `LayoutElement` (`minHeight = preferredHeight = height * 1.25`, `flexibleWidth = 1`).

- **Параметры:** `label` одновременно является и текстом, и **имем GameObject** — это используется как идентификатор: `AlchemyCampaign.RefreshMap()` ищет кнопки по имени `"Level " + n` (`AlchemyCampaign.cs:448–452`). Переименование кнопки после создания ломает такой поиск.
- **Возвращает:** `Button` — можно менять `interactable` и перекрашивать `colors` (см. `Tint` в `AlchemyCampaign.cs:537`).

### `VerticalBar(Transform parent, string name, Color fill) → Bar` · `UiKit.cs:267`

Вертикальный индикатор канала: `Slider` (0…255, `wholeNumbers`, `BottomToTop`), фон-пластина `PlateEdge`, «колодец», `Fill`, `Handle` (36 px), метка порога `Threshold` на 30% и `SliderDragRelay` (флаг `Dragging` — используется как ползунок-заменитель датчика в `TrailGame.Update`, `TrailGame.cs:1205–1214`).

- **Возвращает:** `Bar` (`Bar.cs:4`) — обёртка `{ Slider, Mark, Drag }`. Значение задаётся вызывающим через `Bar.Slider.value`, позиция метки порога — через `Bar.Mark.anchorMin/Max`.
- **Размер:** `LayoutElement` `preferredWidth 152`, `minWidth 124`, `preferredHeight 240`, `minHeight 180`, flexible по обеим осям — элемент сам растягивается в layout-группе.

### `HorizontalSlider(Transform parent, float min, float max, float value) → Slider` · `UiKit.cs:329`

Горизонтальный ползунок на базе `DefaultControls.CreateSlider`, целочисленный, перекрашенный в палитру (`Background`, `Fill` = `Gold`, `Handle` = `Cream`), `preferredHeight/minHeight = 88`, ручка 72 px. Применяется в настройках чувствительности каналов.

### `Column(RectTransform rt) → void` · `UiKit.cs:361`

Добавляет `VerticalLayoutGroup` с проектными отступами: `spacing 16`, `padding (20, 20, 16, 16)`, `childAlignment UpperCenter`, контроль ширины и высоты, растягивание только по ширине.

### `DressPlate(Image plate, float inset = 3f) → void` · `UiKit.cs:373`

Превращает произвольный `Image` в «пластину»: спрайт `Panel`, цвет `PlateEdge`, внутрь добавляется (или переиспользуется) дочерний `PlateWell` цвета `PlateInk` с отступом `inset` и `SetAsFirstSibling()`. Идемпотентен — повторный вызов находит существующий `PlateWell` по имени и не плодит объекты. `plate == null` — выход без ошибки.

### `DressCircle(Image plate, float inset = 0.035f) → void` · `UiKit.cs:393` и `DressCircle(Image plate, float inset, Color rim, Color wellColor) → void` · `:398`

То же для круглых элементов: спрайт `Circle`, `preserveAspect`, ободок `rim` (по умолчанию `Rim`) и внутренний `Fill` цвета `wellColor` (по умолчанию `Well`), якоря `inset…1-inset`. Идемпотентен (ищет дочерний `Fill`).

### `EmphasizeCircle(Component target) → void` · `UiKit.cs:417`

Выделяет круглую кнопку золотым ободком: `DressCircle(plate, 0.1f, (0.95, 0.78, 0.4), (0.1, 0.055, 0.03, 0.98))`. Принимает любой `Component` и берёт с него `Image`; если `Image` нет — молча выходит. Пример: кнопка инструментов лаборатории (`TrailGame.cs:1058`).

### `RoundIcon(Transform parent, Sprite glyph, UnityAction onClick, float size = 88f) → Button` · `UiKit.cs:427` и `RoundIcon(..., float size, Color glyphColor) → Button` · `:432`

Круглая кнопка-иконка: `Image` (raycast `true`) → `DressCircle` → фиксированный `sizeDelta` и `LayoutElement` (`min/preferred = size`, `flexible = 0`, то есть **не** растягивается) → `Button` с быстрой подсветкой (`fadeDuration 0.08`) → дочерний `Glyph` в якоре `0.22…0.78`.

- **`glyph == null`:** спрайт не ставится, а дочерний `Glyph` отключается (`art.enabled = false`) — кнопка остаётся пустым кругом, ошибки нет.
- **Возвращает:** `Button`; позицию вызывающий задаёт сам (см. `TrailGame.cs:1059–1064`, где иконка прижимается к правому нижнему углу).

---

## Условия использования и подводные камни

1. **Родитель обязан иметь layout.** Все построители добавляют `LayoutElement` и рассчитывают на `VerticalLayoutGroup`/`HorizontalLayoutGroup` у родителя. Без layout-группы элементы наложатся друг на друга: якорные `offsetMin/Max` у них нулевые.
2. **`size` у `Label` — не пиксели.** Реальный кегль в 1.4 раза больше (`UiKit.cs:198`), минимальный 22. Нельзя передавать `0` в расчёте «скроет текст» — получится 22 px.
3. **Имя = идентификатор.** У `Button` имя GameObject берётся из подписи, у `Image` — из параметра `name`. Код, который ищет элементы по имени (`GetComponentsInChildren` + `name.StartsWith("Level ")` в `AlchemyCampaign.RefreshMap`, `Tint(root, path, color)` в `UiKit.cs:605`), сломается при смене подписи.
4. **Кэш статический и не сбрасывается.** `fontAsset`, `panel`, `circle`, `heart` и глифы живут до выгрузки домена. В Editor при выходе из Play Mode без domain reload спрайты могут остаться «прошлыми» — лечение обычное: `Enter Play Mode Options` с включённым reload, либо перезапуск Editor.
5. **Нет удаления элементов.** `UiKit` только создаёт. Удаление — на стороне вызывающего (`Destroy(gameObject)`), иначе страница обрастает дублями при повторном `Build()`.
6. **`raycast` по умолчанию выключен.** Любая декоративная картинка не мешает вводу; включать нужно только у кликабельных.

## Пример использования в подсистеме «Алхимия»

Панель варки собирается в `AlchemyCampaign.BuildBrew()` (`AlchemyCampaign.cs:507–527`) — пять вызовов `UiKit`, никаких префабов:

```csharp
private void BuildBrew(Transform parent)
{
    // строка рецепта: 18 → фактический кегль 25, прижата к верху, высота задаётся вручную
    potLine = UiKit.Label(parent, "", 18, TextAnchor.UpperLeft, new Color(0.97f, 0.92f, 0.82f, 0.96f));
    LayoutElement recipeLayout = potLine.GetComponent<LayoutElement>();
    recipeLayout.minHeight = 104f;
    recipeLayout.preferredHeight = 104f;

    noteLine = UiKit.Label(parent, "", 18, TextAnchor.UpperLeft, new Color(0.95f, 0.84f, 0.58f, 0.95f));
    noteLine.GetComponent<LayoutElement>().minHeight = 0f;   // пустая подсказка не занимает места

    // 10 кнопок ингредиентов; имя кнопки = название ингредиента
    for (int i = 1; i <= 10; i++)
    {
        int id = i;
        Button chip = UiKit.Button(parent, AlchemyLab.Name(id), () => Choose(id), 18, 40f);
        chips[id - 1] = chip;
    }

    UiKit.Button(parent, "Завершить варку", Finish, 20, 48f);
    UiKit.Button(parent, "Сначала", ClearPot, 20, 44f);
    UiKit.Button(parent, "К уровням", ExitLab, 20, 44f);
}
```

Как это читается: `UiKit.Button` возвращает `Button`, поэтому вызывающий сразу сохраняет ссылку в `chips[]` и позже перекрашивает её через `Tint(chips[j], color)` (`AlchemyCampaign.cs:414`) в зависимости от состояния — ингредиент уже в котле / выбран / свободен. Обработчики (`Choose`, `Finish`, `ClearPot`, `ExitLab`) — обычные методы класса: `UiKit` ничего не знает об алхимии.

**Как другому участнику добавить свой элемент в подсистему:**

```csharp
// 1. контейнер на всю safe-area
RectTransform page = UiKit.Stretch(safe, "My Page");
// 2. колонка с проектными отступами
UiKit.Column(page);
// 3. пластина-фон
Image plate = UiKit.Image(page, "Card", UiKit.Ink);
UiKit.DressPlate(plate, 4f);
// 4. содержимое
UiKit.Label(plate.transform, "Заголовок", 22, TextAnchor.MiddleCenter, UiKit.Gold);
Button ok = UiKit.Button(plate.transform, "Принять", OnAccept, 20, 56f);
// 5. круглая иконка помощи в углу
Button help = UiKit.RoundIcon(page, UiKit.HelpGlyph, OnHelp, 96f);
help.GetComponent<RectTransform>().anchoredPosition = new Vector2(-16f, 16f);
```

Возвращаемые значения — живые компоненты Unity: их можно прятать (`gameObject.SetActive(false)`), перекрашивать, делать неактивными (`button.interactable = false`) и уничтожать. Никакой дополнительной инициализации или `Dispose` не требуется.
