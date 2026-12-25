using Emblem = AcademyUi.Emblem;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using UnityEngine.Video;

// Экраны выбора испытаний, настроек, коллекции, справки и паузы.
public sealed partial class AcademyShell
{
    private void BuildCourts()
    {
        var holder = root.Q<VisualElement>("court-cards");
        if (holder == null) return;
        holder.Clear();
        Action[] open = { () => Show("alchemy"), () => Show("arena"), () => Show("agility") };
        for (int i = 0; i < 3; i++)
        {
            var card = new VisualElement();
            card.AddToClassList("mode-card");
            card.AddToClassList(CourtClass[i]);
            var art = new VisualElement();
            art.AddToClassList("mode-art");
            art.pickingMode = PickingMode.Ignore;
            var painting = new VisualElement { pickingMode = PickingMode.Ignore };
            painting.AddToClassList("trial-illustration");
            painting.style.backgroundImage = new StyleBackground(
                AcademyUi.Illustration("academy_covers", 512 * i + 5, i == 2 ? 144 : 227, 502, 536));
            art.Add(painting);
            var mist = new VisualElement { pickingMode = PickingMode.Ignore };
            mist.AddToClassList("art-mist");
            art.Add(mist);
            card.Add(art);
            card.Add(Word(ModeTitle(i), "mode-name"));
            card.Add(Word(i == 0 ? "Ловите ноты в такт музыке и сварите волшебное зелье."
                : i == 1 ? "Выберите стихию и сразитесь с наставником."
                : "Прыгайте по парящим островам и собирайте кристаллы.", "mode-text"));
            TextButton(card, CourtCaption[i], open[i]);
            holder.Add(card);
        }
    }

    private Action refreshRecipe;

    private void BuildAlchemyBook()
    {
        var well = BuildScreen("alchemy", "recipe-stack", "Выберите зелье", null);
        var tracks = Tracks();
        var difficulties = Difficulties();
        var shelf = Row(well);
        shelf.AddToClassList("potion-grid");
        var detail = Word("", "potion-summary");
        well.Add(detail);
        var levels = Row(well);
        levels.AddToClassList("difficulty-row");
        var tiles = new List<Button>();
        int selected = -1;

        void SelectRecipe(int index)
        {
            if (selected >= 0) tiles[selected].RemoveFromClassList("chosen");
            selected = index;
            tiles[index].AddToClassList("chosen");
            var track = tracks[index];
            var parts = track.Title.Split('·');
            var best = BestRecord(track);
            detail.text = parts[0].Trim();
            if (best.Score > 0)
                detail.text += "    ·    Лучшая точность " + Mathf.FloorToInt(best.Accuracy * 100f + 0.0001f) + "%";

            levels.Clear();
            levels.Add(Word("Сложность", "difficulty-title"));
            for (int d = 0; d < difficulties.Length; d++)
            {
                if (!track.TryGetChart(difficulties[d].Index, out _, out _)) continue;
                int variant = index * difficulties.Length + d;
                var difficulty = difficulties[d];
                var level = TextButton(levels, difficulty.DisplayName,
                    () => ShowRecipe(variant, track.Title, difficulty), levels.childCount == 1 ? "shell-button-primary" : "");
                level.iconImage = Background.FromSprite(AcademyUi.Icon(Emblem.Play));
            }
            if (levels.childCount == 1) levels.Add(Word("Нет доступных уровней", "potion-summary"));
        }

        for (int t = 0; t < tracks.Count; t++)
        {
            int index = t;
            var track = tracks[t];
            var tile = new Button { text = track.Title.Split('·')[0].Trim(), name = "potion-choice-" + t };
            tile.AddToClassList("potion-choice");
            tile.iconImage = Background.FromSprite(AcademyUi.Sprite("potion_" + SlotOf(track)));
            var flask = tile.Q<VisualElement>(className: Button.imageUSSClassName);
            if (flask != null)
            {
                flask.AddToClassList("flask");
                flask.pickingMode = PickingMode.Ignore;
            }
            tile.clicked += () => { Click(); SelectRecipe(index); };
            Hover(tile);
            tiles.Add(tile);
            shelf.Add(tile);
        }
        refreshRecipe = () => { if (tiles.Count > 0) SelectRecipe(Math.Max(0, selected)); };
        var row = Row(well);
        TextButton(row, "Назад", () => Show("court"));
        TextButton(row, "Хранилище зелий", () => Show("vault"));
        TextButton(row, "Как играть", () => OpenHandbook(1, "alchemy", true));
    }

