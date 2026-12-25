using Emblem = AcademyUi.Emblem;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using UnityEngine.Video;

// Общие элементы меню и обработчики кнопок.
public sealed partial class AcademyShell
{
    private VisualElement BuildScreen(string key, string stackClass, string title, string note)
    {
        if (screens.TryGetValue(key, out var existing) && existing.childCount > 0)
        {
            existing.Clear();
            return Card(existing, stackClass);
        }
        var screen = new VisualElement();
        screen.name = key + "-root";
        screen.AddToClassList("screen");
        screen.pickingMode = PickingMode.Ignore;
        screen.style.display = DisplayStyle.None;
        var well = Card(screen, stackClass);
        Heading(well, title, note);
        root.Add(screen);
        screens[key] = screen;
        return well;
    }

    private VisualElement Card(VisualElement screen, string stackClass)
    {
        var stack = new VisualElement();
        stack.AddToClassList("card-stack");
        stack.AddToClassList(stackClass);
        var shadow = new VisualElement();
        shadow.AddToClassList("card-shadow");
        shadow.pickingMode = PickingMode.Ignore;
        var card = new VisualElement();
        card.AddToClassList("menu-card");
        string[] corners = { "corner-tl", "corner-tr", "corner-bl", "corner-br" };
        foreach (var corner in corners)
        {
            var mark = new VisualElement();
            mark.AddToClassList("corner");
            mark.AddToClassList(corner);
            mark.pickingMode = PickingMode.Ignore;
            card.Add(mark);
        }
        var well = new VisualElement();
        well.AddToClassList("card-well");
        card.Add(well);
        stack.Add(shadow);
        stack.Add(card);
        screen.Add(stack);
        return well;
    }

    private static void Heading(VisualElement parent, string title, string note)
    {
        var kicker = new Label("—  ·  —");
        kicker.AddToClassList("kicker");
        parent.Add(kicker);
        var label = new Label(title);
        label.AddToClassList("title");
        label.AddToClassList("alchemy-title");
        parent.Add(label);
        if (!string.IsNullOrEmpty(note))
        {
            var subtitle = new Label(note);
            subtitle.AddToClassList("subtitle");
            parent.Add(subtitle);
        }
        var rule = new VisualElement();
        rule.AddToClassList("rule");
        rule.pickingMode = PickingMode.Ignore;
        parent.Add(rule);
    }

    private static Label Word(string text, string style)
    {
        var label = new Label(text);
        label.AddToClassList(style);
        label.style.whiteSpace = WhiteSpace.Normal;
        return label;
    }

    private static Label Note(string text)
    {
        return Word(text, "help-body");
    }

    private static Label Section(string text)
    {
        var label = new Label(text);
        label.AddToClassList("section");
        return label;
    }

    private static VisualElement Row(VisualElement parent)
    {
        var row = new VisualElement();
        row.AddToClassList("parchment-row");
        row.pickingMode = PickingMode.Ignore;
        parent.Add(row);
        return row;
    }

    private Button TextButton(VisualElement parent, string text, Action clicked, string extra = "")
    {
        var button = new Button { text = text };
        button.AddToClassList("shell-button");
        button.AddToClassList("parchment-button");
        if (extra.Length > 0)
            foreach (var part in extra.Split(' '))
                button.AddToClassList(part);
        button.clicked += () =>
        {
            Click();
            clicked?.Invoke();
        };
        Decorate(button, ActionIcon(button));
        Hover(button);
        parent.Add(button);
        return button;
    }

    private void Chip(VisualElement parent, string text, Action clicked)
    {
        var chip = new Button { text = text };
        chip.AddToClassList("chip");
        chip.clicked += () =>
        {
            Click();
            clicked?.Invoke();
        };
        Decorate(chip, parent.ClassListContains("level-grid") ? Emblem.Flag : Emblem.Gem);
        Hover(chip);
        parent.Add(chip);
    }

    private VisualElement SliderRow(string caption, float min, float max, float value, Func<float, string> changed)
    {
        var row = new VisualElement();
        row.AddToClassList("setting-row");
        row.Add(Word(caption, "setting-name"));
        var slider = new Slider(min, max);
        slider.AddToClassList("setting-slider");
        slider.SetValueWithoutNotify(value);
        var read = new Label(changed(value));
        read.AddToClassList("setting-read");
        slider.RegisterValueChangedCallback(evt => read.text = changed(evt.newValue));
        row.Add(slider);
        row.Add(read);
        return row;
    }

    private static void Decorate(Button button, Emblem emblem)
    {
        button.iconImage = Background.FromSprite(AcademyUi.Icon(emblem));
        var icon = button.Q<VisualElement>(className: Button.imageUSSClassName);
        if (icon == null) return;
        icon.pickingMode = PickingMode.Ignore;
        icon.AddToClassList("academy-icon");
    }

    private static Emblem ActionIcon(Button button)
    {
        switch (button.name)
        {
            case "new-game": case "brief-start": return Emblem.Play;
            case "settings": return Emblem.Settings;
            case "help": return Emblem.Book;
            case "support": return Emblem.Letter;
            case "exit": return Emblem.Exit;
            case "court-help": return Emblem.Keys;
            case "result-retry": return Emblem.Retry;
            case "result-next": case "reward-continue": return Emblem.Next;
            case "result-back": return Emblem.Back;
        }
        switch (button.text)
        {
            case "Начать варку": case "Алхимия": return Emblem.Potion;
            case "Выйти на арену": case "Арена": return Emblem.Swords;
            case "Выбрать курс": case "Ловкость": return Emblem.Wing;
            case "Хранилище зелий": return Emblem.Chest;
            case "Новичок": case "Адепт": case "Мастер": return Emblem.Play;
            case "Справочник": case "Информация о режиме": case "Как играть": return Emblem.Book;
            case "Звук включён": return Emblem.Sound;
            case "Звук выключен": return Emblem.Muted;
            case "Проверить эффект": return Emblem.Wand;
            case "Начать": case "Продолжить": return Emblem.Play;
            case "Кнопки": return Emblem.Keys;
            case "Не получается": return Emblem.Help;
            case "Закрыть": return Emblem.Close;
            case "Сбросить клавиши": case "Начать заново": return Emblem.Retry;
            case "Главное меню": return Emblem.Home;
        }
        return button.text.StartsWith("Экранные кнопки") ? Emblem.Touch : Emblem.Back;
    }

    private void Hover(VisualElement element)
    {
        element.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("hover", 1f, 0.5f);
        });
    }

    private void Click()
    {
        if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("click");
    }

    private static void Wire(Button button, Action action, string extra = "")
    {
        if (button == null) return;
        Decorate(button, ActionIcon(button));
        if (extra.Length > 0)
            foreach (var part in extra.Split(' '))
                button.AddToClassList(part);
        button.clicked += () =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("click");
            action?.Invoke();
        };
        button.RegisterCallback<PointerEnterEvent>(_ =>
        {
            if (AetheriaAudio.Instance != null) AetheriaAudio.Instance.PlaySfx("hover", 1f, 0.5f);
        });
    }

    private static void Open(string url)
    {
        if (!string.IsNullOrEmpty(url)) Application.OpenURL(url);
    }
}
