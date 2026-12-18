using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

// Day 14: observes the existing RunManager; never teleports, generates rooms,
// changes death penalties, or replaces inventory. Runtime state only.
[DisallowMultipleComponent]
public sealed class RefactoryDungeonRewardsV030 : MonoBehaviour
{
    [Header("Existing scene references")]
    public RunManager runManager;
    public DungeonGenerator dungeon;
    public PlayerStats playerStats;
    public Inventory inventory;

    [Header("Successful expedition bonus")]
    public string scrapId = "scrap";
    public string crystalId = "crystal";
    [Min(0)] public int baseScrap = 10;
    [Min(0)] public int scrapPerClearedRoom = 2;
    [Min(0)] public int bossScrap = 10;
    [Min(0)] public int bossCrystal = 2;
    [Min(0)] public int extraScrapPerDifficulty = 3;
    [Min(0)] public int extraCrystalPerDifficulty = 1;
    [Min(1)] public int maximumBonusPerItem = 200;
    [Min(1f)] public float summarySeconds = 12f;

    [Header("Runtime diagnostics")]
    [SerializeField] private bool trackingRun;
    [SerializeField] private bool bossCleared;
    [SerializeField] private int clearedRooms;
    [SerializeField] private int totalRooms;
    [SerializeField] private int successfulRuns;
    public int SuccessCount => successfulRuns;
    public event System.Action<int> ExpeditionSucceeded;
    [SerializeField] private int failedRuns;
    [SerializeField] private int pendingScrap;
    [SerializeField] private int pendingCrystal;
    [SerializeField] private string status = "Waiting for Play Mode";

    private FieldInfo stateField, snapshotField;
    private PropertyInfo stateProperty;
    private bool started, ready, died, hasSummary, summaryOpen, claiming;
    private float startedAt, hideAt, lastDuration;
    private int difficulty, lastDifficulty, lastCleared, lastTotal;
    private bool lastSuccess;
    private string lastOutcome = "", lastLoot = "", lastBonus = "", claimMessage = "";
    private Vector2 scroll;
    private readonly Dictionary<string, int> startingItems = new Dictionary<string, int>();
    private readonly Dictionary<string, int> pending = new Dictionary<string, int>(StringComparer.Ordinal);
    private readonly HashSet<int> counted = new HashSet<int>();
    private Room[] rooms = Array.Empty<Room>();
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static bool TryFindRunState(Type type, out FieldInfo field, out PropertyInfo property)
    {
        field = null;
        property = null;
        if (type == null) return false;
        foreach (string name in new[] { "IsInDungeon", "InDungeon", "inDungeon" })
        {
            PropertyInfo p = type.GetProperty(name, Flags);
            if (p != null && p.PropertyType == typeof(bool) && p.CanRead && p.GetIndexParameters().Length == 0)
            { property = p; return true; }
            FieldInfo f = type.GetField(name, Flags);
            if (f != null && f.FieldType == typeof(bool)) { field = f; return true; }
        }
        return false;
    }

    private bool InDungeon()
    {
        return stateProperty != null ? (bool)stateProperty.GetValue(runManager) : (bool)stateField.GetValue(runManager);
    }

    private void Start() { started = true; Initialize(); }
    private void OnEnable() { if (started) Initialize(); }

    private void Initialize()
    {
        if (runManager == null || dungeon == null || playerStats == null || inventory == null ||
            !TryFindRunState(runManager.GetType(), out stateField, out stateProperty) ||
            string.IsNullOrWhiteSpace(scrapId) || string.IsNullOrWhiteSpace(crystalId) || scrapId == crystalId)
        {
            status = "Missing references, item IDs, or compatible RunManager state";
            Debug.LogError("Day 14: " + status + ". Run Verify Setup.", this);
            enabled = false;
            return;
        }
        snapshotField = runManager.GetType().GetField("startItems", Flags);
        playerStats.OnDied -= OnPlayerDied;
        playerStats.OnDied += OnPlayerDied;
        ready = true;
        status = "Waiting for expedition";
        // If enabled during a run, do not reward an expedition we did not observe starting.
        if (InDungeon()) status = "Already in dungeon; waiting for next expedition";
        previousInDungeon = InDungeon();
    }

    private bool previousInDungeon;
    private void OnPlayerDied() { if (trackingRun) died = true; }
    private void OnDestroy() { if (playerStats != null) playerStats.OnDied -= OnPlayerDied; }
    private void OnDisable()
    {
        if (playerStats != null) playerStats.OnDied -= OnPlayerDied;
        ready = false;
        trackingRun = false;
        summaryOpen = false;
    }

