# Aetheria — карта кода для защиты

Откройте Assets/Scenes/Main.unity в Unity 6000.6.2f1. Код режимов расположен в Assets/Scripts, автоматические проверки в Assets/Tests, инструменты сборки в Assets/Editor.

## Как проследить одну попытку

1. Core/TrailGame.cs создаёт меню, подключает ввод и звук. Выбор в меню вызывает StartTrial с номером режима и вариантом.
2. Core/AcademyTrial.cs определяет общий тип испытания. Для каждого режима свой Begin, а у всех трёх один Finish. Вызов ActiveTrial.Begin(variant) демонстрирует полиморфизм.
3. После Finish обработчик Completed передаёт результат методу AcademyShell.NotifyTrialResult. Повтор вызывает StartTrial с прежними параметрами.

## Где искать правила

| Папка | С чего начать | Пример вопроса |
| --- | --- | --- |
| Alchemy | AlchemyRhythm.Update → MarkMissedNotes → ReadLane → Press / Release → Judge | Почему у длинной ноты две оценки? |
| Alchemy | RhythmDifficulty.Grade, AlchemyRhythm.CompleteSong | Как ошибка во времени превращается в итоговую букву? |
| Alchemy | AlchemyLab.Load, Has, Collect | Как сохраняется коллекция между запусками? |
| Arena | MagicArena.Update, ApplyControls, TickShots, ResolveHit | Почему щит иногда отражает снаряд, а иногда теряет энергию? |
| Arena | MagicArenaAI.cs — ReadAi и FindIncomingShot (методы класса MagicArena) | Как наставник отличает опасный снаряд от пролетающего мимо? |
| Agility | AgilityTrial.Update → AgilityRun.Tick → Step | Как команда игрока меняет скорость и положение? |
| Agility | AgilityRun.TryJump, TryLand, TouchPlatform | Почему можно нажать прыжок чуть раньше посадки? |
| Input | AetherInput, AetherTouch | Чем новое нажатие отличается от удержания? |
| UI | AcademyShell, AcademyShellScreens, AcademyShellWidgets | Где создаются экраны, общие кнопки и обработчики? |
| Audio | AetheriaAudio, MusicLibrary | Откуда берутся музыка и звуковые эффекты? |

## Как устроено оформление

Ключевое слово partial позволяет разложить один класс по нескольким файлам. К арене подключается один MagicArena. Файл MagicArenaAI.cs отвечает за решения наставника, MagicArenaView.cs за эффекты и отображение, MagicArena.cs за ход раунда. Аналогично устроен AcademyShell. Для дополнительных частей класса не нужно создавать объекты в сцене.

Разметка экранов находится в Assets/Resources/UI/*.uxml, стили — в GameShell.uss. AcademyCourtyard отвечает за анимацию двора. AlchemyLane строит дорожки. AgilityRun.Layout размещает платформы и предметы.

## Где хранятся данные

Карты нот лежат в Assets/Resources/Rhythm/Tracks, допуски по времени — в Assets/Resources/Rhythm/Difficulties. Старые сохранения коллекции используют ключи tt_potion_bits и tt_potion_open. Номер ячейки начинается с единицы. Вторая ячейка соответствует второму биту числа. Например, значение 5 в двоичной записи 0101 означает, что собраны первая и третья ячейки.

При чтении сначала проследите одну команду до результата. Например, нажатие прыжка сохраняется на 0,16 секунды, TryJump задаёт скорость вверх, Step уменьшает её за счёт гравитации, затем TryLand ищет площадку под ногами. Сравните с аренной атакой, где решение человека и решение наставника поступают в один ApplyControls.
