using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the main menu on the existing canvas. The scene keeps its background and logo;
// the older buttons and panels stay in the scene but are hidden in Play Mode.
public sealed class MainMenu : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings Elements")]
    [SerializeField] private Slider volumeSlider;

    const string GameScene = "LevelScene";
    static readonly string[] Cargo = { "iron", "scrap", "metal_plate", "crystal", "weapon_part", "armor_plate", "health_potion", "research_data" };

    readonly PolishPanel settings = new PolishPanel();
    RectTransform root, logo;
    CanvasGroup group;
    RectTransform[] cargo;
    RawImage belt;
    GameObject lastFocus;

    void Start()
    {
        GJGameMusic.Menu();
        foreach (var old in FindObjectsByType<MainMenuControlsPanel>(FindObjectsSortMode.None)) old.enabled = false;
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent<RawImage>(out _)) logo = (RectTransform)child;
            else child.gameObject.SetActive(false);
        }
        Backdrop();
        Build();
        Loc.Changed += Build;
    }
    void OnDestroy() => Loc.Changed -= Build;
    void OnDisable() => settings.Close();

    void Build()
    {
        if (root) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        root = UiKit.Stretch(UiKit.Area("Menu", transform, 0, 0, 0, 0));
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = !settings.Open;

        Shade();
        Conveyor();
        if (logo)
        {
            logo.SetAsLastSibling();
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(0, 1);
            logo.anchoredPosition = new Vector2(112, -120);
            logo.sizeDelta = new Vector2(749, 112);
        }
        UiKit.Label(Loc.T("INDUSTRIAL SURVIVAL"), root, 120, 250, 800, 44, 30, UiKit.Mint, TextAlignmentOptions.Left, true).characterSpacing = 12;
        UiKit.Label(Loc.T("Build the factory. Raid the ruins. Come back alive."), root, 120, 298, 800, 40, 25, UiKit.Quiet);

        bool saved = File.Exists(RefactorySaveV030.SavePath);
        var play = Item(saved ? "CONTINUE" : "PLAY", 0, () => LoadGameScene(GameScene));
        Item("SETTINGS", 1, OpenSettingsMenu);
        Item("CONTROLS", 2, () => OpenTab(SettingsScreen.Controls));
        Item("QUIT", 3, QuitGame);

        for (int i = 0; i < Loc.Languages.Length; i++)
        {
            int target = i;
            UiKit.Button(Loc.Languages[i], root, 120 + i * 226, 800, 216, 48, 21, () => Loc.Set(target)).Chosen = i == Loc.Index;
        }
        var version = UiKit.Label(Loc.T("Version") + " " + Application.version, root, 0, 0, 400, 40, 20, UiKit.Quiet, TextAlignmentOptions.Right);
        version.rectTransform.anchorMin = version.rectTransform.anchorMax = version.rectTransform.pivot = Vector2.one;
        version.rectTransform.anchoredPosition = new Vector2(-40, -28);
        if (!settings.Open && EventSystem.current) EventSystem.current.SetSelectedGameObject(play.gameObject);
    }

    // Factory floor behind the scene's own character instead of the plain camera color.
    void Backdrop()
    {
        var view = Camera.main;
        var tile = RefactorySpriteCatalog.Load("DungeonTiles/factory_floor");
        if (!view || !tile) return;
        view.backgroundColor = UiKit.Ink;
        var floor = new GameObject("Menu floor").AddComponent<SpriteRenderer>();
        floor.transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 0);
        floor.sprite = tile;
        floor.drawMode = SpriteDrawMode.Tiled;
        floor.size = new Vector2(26, 12);
        floor.sortingOrder = -100;
        floor.color = new Color(.62f, .68f, .76f);
    }
    UiButton Item(string text, int index, System.Action click) =>
        UiKit.Button(Loc.T(text), root, 120, 392 + index * 92, 460, 78, 32, click, TextAlignmentOptions.Left);

    // Dark on the left for readable text, open on the right so the scene shows through.
    void Shade()
    {
        var image = new GameObject("Shade", typeof(RectTransform)).AddComponent<RawImage>();
        image.transform.SetParent(root, false);
        UiKit.Stretch(image.rectTransform);
        image.raycastTarget = false;
        if (!gradient)
        {
            gradient = new Texture2D(64, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
                gradient.SetPixel(x, 0, new Color(.02f, .035f, .06f, Mathf.Lerp(.97f, .35f, Mathf.SmoothStep(0, 1, (x / 63f - .3f) / .5f))));
            gradient.Apply(false, true);
        }
        image.texture = gradient;
    }
    static Texture2D gradient;

    const float BeltHeight = 72, Spacing = 260, Speed = 70;
    void Conveyor()
    {
        var strip = UiKit.Fill("Belt", root, 0, 0, 0, 0, new Color(.06f, .08f, .115f)).rectTransform;
        strip.anchorMin = Vector2.zero; strip.anchorMax = new Vector2(1, 0); strip.pivot = Vector2.zero;
        strip.anchoredPosition = new Vector2(0, 64); strip.sizeDelta = new Vector2(0, BeltHeight);
        belt = new GameObject("Ribs", typeof(RectTransform)).AddComponent<RawImage>();
        belt.transform.SetParent(strip, false);
        UiKit.Stretch(belt.rectTransform);
        belt.raycastTarget = false;
        if (!ribs)
        {
            ribs = new Texture2D(16, 8, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 16; x++)
                    ribs.SetPixel(x, y, y == 0 || y == 7 ? new Color(.26f, .36f, .45f) : x < 2 ? new Color(.13f, .18f, .24f) : new Color(.08f, .11f, .15f));
            ribs.Apply(false, true);
        }
        belt.texture = ribs;
        cargo = new RectTransform[Cargo.Length * 2];
        for (int i = 0; i < cargo.Length; i++)
        {
            var icon = UiKit.Fill("Cargo", strip, 0, 8, 56, 56, Color.white);
            icon.sprite = RefactorySpriteCatalog.Load("ItemIcons/" + Cargo[i % Cargo.Length]);
            icon.preserveAspect = true;
            icon.enabled = icon.sprite;
            cargo[i] = icon.rectTransform;
        }
        MoveBelt();
    }
    static Texture2D ribs;

    void MoveBelt()
    {
        float travel = PolishOptions.Reduced ? 0 : Time.unscaledTime * Speed, loop = cargo.Length * Spacing;
        for (int i = 0; i < cargo.Length; i++)
            cargo[i].anchoredPosition = new Vector2(Mathf.Repeat(i * Spacing + travel, loop) - 120, -8);
        float width = Mathf.Max(1, belt.rectTransform.rect.width) / (BeltHeight * 2);
        belt.uvRect = new Rect(-Mathf.Repeat(travel / (BeltHeight * 2), 1), 0, width, 1);
    }

    void Update()
    {
        if (cargo != null) MoveBelt();
        if (settings.Open) { settings.Input(); return; }
        var events = EventSystem.current;
        if (events)
        {
            // A click on empty space must not leave the keyboard without a focused button.
            if (events.currentSelectedGameObject) lastFocus = events.currentSelectedGameObject;
            else if (lastFocus && lastFocus.activeInHierarchy && Keyboard.current != null &&
                (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame))
                events.SetSelectedGameObject(lastFocus);
        }
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame) OpenSettingsMenu();
    }

    public void LoadGameScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName)) { Debug.LogError("Scene is not in build settings: " + sceneName); return; }
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    void OpenTab(int tab) => settings.Show(group, tab);
    // The scene's older buttons still reference these methods.
    public void OpenSettingsMenu() => OpenTab(SettingsScreen.Audio);
    public void CloseSettingsMenu() => settings.Close();
    public void SetVolume(float value) => PolishOptions.Set(1, value);

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
