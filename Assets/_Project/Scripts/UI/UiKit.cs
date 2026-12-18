using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Small set of UGUI builders shared by the main menu and the settings screen.
// Positions are measured from the top left corner of the parent at 1920 x 1080.
public static class UiKit
{
    public static readonly Color Ink = new Color(.035f, .055f, .09f), Deck = new Color(.07f, .11f, .165f),
        Edge = new Color(.17f, .26f, .35f), Mint = new Color(.29f, .92f, .9f), Amber = new Color(1f, .66f, .2f),
        Bright = new Color(.93f, .97f, 1f), Quiet = new Color(.6f, .71f, .8f);

    public static Canvas Screen(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (!EventSystem.current && !UnityEngine.Object.FindFirstObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        return canvas;
    }

    public static RectTransform Area(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static Image Fill(string name, Transform parent, float x, float y, float width, float height, Color color)
    {
        var image = Area(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TMP_Text Label(string text, Transform parent, float x, float y, float width, float height,
        float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false)
    {
        var label = Area("Text", parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text; label.color = color; label.alignment = align;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.raycastTarget = false;
        // Translations differ in length. Shrink a little instead of spilling out.
        label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = size * .6f;
        return label;
    }

    public static UiButton Button(string text, Transform parent, float x, float y, float width, float height,
        float size, Action click, TextAlignmentOptions align = TextAlignmentOptions.Center, SoundCue cue = SoundCue.Click)
    {
        var rect = Area(text, parent, x, y, width, height);
        var back = rect.gameObject.AddComponent<Image>();
        var accent = Fill("Accent", rect, 0, 0, 6, height, Mint);
        bool left = align == TextAlignmentOptions.Left;
        var label = Label(text, rect, left ? 30 : 10, 0, width - (left ? 40 : 20), height, size, Bright, align, true);
        var button = rect.gameObject.AddComponent<UiButton>();
        button.targetGraphic = back; button.back = back; button.accent = accent; button.label = label;
        button.onClick.AddListener(() => { GJGameMusic.Play(cue); click(); });
        button.Paint();
        return button;
    }
}

// Flat button. Mouse hover and keyboard or gamepad focus look the same.
public sealed class UiButton : Button
{
    internal Image back, accent;
    internal TMP_Text label;
    bool chosen;
    public bool Chosen { set { chosen = value; Paint(); } }
    protected override void DoStateTransition(SelectionState state, bool instant) => Paint();
    internal void Paint()
    {
        if (!back || !label || !accent) return;
        var state = currentSelectionState;
        bool hot = state == SelectionState.Highlighted || state == SelectionState.Selected;
        bool down = state == SelectionState.Pressed;
        back.color = down ? new Color(.11f, .4f, .43f) : hot ? new Color(.09f, .25f, .3f) : chosen ? new Color(.08f, .2f, .25f) : UiKit.Deck;
        accent.enabled = hot || down || chosen;
        label.color = !IsInteractable() ? UiKit.Quiet : hot || down || chosen ? UiKit.Mint : UiKit.Bright;
    }
}