    public int ArenaElement { get; private set; }

    private void BuildArenaOptions()
    {
        var well = BuildScreen("arena", "wide-stack", "Дуэль с наставником", null);
        var elements = Row(well);
        var options = new Button[3];
        string[] names = { "Огонь", "Лёд", "Молния" };
        void SelectElement(int index)
        {
            ArenaElement = index;
            for (int j = 0; j < options.Length; j++)
                options[j].EnableInClassList("selected-element", j == index);
        }
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            var option = new Button { name = "element-" + index, text = names[index] };
            option.AddToClassList("element-choice");
            option.iconImage = Background.FromSprite(AcademyUi.Sprite(MagicArena.ElementArt(i) + "_1"));
            option.clicked += () => { Click(); SelectElement(index); };
            Hover(option);
            elements.Add(option);
            options[i] = option;
        }
        SelectElement(ArenaElement);
        var choices = Row(well);
        choices.AddToClassList("opponents");
        for (int i = 0; i < 3; i++)
        {
            int duel = i;
            var card = new Button { name = "mentor-" + i };
            card.AddToClassList("opponent");
            var art = new VisualElement { pickingMode = PickingMode.Ignore };
            art.AddToClassList("duel-art");
            art.style.backgroundImage = new StyleBackground(
                AcademyUi.Illustration("academy_worlds", 1, 419, 1252, 369));
            art.Add(Fighter(i == 0 ? "foe_idle" : i == 1 ? "foe_guard_3" : "foe_atk_5"));
            card.Add(art);
            var title = Word(MagicArena.Rank(i), "duel-name");
            title.pickingMode = PickingMode.Ignore;
            card.Add(title);
            var hint = Word(i == 0 ? "Медленные атаки" : i == 1 ? "Блоки и рывки" : "Меткие атаки", "duel-hint");
            hint.pickingMode = PickingMode.Ignore;
            card.Add(hint);
            card.clicked += () => { Click(); OnStart?.Invoke(1, duel); };
            Hover(card);
            choices.Add(card);
        }
        ModeLinks(well, 2, "arena");
    }

    private static VisualElement Fighter(string key)
    {
        var figure = new VisualElement { pickingMode = PickingMode.Ignore };
        figure.AddToClassList("duel-figure");
        figure.style.backgroundImage = new StyleBackground(AcademyUi.Sprite(key));
        return figure;
    }

    private void ModeLinks(VisualElement well, int section, string pageKey)
    {
        var foot = Row(well);
        TextButton(foot, "Назад", () => Show("court"));
        TextButton(foot, "Как играть", () => OpenHandbook(section, pageKey, true));
    }

    private void BuildAgilityTrack()
    {
        var well = BuildScreen("agility", "wide-stack", "Выберите курс", null);
        var grid = new VisualElement { pickingMode = PickingMode.Ignore };
        grid.AddToClassList("level-grid");
        for (int i = 0; i < 10; i++)
        {
            int course = i;
            Chip(grid, (course + 1) + ". " + AgilityRun.CourseName(course),
                () => OnStart?.Invoke(2, course));
        }
        well.Add(grid);
        ModeLinks(well, 3, "agility");
    }

    private void BuildSettingsScreen()
    {
        var body = root.Q<ScrollView>("settings-body");
        if (body == null) return;
        body.Clear();
        body.Add(Section("Звук"));
        body.Add(SliderRow("Музыка", 0f, 100f, input.MusicVolume * 100f, value =>
        {
            input.SetVolume(value / 100f);
            return Mathf.RoundToInt(value) + "%";
        }));
        body.Add(SliderRow("Эффекты", 0f, 100f, input.SfxVolume * 100f, value =>
        {
            input.SetSfxVolume(value / 100f);
            return Mathf.RoundToInt(value) + "%";
        }));
        var audio = Row(body);
        TextButton(audio, input.Muted ? "Звук выключен" : "Звук включён", () =>
        {
            input.SetMuted(!input.Muted);
            BuildSettingsScreen();
        });
        TextButton(audio, "Проверить эффект", () =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("crystal");
        });
        body.Add(Section("Ритм"));
        body.Add(SliderRow("Сдвиг ритма", -200f, 200f, input.TimingOffset * 1000f, value =>
        {
            input.SetTimingOffset(value / 1000f);
            return Mathf.RoundToInt(value) + " мс";
        }));
        body.Add(Note("Положительный сдвиг учитывает поздние нажатия, отрицательный — ранние. Значение применяется к окнам оценки сразу."));
        body.Add(Section("Касание"));
        var touchRow = Row(body);
        TextButton(touchRow, "Экранные кнопки: " + AetherTouch.ModeCaption, () =>
        {
            AetherTouch.SetMode(AetherTouch.Mode == -1 ? 0 : AetherTouch.Mode == 0 ? 1 : -1);
            ApplyTouchProfile();
            BuildSettingsScreen();
        });
        body.Add(Note("Авто показывает экранные кнопки на телефоне и планшете. Включены — всегда, выключены — только клавиатура, мышь и геймпад."));
        body.Add(Section("Клавиши"));
        input.CancelRebind();
        bool canRebind = input.RebindAvailable;
        if (canRebind)
        {
            body.Add(Note("Нажмите кнопку, затем новую клавишу. Esc отменяет. Мышь и геймпад остаются доступны."));
            var keys = new VisualElement();
            keys.AddToClassList("parchment-row");
            keys.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < RebindActions.Length; i++)
            {
                string action = RebindActions[i];
                string caption = RebindCaptions[i];
                var chip = new Button();
                chip.AddToClassList("chip");
                chip.text = caption + " — " + input.Binding(action);
                chip.clicked += () =>
                {
                    if (input.Rebinding || !input.RebindAvailable) return;
                    Click();
                    chip.text = "Нажмите клавишу · Esc — отмена";
                    input.Rebind(action, () => chip.text = caption + " — " + input.Binding(action));
                };
                Decorate(chip, Emblem.Keys);
                Hover(chip);
                keys.Add(chip);
            }
            body.Add(keys);
        }
        else body.Add(Note("Пока включены экранные кнопки, переназначение клавиш скрыто: процедура ждёт физическую клавиатуру. Выключите кнопки, чтобы менять клавиши."));
        var foot = Row(body);
        if (canRebind) TextButton(foot, "Сбросить клавиши", () =>
        {
            input.ResetBindings();
            BuildSettingsScreen();
        });
        TextButton(foot, "Справочник", () => OpenHandbook(4, "settings"));
    }

    private void BuildVault()
    {
        var screen = new VisualElement();
        screen.name = "vault-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("vault-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var column = new VisualElement();
        column.AddToClassList("vault-column");
        Heading(column, "Хранилище зелий", "Всё, что уже сварено в Алхимической книге.");
        vaultCount = new Label();
        vaultCount.AddToClassList("subtitle");
        column.Add(vaultCount);
        vaultShelf = new VisualElement();
        vaultShelf.AddToClassList("vault-shelf");
        vaultShelf.pickingMode = PickingMode.Ignore;
        var shelf = AcademyUi.Sprite("potion_shelf");
        if (shelf != null) vaultShelf.style.backgroundImage = new StyleBackground(shelf);
        vaultCells.Clear();
        var tracks = Tracks();
        for (int i = 0; i < tracks.Count; i++)
        {
            RhythmTrack track = tracks[i];
            int slot = SlotOf(track);
            var cell = new Button();
            cell.AddToClassList("vault-slot");
            cell.AddToClassList(i < 5 ? "vault-slot-top" : "vault-slot-bot");
            cell.AddToClassList("vault-col-" + (i % 5));
            var art = new VisualElement();
            art.name = "art";
            art.AddToClassList("vault-slot-art");
            art.pickingMode = PickingMode.Ignore;
            cell.Add(art);
            cell.clicked += () => { Click(); SelectVault(slot, track); };
            Hover(cell);
            vaultCells.Add(cell);
            vaultShelf.Add(cell);
        }
        column.Add(vaultShelf);
        var detail = new VisualElement();
        detail.AddToClassList("vault-detail");
        vaultDetailArt = new VisualElement();
        vaultDetailArt.AddToClassList("vault-detail-art");
        vaultDetailArt.pickingMode = PickingMode.Ignore;
        vaultDetailTitle = new Label("Выберите зелье");
        vaultDetailTitle.AddToClassList("subtitle");
        vaultDetailBody = new Label();
        vaultDetailBody.AddToClassList("reward-lore");
        detail.Add(vaultDetailArt);
        detail.Add(vaultDetailTitle);
        detail.Add(vaultDetailBody);
        column.Add(detail);
        TextButton(column, "Назад", () => Show("alchemy"));
        screen.Add(column);
        screen.RegisterCallback<GeometryChangedEvent>(_ => FitVaultShelf());
        root.Add(screen);
        screens["vault"] = screen;
    }

    private void BuildHandbook()
    {
        var screen = new VisualElement();
        screen.name = "handbook-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("handbook-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var column = new VisualElement();
        column.AddToClassList("handbook-column");
        handbookTitle = new Label("Справочник");
        handbookTitle.AddToClassList("handbook-title");
        var tabs = new VisualElement();
        tabs.AddToClassList("handbook-tabs");
        handbookTabsRow = tabs;
        handbookTabs = new Button[Handbook.Titles.Length];
        for (int i = 0; i < Handbook.Titles.Length; i++)
        {
            int section = i;
            var tab = new Button { text = Handbook.Titles[i] };
            tab.AddToClassList("handbook-tab");
            tab.clicked += () =>
            {
                Click();
                ShowHandbookPage(section);
            };
            Decorate(tab, ActionIcon(tab));
            Hover(tab);
            handbookTabs[i] = tab;
            tabs.Add(tab);
        }
        handbookScroll = new ScrollView(ScrollViewMode.Vertical);
        handbookScroll.AddToClassList("handbook-scroll");
        handbookScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        handbookScroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
        handbookScroll.contentContainer.style.width = Length.Percent(100f);
        handbookScroll.contentContainer.style.minWidth = 0f;
        handbookScroll.contentContainer.style.alignItems = Align.Stretch;
        column.Add(handbookTitle);
        column.Add(tabs);
        column.Add(handbookScroll);
        TextButton(column, "Закрыть", () => Show(handbookReturn));
        screen.Add(column);
        root.Add(screen);
        screens["handbook"] = screen;
    }

    private void BuildPause()
    {
        var screen = new VisualElement();
        screen.name = "pause-root";
        screen.AddToClassList("screen");
        screen.AddToClassList("veil-screen");
        screen.pickingMode = PickingMode.Position;
        screen.style.display = DisplayStyle.None;
        var well = Card(screen, "pause-stack");
        Heading(well, "Пауза", "Испытание остановлено, музыка ждёт.");
        TextButton(well, "Продолжить", () => OnResume?.Invoke(), "shell-button-primary");
        TextButton(well, "Начать заново", () => OnRetry?.Invoke());
        TextButton(well, "Главное меню", () => OnMain?.Invoke());
        root.Add(screen);
        screens["pause"] = screen;
    }
}
