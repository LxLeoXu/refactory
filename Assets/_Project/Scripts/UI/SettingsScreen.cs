using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One settings screen for the main menu and the pause menu. Every change is applied and saved at once.
public sealed class SettingsScreen : MonoBehaviour
{
    public const int Audio = 0, Video = 1, Game = 2, Controls = 3;
    const float RowHeight = 74;
    static readonly string[] Tabs = { "AUDIO", "VIDEO", "GAME", "CONTROLS" };

    Action closed;
    RectTransform root, page;
    int tab;
    float rowY;
    readonly List<Action> refresh = new List<Action>();

    public static SettingsScreen Show(int tab, Action closed)
    {
        var screen = UiKit.Screen("Settings", 500).gameObject.AddComponent<SettingsScreen>();
        screen.tab = tab;
        screen.closed = closed;
        screen.Build();
        return screen;
    }

    void OnEnable() { Loc.Changed += Build; }
    void OnDisable() { Loc.Changed -= Build; }

    void Build()
    {
        if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        refresh.Clear();
        root = UiKit.Stretch(UiKit.Area("Root", transform, 0, 0, 0, 0));
        var shade = root.gameObject.AddComponent<Image>();
        shade.color = new Color(.015f, .025f, .045f, .96f); // Also keeps clicks off the menu below.

        var panel = UiKit.Area("Panel", root, 0, 0, 1280, 880);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = UiKit.Ink;
        UiKit.Label(Loc.T("SETTINGS"), panel, 56, 34, 700, 64, 46, UiKit.Bright, TextAlignmentOptions.Left, true);
        UiKit.Label(Loc.T("ESC   Back"), panel, 824, 34, 400, 64, 22, UiKit.Quiet, TextAlignmentOptions.Right);

        UiButton first = null;
        for (int i = 0; i < Tabs.Length; i++)
        {
            int target = i;
            var button = UiKit.Button(Loc.T(Tabs[i]), panel, 56 + i * 294, 122, 286, 60, 24, () => { tab = target; Build(); });
            button.Chosen = i == tab;
            if (i == tab) first = button;
        }

        page = UiKit.Area("Page", panel, 56, 212, 1168, 540);
        rowY = 0;
        if (tab == Audio) BuildAudio();
        else if (tab == Video) BuildVideo();
        else if (tab == Game) BuildGame();
        else BuildControls();

        UiKit.Button(Loc.T("BACK"), panel, 56, 784, 300, 62, 24, Close, TextAlignmentOptions.Center, SoundCue.Close);
        if (tab != Controls)
            UiKit.Button(Loc.T("RESET TO DEFAULTS"), panel, 804, 784, 420, 62, 24, () => { PolishOptions.ResetTo(tab); Build(); });
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    public void Close()
    {
        if (!this) return;
        PlayerPrefs.Save();
        var done = closed; closed = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
        done?.Invoke();
    }

    void BuildAudio() { for (int i = 0; i < 5; i++) Level(i); }

    void BuildVideo()
    {
        Choice("Display mode", () => Loc.T(PolishOptions.Fullscreen ? "Fullscreen" : "Windowed"), step => PolishOptions.SetFullscreen(!PolishOptions.Fullscreen));
        Choice("Resolution", () => PolishOptions.ResolutionName, PolishOptions.StepResolution);
        Choice("VSync", () => Switch(PolishOptions.VSync), step => PolishOptions.SetVSync(!PolishOptions.VSync));
        Choice("Frame rate limit", () => PolishOptions.VSync ? Loc.T("Off while VSync is on") :
            PolishOptions.FpsLimit == 0 ? Loc.T("Unlimited") : PolishOptions.FpsLimit.ToString(), PolishOptions.StepFps);
        Choice("Interface size", () => Mathf.RoundToInt(PolishOptions.UiScale * 100) + " %", PolishOptions.StepUiScale);
        if (Application.isEditor)
            UiKit.Label(Loc.T("Display changes apply in the built game, not in the Unity Editor."), page, 24, rowY + 14, 1120, 40, 20, UiKit.Quiet);
    }

    void BuildGame()
    {
        Choice("Language", () => Loc.Languages[Loc.Index], step => Loc.Set(Loc.Index + step));
        Choice("Screen shake", () => Switch(PolishOptions.Shake), step => PolishOptions.Set(6, 0));
        Choice("Reduced effects", () => Switch(PolishOptions.Reduced), step => PolishOptions.Set(7, 0));
        Level(5);
    }

    static string Switch(bool on) => Loc.T(on ? "ON" : "OFF");

    RectTransform Row(string title)
    {
        var row = UiKit.Fill(title, page, 0, rowY, 1168, RowHeight - 8, UiKit.Deck).rectTransform;
        UiKit.Label(Loc.T(title), row, 24, 0, 500, RowHeight - 8, 26, UiKit.Bright);
        rowY += RowHeight;
        return row;
    }

    void Choice(string title, Func<string> value, Action<int> change)
    {
        var row = Row(title);
        var text = UiKit.Label("", row, 640, 0, 430, RowHeight - 8, 25, UiKit.Mint, TextAlignmentOptions.Center, true);
        refresh.Add(() => text.text = value());
        text.text = value();
        void Step(int by) { change(by); foreach (var r in refresh.ToArray()) r(); }
        UiKit.Button("<", row, 568, 5, 64, 56, 30, () => Step(-1));
        UiKit.Button(">", row, 1080, 5, 64, 56, 30, () => Step(1));
    }

    void Level(int option)
    {
        var row = Row(PolishOptions.Names[option]);
        var value = UiKit.Label("", row, 1040, 0, 104, RowHeight - 8, 25, UiKit.Mint, TextAlignmentOptions.Right, true);
        var hit = UiKit.Area("Slider", row, 568, 13, 450, 40);
        var touch = hit.gameObject.AddComponent<Image>(); touch.color = Color.clear;
        UiKit.Fill("Track", hit, 0, 14, 450, 12, UiKit.Edge);
        var range = UiKit.Area("Range", hit, 0, 14, 450, 12);
        var fill = UiKit.Fill("Fill", range, 0, 0, 0, 0, UiKit.Mint);
        UiKit.Stretch(fill.rectTransform);
        var lane = UiKit.Area("Lane", hit, 10, 0, 430, 40);
        var handle = UiKit.Fill("Handle", lane, 0, 0, 20, 0, UiKit.Bright);
        handle.rectTransform.pivot = new Vector2(.5f, .5f);
        handle.rectTransform.sizeDelta = new Vector2(20, 0);
        var slider = hit.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
        var colors = slider.colors;
        colors.normalColor = UiKit.Bright; colors.highlightedColor = colors.selectedColor = colors.pressedColor = UiKit.Amber;
        slider.colors = colors;
        slider.maxValue = 20; slider.wholeNumbers = true; // 5 % steps
        slider.SetValueWithoutNotify(Mathf.Round(PolishOptions.Level[option] * 20));
        value.text = Mathf.RoundToInt(PolishOptions.Level[option] * 100) + " %";
        slider.onValueChanged.AddListener(v =>
        {
            PolishOptions.Set(option, v / 20f);
            value.text = Mathf.RoundToInt(v * 5) + " %";
            GJGameMusic.Play(SoundCue.Click);
        });
    }

    static readonly string[] Left = { "WASD|Move", "MOUSE|Aim", "LMB|Shoot", "SPACE|Dash / dodge", "Q|Place turret (5 Scrap)", "TAB|Inventory", "C|Crafting", "1|Health potion", "2|Weapon upgrade", "3|Armor upgrade", "ESC|Pause" };
    static readonly string[] Right = { "0|Starter weapon", "4|Scrap Shotgun", "5|Crystal Rifle", "6|Furnace Cannon", "E|Machines and chests", "F|Forge / storage", "N|Build machines", "V|Conveyor belts", "H|Upgrade machine", "L|Research" };

    void BuildControls()
    {
        Keys(Left, "MOVEMENT AND ITEMS", 0);
        Keys(Right, "WEAPONS AND FACTORY", 600);
    }

    void Keys(string[] rows, string title, float x)
    {
        UiKit.Label(Loc.T(title), page, x, 0, 568, 40, 24, UiKit.Amber, TextAlignmentOptions.Left, true);
        for (int i = 0; i < rows.Length; i++)
        {
            var parts = rows[i].Split('|');
            float y = 50 + i * 44;
            UiKit.Fill("Key", page, x, y, 104, 38, UiKit.Edge);
            UiKit.Label(Loc.T(parts[0]), page, x + 6, y, 92, 38, 21, UiKit.Bright, TextAlignmentOptions.Center, true);
            UiKit.Label(Loc.T(parts[1]), page, x + 124, y, 440, 38, 23, UiKit.Bright);
        }
    }
}