    private Dictionary<string, int> ReadInventory()
    {
        var result = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in inventory.items)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) continue;
            result[item.itemId] = inventory.GetItemCount(item.itemId);
        }
        return result;
    }

    private void BeginRun()
    {
        trackingRun = true;
        died = playerStats.IsDead;
        bossCleared = false;
        counted.Clear();
        clearedRooms = 0;
        startingItems.Clear();
        // The original RunManager takes this snapshot BEFORE Generate(). Prefer it.
        var original = snapshotField != null ? snapshotField.GetValue(runManager) as IDictionary<string, int> : null;
        foreach (var pair in original ?? ReadInventory()) startingItems[pair.Key] = pair.Value;
        rooms = dungeon.GetComponentsInChildren<Room>();
        totalRooms = 0;
        foreach (Room room in rooms) if (room != null && room.type != RoomType.Start) totalRooms++;
        difficulty = Mathf.Max(1, dungeon.CurrentDungeonLevel);
        startedAt = Time.time;
        summaryOpen = false;
        status = "Expedition in progress";
        ScanRooms();
    }

    private void ScanRooms()
    {
        foreach (Room room in rooms)
        {
            if (room == null || !room.gameObject.activeInHierarchy || room.type == RoomType.Start || !room.IsCleared) continue;
            if (counted.Add(room.GetInstanceID())) clearedRooms++;
            if (room.type == RoomType.Boss) bossCleared = true;
        }
    }

    private void LateUpdate()
    {
        if (!ready || runManager == null || dungeon == null || inventory == null || playerStats == null) return;
        bool current = InDungeon();
        if (current && !previousInDungeon) BeginRun();
        if (trackingRun)
        {
            if (playerStats.IsDead) died = true;
            // RunManager normally destroys the rooms at the end of the frame. Scan
            // even on the return frame to catch the last clear before destruction.
            ScanRooms();
            if (!current) EndRun();
        }
        previousInDungeon = current;
        if (current) { summaryOpen = false; return; }
        if (summaryOpen && Time.unscaledTime >= hideAt) summaryOpen = false;
        if (!RefactoryUILayout.CanDraw(this) || Keyboard.current == null) return;
        if (hasSummary && Keyboard.current.jKey.wasPressedThisFrame)
        {
            summaryOpen = !summaryOpen;
            hideAt = float.PositiveInfinity;
        }
        if (pending.Count > 0 && Keyboard.current.kKey.wasPressedThisFrame)
        {
            ClaimPending();
            summaryOpen = true;
            hideAt = Time.unscaledTime + summarySeconds;
        }
    }

    private int Cap(long value) { return (int)Math.Min(Math.Max(0L, value), Mathf.Max(1, maximumBonusPerItem)); }
    public int QueueBoss(string id,int amount)
    {
        pending.TryGetValue(id,out int existing);
        int accepted=Math.Min(amount,int.MaxValue-existing);
        AddPending(id,accepted);
        return accepted;
    }

    private void AddPending(string id, int amount)
    {
        if (amount <= 0) return;
        pending.TryGetValue(id, out int existing);
        pending[id] = (int)Math.Min(int.MaxValue, (long)existing + amount);
    }

    private void EndRun()
    {
        // Close before granting, so repeated callbacks/frames cannot grant twice.
        trackingRun = false;
        lastSuccess = !died && bossCleared;
        lastOutcome = lastSuccess ? "EXPEDITION COMPLETE" : died ? "EXPEDITION FAILED" : "RETURN UNCONFIRMED";
        lastDuration = Mathf.Max(0f, Time.time - startedAt);
        lastDifficulty = difficulty;
        lastCleared = clearedRooms;
        lastTotal = totalRooms;
        lastLoot = FormatDelta(ReadInventory()); // AFTER original death penalty, BEFORE bonus.
        claimMessage = "";
        lastBonus = "No completion bonus.";
        if (lastSuccess)
        {
            successfulRuns++;
            ExpeditionSucceeded?.Invoke(successfulRuns);
            int scrap = Cap((long)baseScrap + bossScrap + (long)scrapPerClearedRoom * clearedRooms + (long)extraScrapPerDifficulty * (difficulty - 1));
            int crystal = Cap((long)bossCrystal + (long)extraCrystalPerDifficulty * (difficulty - 1));
            AddPending(scrapId, scrap);
            AddPending(crystalId, crystal);
            lastBonus = "+" + scrap + " " + scrapId + "   /   +" + crystal + " " + crystalId;
            ClaimPending();
        }
        else if (died) failedRuns++;
        hasSummary = true;
        summaryOpen = true;
        scroll = Vector2.zero;
        hideAt = Time.unscaledTime + Mathf.Max(1f, summarySeconds);
        status = lastOutcome;
        Debug.Log("Day 14: " + lastOutcome + "; rooms " + lastCleared + "/" + lastTotal + "; bonus " + lastBonus + "; " + claimMessage, this);
    }

    private string FormatDelta(Dictionary<string, int> current)
    {
        var keys = new SortedSet<string>(startingItems.Keys, StringComparer.Ordinal);
        keys.UnionWith(current.Keys);
        var lines = new List<string>();
        foreach (string key in keys)
        {
            startingItems.TryGetValue(key, out int before);
            current.TryGetValue(key, out int after);
            int delta = after - before;
            if (delta != 0) lines.Add((delta > 0 ? "+" : "") + delta + "  " + key);
        }
        return lines.Count == 0 ? Loc.T("No net inventory change.") : string.Join("\n", lines);
    }

    private void ClaimPending()
    {
        if (claiming || !ready || InDungeon() || playerStats.IsDead || pending.Count == 0) return;
        claiming = true;
        var received = new List<string>();
        try
        {
            foreach (string id in new List<string>(pending.Keys))
            {
                int requested = pending[id];
                int before = inventory.GetItemCount(id);
                // Ignore return type: old inventory returns void; some later versions return bool.
                try { inventory.AddItem(id, requested); }
                catch (Exception ex) { Debug.LogWarning("Day 14: Inventory.AddItem reported: " + ex.Message, this); }
                int accepted = Mathf.Clamp(inventory.GetItemCount(id) - before, 0, requested);
                if (accepted > 0) received.Add("+" + accepted + " " + id);
                if (accepted == requested) pending.Remove(id);
                else pending[id] = requested - accepted;
            }
            pending.TryGetValue(scrapId, out pendingScrap);
            pending.TryGetValue(crystalId, out pendingCrystal);
            claimMessage = received.Count == 0 ? Loc.T("No bonus accepted by inventory.") : Loc.T("Received: ") + string.Join(", ", received);
            if (pending.Count > 0) claimMessage += "\n"+pending.Count+" reward stacks waiting. Free space and press K.";
        }
        finally { claiming = false; }
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnGUI()
    {
        if (!ready || !hasSummary || !summaryOpen || previousInDungeon || !RefactoryUILayout.CanDraw(this)) return;
        float scale = Mathf.Min(1.2f, Mathf.Min(Screen.width / 700f, Screen.height / 500f));
        if (scale <= 0f) return;
        Matrix4x4 oldMatrix = GUI.matrix;
        int oldDepth = GUI.depth;
        try
        {
            GUI.depth = -110;
            // Keyboard-only, non-modal report; does not take ownership of player controls.
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 660f * scale) / 2f, 18f * scale, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Color accent = lastSuccess ? new Color(0.35f, 0.94f, 0.78f) : new Color(1f, 0.66f, 0.3f);
            var title = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold };
            title.normal.textColor = accent;
            var body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            body.normal.textColor = new Color(0.88f, 0.94f, 0.98f);
            var small = new GUIStyle(body) { fontSize = 14 };
            var heading = new GUIStyle(body) { fontStyle = FontStyle.Bold };
            Fill(new Rect(0, 0, 660, 450), new Color(0.045f, 0.075f, 0.11f, 0.98f));
            Fill(new Rect(0, 0, 660, 4), accent);
            GUI.Label(new Rect(18, 12, 620, 38), lastOutcome, title);
            int seconds = Mathf.FloorToInt(lastDuration);
            GUI.Label(new Rect(18, 54, 620, 30), Loc.T("Difficulty ") + lastDifficulty + Loc.T("   |   Rooms ") + lastCleared + "/" + lastTotal + "   |   " + (seconds / 60) + ":" + (seconds % 60).ToString("00"), body);
            Fill(new Rect(18, 91, 624, 1), new Color(0.25f, 0.36f, 0.43f));
            GUI.Label(new Rect(18, 100, 620, 27), Loc.T("NET LOOT RETAINED (before bonus)"), heading);
            float contentHeight = Mathf.Max(106f, body.CalcHeight(new GUIContent(lastLoot), 588f) + 10f);
            scroll = GUI.BeginScrollView(new Rect(18, 131, 624, 112), scroll, new Rect(0, 0, 596, contentHeight));
            GUI.Label(new Rect(4, 0, 588, contentHeight), lastLoot, body);
            GUI.EndScrollView();
            Fill(new Rect(18, 252, 624, 1), new Color(0.25f, 0.36f, 0.43f));
            GUI.Label(new Rect(18, 261, 620, 28), Loc.T("COMPLETION BONUS"), heading);
            GUI.Label(new Rect(18, 292, 620, 30), lastBonus, body);
            GUI.Label(new Rect(18, 324, 620, 70), claimMessage, small);
            GUI.Label(new Rect(18, 409, 620, 30), Loc.T("[J] Hide / reopen report    [K] Retry pending bonus at base"), small);
        }
        finally { GUI.matrix = oldMatrix; GUI.depth = oldDepth; }
    }
}
