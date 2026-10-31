# Интеграция

Игру можно оставить отдельным адресом или вложить в чужое приложение. Игровой код не импортирует эмулятор нигде, кроме одной функции.

## Контракт отсчёта

Каждый вызов `read()` возвращает объект или `null`, если пакета нет.

| Поле | Тип | Смысл |
| --- | --- | --- |
| `tDeviceMs` | number | Монотонные миллисекунды источника. Не `Date.now()` и не часы телефона. |
| `ch1` | number 0..1 | Амплитуда сгибателей |
| `ch2` | number 0..1 | Амплитуда разгибателей |

Лишние поля игнорируются. Нечисла и значения вне диапазона приводятся к 0..1. Отсчёт без конечного `tDeviceMs` отбрасывается.

Пример:

```json
{ "tDeviceMs": 18420, "ch1": 0.42, "ch2": 0.03 }
```

## Замена драйвера одной строкой

Файл `web/js/emg/driver.js`:

```javascript
import { EmgEmulator } from "./emulator.js";

export function createEmgSource(options = {}) {
  if (options.source) return options.source;
  return new EmgEmulator();
}
```

Класс протеза обязан иметь `read()`. Дальше достаточно заменить последнюю строку:

```javascript
return new ProsthesisDriver();
```

`ProsthesisDriver` может открывать Bluetooth, USB или сокет. В игру он отдаёт уже нормализованные 0..1. Порог, мёртвая зона и сглаживание остаются в `createProcessor`, их крутит экран настроек.

Если `read()` вернул `null` дольше 200 мс, тракт гасит команду и не оставляет застывший хват.

## Встраивание через WebView

Страница слушает сообщения:

```javascript
window.addEventListener("message", (event) => {
  const data = event.data;
  if (!data || data.type !== "spellhand-emg") return;
  window.__spellhand.setChannels(data.sample.ch1, data.sample.ch2);
});
```

`setChannels` включён в сборке для отладки и для такого моста. Последнее сообщение остаётся входом, пока не придёт следующее, поэтому хост должен слать и покой, а не только всплески. Для продакшена предпочтительнее свой источник в `createEmgSource`, чтобы сырые отсчёты несли `tDeviceMs`.

Android, внутри уже открытого WebView:

```kotlin
val payload = """{"type":"spellhand-emg","sample":{"ch1":$flex,"ch2":$extend}}"""
webView.evaluateJavascript("window.__spellhand.setChannels($flex, $extend)", null)
```

iOS:

```swift
let script = "window.__spellhand.setChannels(\(flex), \(extend))"
webView.evaluateJavaScript(script, completionHandler: nil)
```

Страницу грузить с `server/serve.py` или из локальной копии каталога `web/`. Модули — обычный ES modules, сборщик не нужен.

Внешний источник можно передать и без правки драйвера, если открыть игру своим кодом:

```javascript
import { mountGame } from "./js/app.js";
import { createEmgSource } from "./js/emg/driver.js";

const source = createEmgSource({ source: myDriver });
```

Сейчас `mountGame` сам создаёт источник. Точка расширения — аргумент `options.source` в `createEmgSource`. Хост, которому нужен полный контроль, подменяет `driver.js`, как в примере выше.

## Что делает тракт

Порядок фиксирован.

1. Вычесть индивидуальный ноль, снятый в покое.
2. Разделить на удобную силу этой мышцы (калибровка урока).
3. Обнулить мёртвую зону.
4. Ограничить скачок за миллисекунду.
5. Сгладить экспонентой с постоянной времени `smoothTauMs`.
6. Включить канал по порогу, выключить по порогу × гистерезис.
7. Новую команду защёлкивать только если она держится `holdMs`. Отпускание ждёт `releaseMs`.
8. Если к концу окна подтверждения высоки оба канала, команда сразу «связка», без вспышки одиночного канала.

Параметры по умолчанию: порог 0.32, подтверждение 45 мс, отпускание 70 мс, мёртвая зона 0.06, сглаживание 28 мс, скачок 0.03 за миллисекунду, гистерезис 0.72.

## Книга и отзывы

Если игра открыта с этого сервера, после двора она шлёт:

```http
POST /api/result
{"id":"uuid","name":"Искра-1000","rating":1015,"isolation":1,"medianRt":133}
```

Ответы о нагрузке:

```http
POST /api/feedback
{"id":"uuid","items":[{"level":1,"load":"ok","passed":true}]}
```

`load` — только `hard`, `ok` или `easy`. Имя чистится от разметки. Без сервера игра всё равно пишет то же в `localStorage` и показывает журнал в настройках.

`GET /api/health` отвечает `{ "ok": true, "stream": "emg-2ch" }`.
