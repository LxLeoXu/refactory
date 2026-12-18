#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor-only. No gameplay scripts, prefabs, save files or assets are overwritten.
public sealed class REFACTORYDay16ReleasePolish : EditorWindow
{
    const string Menu = "Tools/REFACTORY/v0.3/";
    Vector2 scroll;
    readonly List<string> report = new List<string>();
    int warnings;
    int errors;
    bool hideFrames = true;
    bool repairCamera = true;
    bool reduceDecals = true;
    bool useBalance = false;

    [MenuItem(Menu + "Day 16 - Release Polish")]
    public static void Open()
    {
        var w = GetWindow<REFACTORYDay16ReleasePolish>("Day 16 - Release Polish");
        w.minSize = new Vector2(460, 450);
    }

    [MenuItem(Menu + "Day 16 - Verify Setup")]
    public static void Verify()
    {
        Open();
        GetWindow<REFACTORYDay16ReleasePolish>().Audit(true);
    }

    static bool EditingLevel => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.GetActiveScene().name == "LevelScene" &&
        PrefabStageUtility.GetCurrentPrefabStage() == null;

    static GameObject[] SceneObjects()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return Array.Empty<GameObject>();
        return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Select(t => t.gameObject).ToArray();
    }

    static MonoBehaviour[] Scripts(GameObject[] objects) => objects.SelectMany(g => g.GetComponents<MonoBehaviour>())
        .Where(c => c != null).ToArray();
    static MonoBehaviour[] OfType(MonoBehaviour[] all, string name) => all.Where(c => c.GetType().Name == name).ToArray();
    static MonoBehaviour Single(MonoBehaviour[] all, string name)
    {
        var matches = OfType(all, name);
        return matches.Length == 1 ? matches[0] : null;
    }
    static SerializedProperty Field(Object o, string name) => o == null ? null : new SerializedObject(o).FindProperty(name);
    static Object Ref(Object o, string name)
    {
        var p = Field(o, name);
        return p != null && p.propertyType == SerializedPropertyType.ObjectReference ? p.objectReferenceValue : null;
    }
    static string PathOf(GameObject g)
    {
        string path = g.name;
        for (Transform t = g.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
        return path;
    }

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("REFACTORY v0.3 | DAY 16", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Release polish for LevelScene. Audit is read-only. Fixes are optional and Undo-supported. Make a Git commit first.", MessageType.Info);
        if (!EditingLevel) EditorGUILayout.HelpBox("Open LevelScene, exit Prefab Mode and stop Play Mode.", MessageType.Warning);
        using (new EditorGUI.DisabledScope(!EditingLevel))
        {
            if (GUILayout.Button("1. AUDIT SCENE", GUILayout.Height(30))) Audit(true);
            EditorGUILayout.Space();
            hideFrames = EditorGUILayout.ToggleLeft("Hide oversized Day 6 machine frames (keep status lamps)", hideFrames);
            repairCamera = EditorGUILayout.ToggleLeft("Fill empty camera links; enable teleport/stale bounds fix if available", repairCamera);
            reduceDecals = EditorGUILayout.ToggleLeft("Reduce Day 9 decoration density (next dungeon)", reduceDecals);
            useBalance = EditorGUILayout.ToggleLeft("Optional: gentler dungeon difficulty curve", useBalance);
            if (useBalance)
                EditorGUILayout.HelpBox("Trial profile: 10 starting rooms, +1 room/run, max 16 rooms; 2-4 base enemies, max 10 per room, elite growth 0.03. Does not change prices, rewards, player stats or saved progress.", MessageType.Info);
            if (GUILayout.Button("2. APPLY SELECTED FIXES", GUILayout.Height(30))) Apply();
            if (GUILayout.Button("3. VERIFY SETUP", GUILayout.Height(30))) Audit(true);
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Audit results", EditorStyles.boldLabel);
        if (report.Count == 0) EditorGUILayout.LabelField("Run Audit Scene to start.");
        using (new EditorGUI.DisabledScope(report.Count == 0))
        {
            if (GUILayout.Button("COPY AUDIT REPORT"))
            {
                EditorGUIUtility.systemCopyBuffer = string.Join("\n", report);
                Debug.Log("Day 16: Audit report copied to clipboard.");
            }
        }
        foreach (string line in report) EditorGUILayout.SelectableLabel(line, EditorStyles.wordWrappedLabel,
            GUILayout.Height(Mathf.Max(30, EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(line), Mathf.Max(250, position.width - 35)))));
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("Setup is not a Play Mode test. Check gate, camera, storage, crafting, upgrades, rewards, F5 + restart, and pause/exit. See README for the full release checklist.", MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    void Note(string s) => report.Add("[INFO] " + s);
    void Warn(string s) { warnings++; report.Add("[WARN] " + s); }
    void Error(string s) { errors++; report.Add("[ERROR] " + s); }
    MonoBehaviour CheckOne(MonoBehaviour[] all, string type, bool required = true)
    {
        var found = OfType(all, type);
        if (found.Length != 1)
        {
            string msg = type + ": expected 1, found " + found.Length;
            if (required) Error(msg); else Warn(msg);
            return null;
        }
        if (!found[0].isActiveAndEnabled) Warn(type + " is disabled/inactive: " + PathOf(found[0].gameObject));
        else Note(type + " present.");
        return found[0];
    }
    void CheckRef(MonoBehaviour c, string field, Object expected = null, bool optional = false)
    {
        if (c == null) return;
        var p = Field(c, field);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference)
        { Warn(c.GetType().Name + "." + field + " not found (API may differ)."); return; }
        if (p.objectReferenceValue == null)
        {
            if (!optional) Error(c.GetType().Name + "." + field + " is empty.");
        }
        else if (expected != null && p.objectReferenceValue != expected)
            Error(c.GetType().Name + "." + field + " points to a different object.");
    }
    void CheckEvent(MonoBehaviour c, string field, MonoBehaviour run, string method)
    {
        if (c == null || run == null) return;
        var calls = Field(c, field + ".m_PersistentCalls.m_Calls");
        if (calls == null || !calls.isArray) { Warn("Cannot inspect " + field + "; check Inspector manually."); return; }
        int matches = 0;
        for (int i = 0; i < calls.arraySize; i++)
        {
            var call = calls.GetArrayElementAtIndex(i);
            var target = call.FindPropertyRelative("m_Target");
            var name = call.FindPropertyRelative("m_MethodName");
            var state = call.FindPropertyRelative("m_CallState");
            if (target != null && name != null && state != null && target.objectReferenceValue == run &&
                name.stringValue == method && state.intValue != 0) matches++;
        }
        if (matches != 1 || calls.arraySize != 1) Warn(c.GetType().Name + ": expected one active RunManager." + method + " event; inspect listeners.");
        else Note(c.GetType().Name + " -> " + method + " linked.");
    }

    void Audit(bool log)
    {
        report.Clear(); warnings = errors = 0;
        if (!EditingLevel) { Warn("Open LevelScene in Edit Mode first."); Repaint(); return; }
        var objects = SceneObjects(); var all = Scripts(objects);
        foreach (var g in objects)
        {
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g);
            if (missing > 0) Error(PathOf(g) + ": " + missing + " missing script(s). Do not remove blindly.");
        }
        var run = CheckOne(all, "RunManager");
        var dungeon = CheckOne(all, "DungeonGenerator");
        var stats = CheckOne(all, "PlayerStats");
        var controller = CheckOne(all, "PlayerController");
        var inventory = stats != null ? stats.GetComponents<MonoBehaviour>().FirstOrDefault(c => c != null && c.GetType().Name == "Inventory") : null;
        if (inventory == null) Error("Inventory not found on PlayerStats object.");
        if (stats != null && controller != null && stats.gameObject != controller.gameObject) Error("PlayerStats and PlayerController are on different objects.");
        var camera = CheckOne(all, "CameraFollow");
        var player = stats != null ? stats.transform : null;
        CheckRef(camera, "target", player);
        CheckRef(run, "player", player); CheckRef(run, "playerStats", stats);
        CheckRef(run, "inventory", inventory); CheckRef(run, "dungeon", dungeon);
        CheckRef(run, "baseSpawn"); CheckRef(run, "cameraFollow", camera);
        CheckRef(dungeon, "player", player); CheckRef(dungeon, "cameraFollow", camera);
        var auto = Field(dungeon, "generateOnStart");
        if (auto != null && auto.propertyType == SerializedPropertyType.Boolean && auto.boolValue) Warn("Dungeon Generate On Start is enabled. Gate/RunManager should own generation.");
        var gate = CheckOne(all, "RefactoryPhysicalDungeonGate");
        var portal = CheckOne(all, "RefactoryDungeonReturnPortal");
        CheckRef(gate, "player", player); CheckRef(gate, "dungeonGenerator", dungeon); CheckRef(gate, "baseSpawn");
        CheckRef(portal, "player", player); CheckRef(portal, "dungeonGenerator", dungeon);
        CheckEvent(gate, "onEnterDungeon", run, "StartRun"); CheckEvent(portal, "onReturnToBase", run, "FinishRun");
        if (portal != null && dungeon != null && portal.transform.IsChildOf(dungeon.transform)) Error("Return portal is inside generated Dungeon; it may be deleted on generation.");
        var storage = CheckOne(all, "RefactoryStorageV030");
        CheckRef(storage, "existingStorage");
        var crafting = CheckOne(all, "RefactoryCraftingUIV030"); CheckRef(crafting, "crafting");
        var refinery = CheckOne(all, "RefactoryRefineryV030"); CheckRef(refinery, "inventory", inventory);
        var art = CheckOne(all, "RefactoryDungeonArtV030");
        if (art != null && dungeon != null && art.gameObject != dungeon.gameObject) Error("Day 9 art must be on DungeonGenerator object.");
        foreach (string field in new[]{"panel","grate","crack","coolant","rivets","warning","ruins","marker"}) CheckRef(art, field);
        var upgrades = CheckOne(all, "RefactoryUpgradeStationV030");
        CheckRef(upgrades, "stats", stats); CheckRef(upgrades, "controller", controller); CheckRef(upgrades, "inventory", inventory);
        var skins = CheckOne(all, "RefactoryEnemyLootArtV030");
        foreach (string field in new[]{"chaser","runner","shooter","tank","boss","scrap","iron","crystal","potion","metalPlate","armorPlate","weaponPart","chestClosed","chestOpen"}) CheckRef(skins, field);
        CheckOne(all, "RefactoryCombatFeelV030");
        var rewards = CheckOne(all, "RefactoryDungeonRewardsV030");
        CheckRef(rewards, "runManager", run); CheckRef(rewards, "dungeon", dungeon); CheckRef(rewards, "playerStats", stats); CheckRef(rewards, "inventory", inventory);
        var save = CheckOne(all, "RefactorySaveV030");
        CheckRef(save, "runManager", run); CheckRef(save, "dungeon", dungeon); CheckRef(save, "stats", stats); CheckRef(save, "playerController", controller);
        CheckRef(save, "inventory", inventory); CheckRef(save, "storage"); CheckRef(save, "upgrades", upgrades); CheckRef(save, "rewards", rewards); CheckRef(save, "refinery", refinery); CheckRef(save, "weapons");
        var machines = Field(save, "machines");
        if (machines != null && machines.isArray)
        {
            if (machines.arraySize != 4) Warn("Save machine list contains " + machines.arraySize + " entries (expected 4 for current base).");
            var seen = new HashSet<Object>();
            for (int i = 0; i < machines.arraySize; i++)
            {
                var m = machines.GetArrayElementAtIndex(i).objectReferenceValue;
                if (m == null || !seen.Add(m)) Error("Save machines entry " + i + " is missing or duplicated.");
            }
        }
        var visuals = OfType(all, "RefactoryMachineVisualV030");
        if (visuals.Length != 4) Warn("Day 6 machine visuals: " + visuals.Length + "/4.");
        foreach (var v in visuals)
        {
            var frame = Ref(v, "frame") as SpriteRenderer;
            if (frame != null && frame.enabled) Warn(PathOf(v.gameObject) + ": Day 6 frame visible; hide if oversized.");
            CheckRef(v, "indicator");
        }
        var cameras = objects.SelectMany(g => g.GetComponents<Camera>()).Where(c => c.isActiveAndEnabled && c.CompareTag("MainCamera")).ToArray();
        if (cameras.Length != 1) Warn("Expected one active MainCamera-tagged camera, found " + cameras.Length + ".");
        var systems = objects.SelectMany(g => g.GetComponents<UnityEngine.EventSystems.EventSystem>()).Count(c => c.isActiveAndEnabled);
        if (systems != 1) Warn("Active EventSystems: " + systems + ". Check pause/menu UI clicks.");
        var canvases = objects.SelectMany(g => g.GetComponents<Canvas>()).Where(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && c.isActiveAndEnabled).ToArray();
        foreach (var c in canvases)
        {
            var scaler = c.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) Warn(PathOf(c.gameObject) + ": screen Canvas does not scale with screen size; review Day 10. IMGUI is not affected by CanvasScaler.");
        }
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToArray();
        if (!scenes.Contains("MainMenu") || !scenes.Contains("LevelScene")) Warn("Build scene list: MainMenu or LevelScene missing. Check active Build Profile.");
        else if (scenes[0] != "MainMenu") Warn("MainMenu is not first in the reported build scene list. Check active Build Profile.");
        string summary = "Day 16: Audit complete - " + errors + " error(s), " + warnings + " warning(s). Play Mode tests still required.";
        report.Insert(0, summary);
        if (log)
        {
            foreach (string line in report)
            {
                if (line.StartsWith("[ERROR] ", StringComparison.Ordinal)) Debug.LogError("Day 16: " + line.Substring(8));
                else if (line.StartsWith("[WARN] ", StringComparison.Ordinal)) Debug.LogWarning("Day 16: " + line.Substring(7));
            }
            if (errors > 0 || warnings > 0) Debug.Log(summary);
            else Debug.Log("Day 16: Setup OK (static checks only). Test in Play Mode.");
        }
        Repaint();
    }

    // All changes go through SerializedObject (Undo and prefab instance overrides).
    static bool Set(Object o, string name, object value, bool onlyEmpty = false)
    {
        if (o == null) return false;
        var so = new SerializedObject(o); var p = so.FindProperty(name);
        if (p == null) return false;
        if (value is Object obj && p.propertyType == SerializedPropertyType.ObjectReference)
        { if (p.objectReferenceValue == obj || (onlyEmpty && p.objectReferenceValue != null)) return false; p.objectReferenceValue = obj; }
        else if (value is bool b && p.propertyType == SerializedPropertyType.Boolean)
        { if (p.boolValue == b) return false; p.boolValue = b; }
        else if (value is int n && p.propertyType == SerializedPropertyType.Integer)
        { if (p.intValue == n) return false; p.intValue = n; }
        else if (value is float f && p.propertyType == SerializedPropertyType.Float)
        { if (Mathf.Approximately(p.floatValue, f)) return false; p.floatValue = f; }
        else if (value is Vector2Int v && p.propertyType == SerializedPropertyType.Vector2Int)
        { if (p.vector2IntValue == v) return false; p.vector2IntValue = v; }
        else return false;
        return so.ApplyModifiedProperties();
    }

    void Apply()
    {
        if (!EditingLevel) return;
        if (!EditorUtility.DisplayDialog("Day 16", "Apply only the selected scene fixes? Existing save files and source scripts are not changed. You can Undo before saving.", "Apply", "Cancel")) return;
        var all = Scripts(SceneObjects());
        Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("REFACTORY Day 16 Polish");
        int changes = 0;
        if (hideFrames)
        {
            foreach (var v in OfType(all, "RefactoryMachineVisualV030"))
            {
                var frame = Ref(v, "frame") as SpriteRenderer;
                // Only touch the exact Day 6 child, never the original machine renderer.
                if (frame == null || frame.transform.parent != v.transform || frame.name != "V030_MachineFrame" || !frame.enabled) continue;
                Undo.RecordObject(frame, "Hide oversized Day 6 frame"); frame.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(frame); EditorUtility.SetDirty(frame); changes++;
            }
        }
        if (repairCamera)
        {
            var stats = Single(all, "PlayerStats"); var cam = Single(all, "CameraFollow");
            var run = Single(all, "RunManager"); var dungeon = Single(all, "DungeonGenerator");
            if (stats != null && cam != null)
            {
                if (Set(cam, "target", stats.transform, true)) changes++;
                if (Ref(cam, "target") == stats.transform)
                {
                    if (Set(run, "cameraFollow", cam, true)) changes++;
                    if (Set(dungeon, "cameraFollow", cam, true)) changes++;
                    if (Set(cam, "snapAfterTeleport", true)) changes++;
                    if (Set(cam, "releaseStaleBounds", true)) changes++;
                }
            }
        }
        if (reduceDecals)
        {
            var art = Single(all, "RefactoryDungeonArtV030");
            var density = Field(art, "decalDensity");
            if (density != null && density.propertyType == SerializedPropertyType.Float && density.floatValue > 0.035f && Set(art, "decalDensity", 0.035f)) changes++;
            var count = Field(art, "maxDecalsPerRoom");
            if (count != null && count.propertyType == SerializedPropertyType.Integer && count.intValue > 12 && Set(art, "maxDecalsPerRoom", 12)) changes++;
        }
        if (useBalance)
        {
            var dungeon = Single(all, "DungeonGenerator");
            if (dungeon != null)
            {
                var values = new Dictionary<string, object> { {"roomCount",10}, {"extraRoomsPerRun",1}, {"maxTotalRooms",16}, {"enemiesPerRoom",new Vector2Int(2,4)}, {"maxEnemiesPerRoom",10}, {"eliteChanceIncreasePerRun",0.03f} };
                bool compatible = values.All(pair => { var p = Field(dungeon, pair.Key); return p != null && ((pair.Value is int && p.propertyType == SerializedPropertyType.Integer) || (pair.Value is float && p.propertyType == SerializedPropertyType.Float) || (pair.Value is Vector2Int && p.propertyType == SerializedPropertyType.Vector2Int)); });
                if (compatible) foreach (var pair in values) { if (Set(dungeon, pair.Key, pair.Value)) changes++; }
                else Debug.LogWarning("Day 16: Balance profile skipped because DungeonGenerator fields differ.");
            }
            else Debug.LogWarning("Day 16: Balance profile skipped: expected one DungeonGenerator.");
        }
        Undo.CollapseUndoOperations(group);
        if (changes > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Day 16: Applied " + changes + " scene changes. Save LevelScene after review.");
        Audit(true);
    }
}
#endif
