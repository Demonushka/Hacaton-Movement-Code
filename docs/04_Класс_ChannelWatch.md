# Класс `ChannelWatch` (и обёртка `GestureSense`)

**Файл:** `Assets/Scripts/ChannelWatch.cs` (148 строк), объявление — `ChannelWatch.cs:3`:

```csharp
public sealed class ChannelWatch
```

Связка-обёртка: `Assets/Scripts/GestureSense.cs` (30 строк), `GestureSense.cs:3`:

```csharp
public sealed class GestureSense
{
    public readonly ChannelWatch A = new ChannelWatch();
    public readonly ChannelWatch B = new ChannelWatch();
}
```

**Назначение.** Превратить «сырое» число канала (0…1) в дискретный жест `GestureKind`. Это общий слой ввода: он ничего не знает ни про режимы, ни про биты, ни про алхимию, поэтому его можно переиспользовать в любой новой подсистеме. `ChannelWatch` ведёт **один** канал, `GestureSense` — пару каналов A/B и общий признак покоя.

**Место в конвейере ввода:**

```
EmgRig.Tick → rig.A / rig.B (0..1) → ChannelAccess.Tick → access.A / access.B (калиброванные)
                                   → GestureSense.Tick(a, b, dt) → ChannelWatch.Tick → GestureKind
```

**Где используется:** экземпляр `GestureSense sense` создан в `TrailGame.cs:364` и тикается в `Update()` (`TrailGame.cs:1278`); жесты читаются в `TickCue` (`TrailGame.cs:1844–1845` — `sense.B.Consume()` / `sense.A.Consume()`), в полосах удержания через `sense.A.InBand` (`:1686`) и в алхимии-битах через `AlchemyValue(step)` (`:1528–1531` — `step.ChannelB ? sense.B.Value : sense.A.Value`). Признак покоя `sense.Resting` открывает «ворота» бита (`:1788`).

---

## Публичные члены `ChannelWatch`

| Член | Строка | Тип | Назначение |
| --- | --- | --- | --- |
| `Value` | `:5` | `float` | последнее значение канала (0…1), после `Clamp01` |
| `Delta` | `:7` | `float` | приращение за кадр: `value - предыдущее Value`. Используется для детектора «резкого подъёма» |
| `Ready` | `:9` | `GestureKind` | распознанный жест, ждёт потребителя. Сбрасывается в `None` методом `Consume()` |
| `InBand` | `:25` | `bool` (get) | `0.4 ≤ Value ≤ 0.6` — игрок держит полосу удержания |
| `AtRest` | `:37` | `bool` (get) | `Value < 0.22` — канал в покое |

### `void Tick(float value, float dt)` · `ChannelWatch.cs:39`

Единственный метод обновления. Вызывать **ровно один раз за кадр** на канал.

- **Параметры:** `value` — калиброванное значение канала (внутри clamp-ится к 0…1), `dt` — дельта времени в секундах (в ядре — `min(unscaledDeltaTime, 0.05)`, `TrailGame.cs:1203`).
- **Изменение состояния:** обновляет `Value`, `Delta`, внутреннюю машину (`armed`, `armedFor`, `peak`, `strongDwell`, `settle`, `sawPin`) и может записать `Ready`.
- **Пороги и правила** (важно для настройки и для новых режимов):

| Ситуация | Условие | Результат |
| --- | --- | --- |
| Залипание | `value ≥ 0.9` | `Ready = Pinned`, `settle = true` — распознавание приостановлено до возврата ниже 0.22 |
| Сильный по удержанию | `value ≥ 0.7` непрерывно `strongDwell ≥ 0.3 с` | `Ready = Strong`, `settle = true` |
| Вооружение | `value ≥ 0.35` | старт измерения: `armed = true`, `armedFor = 0`, `peak = value` |
| Отпускание | `value < 0.25` | классификация по `peak` и `armedFor` (см. ниже) |
| Передержка | `armedFor > 0.8 с` при `value ≥ 0.25` | классификация как «долго» |

Классификация при отпускании (`ChannelWatch.cs:103–126`), первый подходящий вариант выигрывает:
1. `sawPin || peak ≥ 0.9` → **`Pinned`**;
2. передержка (`armedFor > 0.8` и не отпускали) → **`TooLong`**;
3. `peak ≥ 0.7 && armedFor ≤ 0.72` → **`Strong`**;
4. `0.35 ≤ peak < 0.7 && armedFor ≤ 0.55` → **`Impulse`**;
5. иначе → **`TooLong`**.

- **Ошибки:** не бросает. Отрицательный `dt` приведёт к «замороженным» длительностям (жест может не засчитаться) — поэтому ядро ограничивает `dt` сверху и не передаёт `0`.
- **Условие вызова:** нельзя тикать дважды за кадр (длительности удвоятся) и нельзя пропускать кадры без `dt` (жест «растянется»).

### `GestureKind Consume()` · `ChannelWatch.cs:131`

Забрать распознанный жест и сбросить `Ready` в `None`.

- **Возврат:** `GestureKind` — `None`, если жеста не было.
- **Семантика:** «прочитал — уничтожил». Если жест нужен двум системам, его надо сохранить у вызывающего: повторный `Consume()` вернёт `None`. Именно так сделано в `TickCue`: сначала забираются жесты обоих каналов (`:1844–1845`), и только потом разбираются.
- **Ошибок нет**, вызов в любой момент безопасен.

### `void Clear()` · `ChannelWatch.cs:138`

