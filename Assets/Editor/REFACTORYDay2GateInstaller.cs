#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

public static class REFACTORYDay2GateInstaller
{
    private const string GateSpritePath = "Assets/_Project/Art/Textures/DungeonGate.png";

    [MenuItem("Tools/REFACTORY/v0.3/Day 2+3 - Install Dungeon Gate")]
    private static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Exit Play Mode before installing the gate.", "OK");
            return;
        }

        GameObject baseRoom = GameObject.Find("BaseRoom");
        DungeonGenerator generator = UnityEngine.Object.FindFirstObjectByType<DungeonGenerator>();
        if (baseRoom == null || generator == null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Open LevelScene. BaseRoom and DungeonGenerator must exist.", "OK");
            return;
        }

        Transform baseSpawn = baseRoom.transform.Find("BaseSpawn");
        if (baseSpawn == null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Missing BaseRoom/BaseSpawn. No changes were made.", "OK");
            return;
        }
        if (generator.player == null)
        {
            EditorUtility.DisplayDialog("REFACTORY", "Assign DungeonGenerator > Player before running the installer.", "OK");
            return;
        }

        Transform gateTransform = baseRoom.transform.Find("DungeonEntrance");
        GameObject gate;
        bool created = gateTransform == null;
        if (created)
        {
            gate = new GameObject("DungeonEntrance");
            Undo.RegisterCreatedObjectUndo(gate, "Create Dungeon Entrance");
            Undo.SetTransformParent(gate.transform, baseRoom.transform, "Parent Dungeon Entrance");

            // Place just above the south wall when it is present.
            Transform southWall = baseRoom.transform.Find("BaseGeometry/Wall_S");
            Vector3 position = baseSpawn.position + Vector3.down * 3f;
            if (southWall != null)
                position = new Vector3(baseSpawn.position.x, southWall.position.y + 2f, baseSpawn.position.z);
            gate.transform.position = position;
        }
        else
        {
            gate = gateTransform.gameObject;
            Undo.RecordObject(gate.transform, "Configure Dungeon Entrance");
        }

        RefactoryPhysicalDungeonGate entrance = gate.GetComponent<RefactoryPhysicalDungeonGate>();
        if (entrance == null)
            entrance = Undo.AddComponent<RefactoryPhysicalDungeonGate>(gate);
        Undo.RecordObject(entrance, "Configure Dungeon Entrance");
        entrance.Configure(generator, generator.player, baseSpawn);

        SpriteRenderer spriteRenderer = gate.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = Undo.AddComponent<SpriteRenderer>(gate);
        // The PNG may have just arrived from the ZIP as a Default texture.
        // Import it as a 2D sprite automatically (no unsupported spriteMeshType API).
        TextureImporter importer = AssetImporter.GetAtPath(GateSpritePath) as TextureImporter;
        if (importer != null)
        {
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spritePixelsPerUnit != 16f ||
                importer.filterMode != FilterMode.Point ||
                importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
        Sprite gateSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GateSpritePath);
        if (gateSprite != null)
        {
            Undo.RecordObject(spriteRenderer, "Assign Gate Art");
            spriteRenderer.sprite = gateSprite;
            spriteRenderer.sortingOrder = 20;
        }
        else
        {
            Debug.LogWarning("REFACTORY: Missing gate art at " + GateSpritePath + ". Extract the ZIP including the PNG.");
        }

        Undo.RecordObject(generator, "Disable Dungeon Auto Generation");
        generator.generateOnStart = false;
        EditorUtility.SetDirty(generator);

        // If a public RunManager.StartRun() exists, preserve its full expedition flow.
        bool linked = false;
        if (entrance.EnterDungeonEvent.GetPersistentEventCount() == 0)
        {
            MonoBehaviour[] behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null || behaviour.GetType().Name != "RunManager") continue;
                MethodInfo startRun = behaviour.GetType().GetMethod("StartRun",
                    BindingFlags.Instance | BindingFlags.Public,
                    null, Type.EmptyTypes, null);
                if (startRun == null || startRun.ReturnType != typeof(void)) continue;

                try
                {
                    var callback = Delegate.CreateDelegate(typeof(UnityAction), behaviour, startRun, false)
                        as UnityAction;
                    if (callback == null) continue;
                    UnityEventTools.AddPersistentListener(entrance.EnterDungeonEvent, callback);
                    linked = true;
                    break;
                }
                catch (ArgumentException) { /* allow manual binding below */ }
            }
        }
        else linked = true;

        EditorUtility.SetDirty(entrance);
        EditorUtility.SetDirty(gate);
        EditorSceneManager.MarkSceneDirty(gate.scene);
        Selection.activeGameObject = gate;

        Debug.Log("REFACTORY dungeon gate " + (created ? "created" : "updated") + ". " +
                  (linked ? "RunManager.StartRun event connected (or previously configured)." :
                   "WARNING: RunManager not auto-connected; link it in On Enter Dungeon to preserve existing run progression."), gate);
        EditorUtility.DisplayDialog("REFACTORY Dungeon Gate",
            "Gate installed! Move it to the desired spot inside the base and test E.\n\n" +
            (linked ? "RunManager event: configured." :
             "IMPORTANT: Connect RunManager -> StartRun() in the gate's On Enter Dungeon event when available."),
            "OK");
    }
}
#endif
