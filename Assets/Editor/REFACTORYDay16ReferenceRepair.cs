#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Repairs the three specific Day 16 audit findings. Scene-only, no gameplay or save edits.
public static class REFACTORYDay16ReferenceRepair
{
    const string Menu = "Tools/REFACTORY/v0.3/Day 16 - Repair Storage Crafting Refinery";
    static MonoBehaviour[] All(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
        .Where(c => c != null).ToArray();
    static MonoBehaviour[] Named(MonoBehaviour[] all, string name) => all
        .Where(c => c.GetType().Name == name).ToArray();
    static MonoBehaviour One(MonoBehaviour[] all, string name)
    {
        var found = Named(all, name);
        if (found.Length == 1) return found[0];
        Debug.LogError("Day 16 repair: expected one " + name + ", found " + found.Length + ". No guess made.");
        return null;
    }

    // Preserve all non-empty references; flag mismatches rather than overwrite them.
    static bool Link(MonoBehaviour owner, string field, Object target)
    {
        if (owner == null || target == null) return false;
        var so = new SerializedObject(owner);
        var p = so.FindProperty(field);
        if (p == null || p.propertyType != SerializedPropertyType.ObjectReference)
        {
            Debug.LogError("Day 16 repair: missing/incompatible field " + owner.GetType().Name + "." + field, owner);
            return false;
        }
        if (p.objectReferenceValue == target) return true;
        if (p.objectReferenceValue != null || p.objectReferenceInstanceIDValue != 0)
        {
            Debug.LogError("Day 16 repair: existing or broken reference in " + owner.GetType().Name + "." + field + ". Inspect manually; not overwritten.", owner);
            return false;
        }
        // Validate the field type before assigning (including private serialized fields).
        var info = owner.GetType().GetField(field, System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (info == null || !info.FieldType.IsInstanceOfType(target))
        {
            Debug.LogError("Day 16 repair: incompatible target for " + owner.GetType().Name + "." + field, owner);
            return false;
        }
        Undo.RecordObject(owner, "Repair " + field);
        p.objectReferenceValue = target;
        so.ApplyModifiedProperties();
        PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
        EditorUtility.SetDirty(owner);
        Debug.Log("Day 16 repair: linked " + owner.GetType().Name + "." + field + " -> " + target.name, owner);
        return true;
    }

    static bool RepairStorage(MonoBehaviour[] all)
    {
        var storage = One(all, "RefactoryStorageV030");
        if (storage == null) return false;
        var chests = Named(storage.GetComponents<MonoBehaviour>().Where(c => c != null).ToArray(), "BaseStorageChest");
        if (chests.Length != 1)
        {
            Debug.LogError("Day 16 repair: storage must have exactly one BaseStorageChest on the same object. Found " + chests.Length, storage);
            return false;
        }
        return Link(storage, "existingStorage", chests[0]);
    }

    static bool RepairRefinery(MonoBehaviour[] all)
    {
        var refinery = One(all, "RefactoryRefineryV030");
        var stats = One(all, "PlayerStats");
        if (refinery == null || stats == null) return false;
        var inv = Named(stats.GetComponents<MonoBehaviour>().Where(c => c != null).ToArray(), "Inventory");
        if (inv.Length != 1)
        {
            Debug.LogError("Day 16 repair: expected one Inventory on PlayerStats object, found " + inv.Length, stats);
            return false;
        }
        // The Day 8 runtime uses the player transform to resolve controls and inventory.
        if (!Link(refinery, "player", stats.transform)) return false;
        return Link(refinery, "inventory", inv[0]);
    }

    static bool RepairCrafting(MonoBehaviour[] all)
    {
        var crafting = One(all, "CraftingSystem");
        if (crafting == null) return false;
        var uis = Named(all, "RefactoryCraftingUIV030");
        if (uis.Length > 1)
        {
            Debug.LogError("Day 16 repair: multiple new crafting UIs. Inspect manually; no UI changed.");
            return false;
        }
        MonoBehaviour ui = uis.FirstOrDefault();
        bool added = false;
        if (ui == null)
        {
            var types = TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .Where(t => t.Name == "RefactoryCraftingUIV030" && !t.IsAbstract && !t.ContainsGenericParameters).ToArray();
            if (types.Length != 1)
            {
                Debug.LogError("Day 16 repair: Day 7 script unavailable or ambiguous. Reimport original Day 6 + 7 package, then run this repair again.");
                return false;
            }
            ui = Undo.AddComponent(crafting.gameObject, types[0]) as MonoBehaviour;
            if (ui == null) { Debug.LogError("Day 16 repair: could not add Day 7 crafting UI.", crafting); return false; }
            added = true;
        }
        if (!Link(ui, "crafting", crafting) || !ui.isActiveAndEnabled)
        {
            if (added) Undo.DestroyObjectImmediate(ui);
            Debug.LogError("Day 16 repair: new crafting UI not ready/active; legacy UI left untouched.", crafting);
            return false;
        }
        // Match the original Day 7 installer: prevent two C-key menus, retain old component.
        foreach (var old in Named(all, "CraftingUI"))
        {
            if (!old.enabled) continue;
            Undo.RecordObject(old, "Disable legacy crafting view");
            old.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            EditorUtility.SetDirty(old);
        }
        Debug.Log("Day 16 repair: Day 7 crafting UI ready. Existing CraftingSystem preserved.", ui);
        return true;
    }

    [MenuItem(Menu)]
    public static void Repair()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.IsValid() || !scene.isLoaded ||
            scene.name != "LevelScene" || PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("Day 16 repair: open LevelScene in Edit Mode, outside Prefab Mode.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Day 16 reference repair",
            "Fill missing storage/refinery references and install Day 7 crafting UI if missing? The legacy crafting view is disabled only when the new view is ready. Save files and source scripts are not edited. Make a Git backup first.",
            "Repair", "Cancel")) return;
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("REFACTORY Day 16 Reference Repair");
        int ok = 0;
        try
        {
            var all = All(scene);
            if (RepairStorage(all)) ok++;
            if (RepairRefinery(all)) ok++;
            if (RepairCrafting(all)) ok++;
        }
        finally
        {
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        Debug.Log("Day 16 repair: " + ok + "/3 checks repaired or already correct. Run Day 16 Verify Setup, then save and test F, C, R in Play Mode.");
    }
}
#endif
