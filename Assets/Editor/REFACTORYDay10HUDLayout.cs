#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// REFACTORY v0.3.0 - Day 10: non-destructive HUD layout helper for Unity 6.x.
// This does not create duplicate inventory/crafting scripts or change input bindings.
public class REFACTORYDay10HUDLayout : EditorWindow
{
    private Canvas uiCanvas;
    private RectTransform playerStatus;
    private RectTransform inventory;
    private RectTransform weapons;
    private RectTransform upgrades;
    private RectTransform dash;
    private RectTransform interactionPrompt;

    private bool enlargeSmallText = false;
    private int minimumFontSize = 18;
    private Vector2 scroll;

    [MenuItem("Tools/REFACTORY/v0.3/Day 10 - HUD Layout Fix")]
    public static void Open()
    {
        REFACTORYDay10HUDLayout window = GetWindow<REFACTORYDay10HUDLayout>("REFACTORY Day 10 HUD");
        window.minSize = new Vector2(440f, 520f);
        window.FindCanvas();
    }

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("REFACTORY v0.3.0 - DAY 10", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Safe HUD cleanup: 1920x1080 Canvas Scaler + anchors for existing panels. " +
            "No scripts, prefabs, buttons or input mappings are removed. Back up the scene first.",
            MessageType.Info);

        uiCanvas = (Canvas)EditorGUILayout.ObjectField("UI Canvas", uiCanvas, typeof(Canvas), true);

        if (GUILayout.Button("Find Canvas + Panel Names"))
        {
            FindCanvas();
            FindPanels();
        }

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Assign existing panel ROOT objects (not individual text or bars)", EditorStyles.boldLabel);
        playerStatus = PanelField("Top-left: Health / Hunger", playerStatus);
        inventory = PanelField("Top-right: Inventory", inventory);
        weapons = PanelField("Bottom-right: Weapons", weapons);
        upgrades = PanelField("Bottom-left: Items / Upgrades", upgrades);
        dash = PanelField("Bottom-right: Dash", dash);
        interactionPrompt = PanelField("Bottom-center: Prompt", interactionPrompt);

        EditorGUILayout.Space(8);
        enlargeSmallText = EditorGUILayout.Toggle("Increase small TMP text", enlargeSmallText);
        if (enlargeSmallText)
            minimumFontSize = EditorGUILayout.IntSlider("Minimum text size", minimumFontSize, 14, 28);

        EditorGUILayout.HelpBox(
            "Unassigned panels are left untouched. If a panel is nested under a smaller container " +
            "or managed by a Layout Group, this tool skips it instead of breaking its layout. " +
            "Use a full-screen Canvas/RectTransform parent for responsive anchors.",
            MessageType.None);

        GUI.enabled = uiCanvas != null && !EditorApplication.isPlayingOrWillChangePlaymode;
        if (GUILayout.Button("APPLY SAFE HUD LAYOUT", GUILayout.Height(35)))
            Apply();
        GUI.enabled = true;

        EditorGUILayout.LabelField("After applying: Ctrl+S, Play Mode, Game view 16:9 + a smaller size.", EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }

    private static RectTransform PanelField(string label, RectTransform value)
    {
        return (RectTransform)EditorGUILayout.ObjectField(label, value, typeof(RectTransform), true);
    }