Сброс машины распознавания: `Ready = None`, `armed/armedFor/peak/strongDwell = 0`, `Delta = 0`. `Value` сохраняется — это «что сейчас на канале», а не часть жеста.

**Когда обязателен:** после любой паузы или модального окна. Иначе жест, сделанный «в книгу», прилетит в первый бит после закрытия. В ядре для этого есть связка `restHold` → `sense.Tick(...); sense.Clear();` (`TrailGame.cs:1270–1275`) и вызов `sense.Clear()` перед стартом бита (`:1797`, `:1821`).

## Публичные члены `GestureSense`

| Член | Строка | Назначение |
| --- | --- | --- |
| `A`, `B` | `:3`, `:5` | два `ChannelWatch` — каналы «сжатие» и «раскрытие» |
| `Resting` | `:7` | `A.AtRest && B.AtRest` — оба канала в покое; условие старта бита |
| `void Tick(float a, float b, float dt)` | `:19` | тикнуть оба канала |
| `void Clear()` | `:25` | сбросить оба канала |

## `GestureKind` · `GestureKind.cs:1`

```csharp
public enum GestureKind { None, Impulse, Strong, TooLong, Pinned }
```

`None` — жеста нет; `Impulse` — короткое сжатие 35–70%; `Strong` — сильное 70–90%; `TooLong` — передержка; `Pinned` — 90% и выше, в проекте трактуется как провал («Максимум — провал», `TrailGame.cs:1853–1855`).

---

## Как потребители превращают жест в игровое событие

`TrailGame.TickCue(step, dt)` (`TrailGame.cs:1774`) — канонический пример:

```csharp
// канал бита выбирается флагом step.ChannelB, второй канал проверяется на «посторонний» жест
GestureKind main  = (step.ChannelB ? sense.B : sense.A).Consume();
GestureKind other = (step.ChannelB ? sense.A : sense.B).Consume();

if (other == GestureKind.Impulse || other == GestureKind.Strong || other == GestureKind.Pinned)
{
    Miss("Не тот жест");                 // нажали не тот канал — промах
    return;
}

switch (main)
{
    case GestureKind.Pinned:  Miss("Максимум — провал"); break;
    case GestureKind.TooLong: Miss("Слишком долго");     break;
    case GestureKind.Impulse:
    case GestureKind.Strong:
        if ((main == GestureKind.Strong) != step.Strong)
            Miss(step.Strong ? "Слабо для этого знака" : "Слишком сильно");
        else if (step.Block)      { EndShot(); BeginGuard(); Pass("Чисто"); }
        else if (IsFight(mode))   { LaunchOutgoing(); phase = 3; clock = 0f; }
        else                      { Pass("Чисто"); }
        break;
}
```

Три приёма, которые стоит повторять в новых системах:
1. **читать оба канала**, а не только «свой» — иначе одновременное нажатие остаётся незамеченным;
2. **сравнивать тип жеста с ожидаемым** (`step.Strong`), а не только факт нажатия;
3. **не использовать `Ready` напрямую** для событий — только `Consume()`, а `Value`/`InBand`/`AtRest` — для непрерывных состояний (полоса удержания, покой, подъём).

## Пример добавления жеста в новую подсистему

Задача: в режиме ловкости нужно «уклонение» — короткий импульс по каналу B. Достаточно своего `ChannelWatch`, без изменения существующего кода:

```csharp
public sealed class DodgeWatch
{
    private readonly ChannelWatch watch = new ChannelWatch();
    private float cooldown;

    /// <param name="channelB">калиброванное значение канала B из ChannelAccess.B</param>
    /// <returns>true — в этом кадре распознан импульс и кулдаун истёк</returns>
    public bool Tick(float channelB, float dt)
    {
        cooldown = Mathf.Max(0f, cooldown - dt);
        watch.Tick(channelB, dt);                     // один вызов на кадр
        GestureKind kind = watch.Consume();           // забрали — сбросили
        if (kind != GestureKind.Impulse) return false; // Strong/TooLong/Pinned не годятся
        if (cooldown > 0f) return false;
        cooldown = 0.35f;
        return true;
    }

    public void OnPause() => watch.Clear();           // сброс после модального окна
}
```

Вызов из режима — по образцу `AgilityRun.Tick(dt, channel)` (`AgilityRun.cs:215`): значение канала берётся из `ChannelAccess`, а не напрямую из `EmgRig`, чтобы учитывалась калибровка игрока.

## Ограничения и что стоит предусмотреть при расширении

- **Пороги зашиты константами** (0.22 / 0.35 / 0.4–0.6 / 0.7 / 0.9, 0.3 с, 0.55 с, 0.72 с, 0.8 с). Переход на сенсорное управление Aetheria (ПР-3, задачи 2.1–2.2) потребует вынести их в настраиваемый объект (`GestureTuning`) и добавить «окна точности» для ритм-оценки — сам алгоритм `Tick` при этом сохраняется.
- **`Value` не сглаживается** — сглаживание делает `ChannelAccess` (`Smooth`). Если подключить `ChannelWatch` к сырому `EmgRig.A`, пики будут давать ложные `Pinned`.
- **Один жест на канал за раз**: пока `settle == true` (после `Strong`/`Pinned`), новые жесты не распознаются до возврата канала ниже 0.22. Это защита от «дребезга», но она же означает, что быстрые серии жестов на одном канале невозможны — для комбо (ПР-3, задача 6.4) нужен отдельный буфер событий.
- **Нет истории и таймстемпов**: `Delta` — единственный производный признак. Для ритм-оценки («рано/поздно/точно») потребуется сохранять время распознавания жеста.