    private void FindCanvas()
    {
        if (uiCanvas != null) return;
        if (Selection.activeGameObject != null)
            uiCanvas = Selection.activeGameObject.GetComponentInParent<Canvas>();
        if (uiCanvas != null) return;

        Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas candidate in canvases)
        {
            if (candidate.isRootCanvas && candidate.renderMode != RenderMode.WorldSpace)
            {
                uiCanvas = candidate;
                break;
            }
        }
    }

    private void FindPanels()
    {
        if (uiCanvas == null) return;
        playerStatus = playerStatus != null ? playerStatus : FindByName("PlayerHUD", "PlayerStatus", "StatsPanel", "PlayerStatsUI", "HealthHUD", "HealthPanel", "HracPanel");
        inventory = inventory != null ? inventory : FindByName("InventoryPanel", "InventoryUI", "InventoryWindow", "InventoryHUD", "Inventory");
        weapons = weapons != null ? weapons : FindByName("FactoryWeapons", "WeaponsPanel", "WeaponsHUD", "WeaponPanel", "WeaponHUD");
        upgrades = upgrades != null ? upgrades : FindByName("ItemsUpgrades", "ItemsPanel", "UpgradesPanel", "ItemsHUD", "UpgradesHUD");
        dash = dash != null ? dash : FindByName("DashHUD", "DashPanel", "DashUI", "DashCooldownPanel");
        interactionPrompt = interactionPrompt != null ? interactionPrompt : FindByName("InteractionPrompt", "InteractPrompt", "DungeonPrompt", "PromptPanel");
    }

    private RectTransform FindByName(params string[] names)
    {
        RectTransform[] all = uiCanvas.GetComponentsInChildren<RectTransform>(true);
        foreach (string name in names)
        {
            string normalized = Normalize(name);
            foreach (RectTransform rect in all)
                if (rect != uiCanvas.transform && Normalize(rect.name) == normalized)
                    return rect;
        }
        return null;
    }

    private static string Normalize(string s)
    {
        return s.Replace("_", "").Replace("-", "").Replace(" ", "").ToLowerInvariant();
    }

    private void Apply()
    {
        if (uiCanvas == null || uiCanvas.renderMode == RenderMode.WorldSpace)
        {
            EditorUtility.DisplayDialog("REFACTORY Day 10", "Select a Screen Space Canvas.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("REFACTORY Day 10",
                "Change Canvas Scaler and reposition the assigned HUD panel roots? Undo is supported. Save a backup first.",
                "Apply", "Cancel"))
            return;

        Undo.SetCurrentGroupName("REFACTORY Day 10 HUD Layout");
        int undoGroup = Undo.GetCurrentGroup();
        CanvasScaler scaler = uiCanvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = Undo.AddComponent<CanvasScaler>(uiCanvas.gameObject);

        Undo.RecordObject(scaler, "REFACTORY Canvas Scaler");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EditorUtility.SetDirty(scaler);

        int success = 0;
        List<string> skipped = new List<string>();
        HashSet<RectTransform> used = new HashSet<RectTransform>();

        success += ApplyPanel(playerStatus, "Health / Hunger", new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -28), new Vector2(390, 140), used, skipped);
        success += ApplyPanel(inventory, "Inventory", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -28), new Vector2(410, 470), used, skipped);
        success += ApplyPanel(weapons, "Weapons", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 138), new Vector2(390, 190), used, skipped);
        success += ApplyPanel(upgrades, "Items / Upgrades", new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 28), new Vector2(410, 160), used, skipped);
        success += ApplyPanel(dash, "Dash", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-30, 28), new Vector2(390, 86), used, skipped);
        success += ApplyPanel(interactionPrompt, "Interaction Prompt", new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 28), new Vector2(440, 74), used, skipped);

        Undo.CollapseUndoOperations(undoGroup);
        if (uiCanvas.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(uiCanvas.gameObject.scene);

        string info = "Canvas Scaler updated. HUD panels repositioned: " + success + ".";
        if (skipped.Count > 0) info += "\n\nSkipped:\n- " + string.Join("\n- ", skipped);
        Debug.Log("REFACTORY Day 10: " + info);
        EditorUtility.DisplayDialog("REFACTORY Day 10", info, "OK");
    }

    private int ApplyPanel(RectTransform rect, string label, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size, HashSet<RectTransform> used, List<string> skipped)
    {
        if (rect == null) return 0;
        if (!rect.IsChildOf(uiCanvas.transform) || rect == uiCanvas.transform)
        {
            skipped.Add(label + ": not inside selected Canvas");
            return 0;
        }
        if (!used.Add(rect))
        {
            skipped.Add(label + ": this object was already assigned to another HUD slot");
            return 0;
        }

        RectTransform parent = rect.parent as RectTransform;
        if (parent == null)
        {
            skipped.Add(label + ": parent is not RectTransform");
            return 0;
        }
        // Responsive presets require a full-screen container, not a local panel.
        RectTransform canvasRect = uiCanvas.transform as RectTransform;
        if (parent != canvasRect &&
            (Mathf.Abs(parent.rect.width - canvasRect.rect.width) > 4f ||
             Mathf.Abs(parent.rect.height - canvasRect.rect.height) > 4f))
        {
            skipped.Add(label + ": parent is not full-screen; move its ROOT under Canvas or a full-screen HUD root");
            return 0;
        }
        if (parent.GetComponent<HorizontalLayoutGroup>() != null ||
            parent.GetComponent<VerticalLayoutGroup>() != null ||
            parent.GetComponent<GridLayoutGroup>() != null)
        {
            skipped.Add(label + ": parent Layout Group controls position");
            return 0;
        }

        Undo.RecordObject(rect, "REFACTORY HUD: " + label);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        EditorUtility.SetDirty(rect);

        if (enlargeSmallText)
        {
            TMP_Text[] texts = rect.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text text in texts)
            {
                if (text == null || text.GetComponentInParent<TMP_InputField>() != null)
                    continue;
                if (text.fontSize >= minimumFontSize) continue;
                Undo.RecordObject(text, "REFACTORY Readable HUD Text");
                text.fontSize = minimumFontSize;
                EditorUtility.SetDirty(text);
            }
        }
        return 1;
    }
}
#endif
