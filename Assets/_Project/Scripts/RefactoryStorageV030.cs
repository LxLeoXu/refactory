using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// REFACTORY v0.3 Day 5: quality-of-life layer for EXISTING BaseStorageChest.
// This component uses the old chest's StoredStack list and Deposit/Withdraw methods.
// Never add a second BaseStorageChest component. Attach this to the existing chest.
[DisallowMultipleComponent]
public sealed class RefactoryStorageV030 : MonoBehaviour
{
    [Header("Existing components")]
    [SerializeField] private BaseStorageChest existingStorage;
    [SerializeField] private Transform player;
    [SerializeField] private Inventory inventory;

    [Header("Interaction")]
    [Min(0.5f)] [SerializeField] private float interactionRange = 2.5f;
    [SerializeField] private bool disableOldStorageUI = true;

    private PlayerController controller;
    private bool controllerWasEnabled;
    private bool open;
    private int selected;
    private Vector2 scroll;
    private float nextReferenceSearch;
    private string feedback = "";
    private float feedbackUntil;

    public BaseStorageChest Storage => existingStorage != null ? existingStorage : GetComponent<BaseStorageChest>();
    public bool DisablesLegacyUI => disableOldStorageUI;

    private void OnEnable() => RefactoryUILayout.RegisterModal(this, () => open);

    private void Awake()
    {
        if (existingStorage == null)
            existingStorage = GetComponent<BaseStorageChest>();

        // Prevent two scripts listening for F and drawing overlapping storage windows.
        if (existingStorage != null && disableOldStorageUI)
            existingStorage.enabled = false;
    }

    private void Start()
    {
        ResolveReferences();
        if (existingStorage == null)
            Debug.LogError("RefactoryStorageV030: The existing BaseStorageChest component is missing.", this);
    }

    private void ResolveReferences()
    {
        if (existingStorage != null)
        {
            if (player == null && existingStorage.player != null)
                player = existingStorage.player;
            if (inventory == null && existingStorage.inventory != null)
                inventory = existingStorage.inventory;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
        {
            if (inventory == null)
                inventory = player.GetComponent<Inventory>();
            if (controller == null)
                controller = player.GetComponent<PlayerController>();
        }

        // The disabled legacy component still retains all original serialized data.
        if (existingStorage != null)
        {
            existingStorage.player = player;
            existingStorage.inventory = inventory;
        }
    }

    private bool IsNear()
    {
        if (player == null) return false;
        Vector2 delta = (Vector2)player.position - (Vector2)transform.position;
        return delta.sqrMagnitude <= interactionRange * interactionRange;
    }

    private void Update()
    {
        if (existingStorage == null) return;

        if (player == null || inventory == null)
        {
            if (Time.unscaledTime >= nextReferenceSearch)
            {
                nextReferenceSearch = Time.unscaledTime + 1.5f;
                ResolveReferences();
            }
            return;
        }

        // Another menu (for example Pause) should take priority.
        if (Time.timeScale == 0f)
        {
            if (open) SetOpen(false);
            return;
        }

        if (!IsNear())
        {
            if (open) SetOpen(false);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !RefactoryUILayout.CanDraw(this) || FactoryAutomationPanel.HandlesInput) return;
        if (open && keyboard.escapeKey.wasPressedThisFrame)
        {
            SetOpen(false);
            return;
        }

        // F is intentional: E is used by the dungeon gate and loot chests.
        if (keyboard.fKey.wasPressedThisFrame)
        {
            SetOpen(!open);
            return;
        }
        if (!open) return;

        List<string> ids = VisibleIds();
        if (ids.Count == 0) return;
        selected = Mathf.Clamp(selected, 0, ids.Count - 1);

        if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            selected = (selected - 1 + ids.Count) % ids.Count;
        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            selected = (selected + 1) % ids.Count;

        bool all = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (keyboard.aKey.wasPressedThisFrame)
            Deposit(ids[selected], all ? int.MaxValue : 1);
        if (keyboard.dKey.wasPressedThisFrame)
            Withdraw(ids[selected], all ? int.MaxValue : 1);
    }

    private void SetOpen(bool value)
    {
        if (open == value) return;
        open = value;

        if (open)
        {
            if (controller != null)
            {
                controllerWasEnabled = controller.enabled;
                controller.enabled = false;
            }
            if (player != null)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }
        }
        else if (controller != null && controllerWasEnabled)
        {
            PlayerStats stats = player != null ? player.GetComponent<PlayerStats>() : null;
            if (stats == null || !stats.IsDead)
                controller.enabled = true;
            controllerWasEnabled = false;
        }
    }

    private void OnDisable()
    {
        if (open) SetOpen(false);
    }

    private List<string> VisibleIds()
    {
        HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
        if (inventory != null && inventory.items != null)
        {
            foreach (Inventory.InventoryItem item in inventory.items)
            {
                if (item != null && item.amount > 0 && !string.IsNullOrEmpty(item.itemId))
                    unique.Add(item.itemId);
            }
        }
        if (existingStorage != null && existingStorage.storedItems != null)
        {
            foreach (BaseStorageChest.StoredStack item in existingStorage.storedItems)
            {
                if (item != null && item.amount > 0 && !string.IsNullOrEmpty(item.itemId))
                    unique.Add(item.itemId);
            }
        }
        List<string> result = new List<string>(unique);
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private void ShowFeedback(string message)
    {
        feedback = message;
        feedbackUntil = Time.unscaledTime + 2.5f;
    }

    private void Deposit(string id, int quantity)
    {
        int moved = existingStorage.Deposit(id, quantity);
        ShowFeedback(moved > 0 ? "Stored " + moved + " x " + id : "Nothing available to store: " + id);
    }

    private void Withdraw(string id, int quantity)
    {
        int moved = existingStorage.Withdraw(id, quantity);
        ShowFeedback(moved > 0 ? "Withdrawn " + moved + " x " + id : "Nothing available to withdraw: " + id);
    }

    private void DepositEverything()
    {
        if (inventory == null) return;

        // Snapshot first; Deposit() mutates inventory.items.
        List<string> ids = VisibleIds();
        int movedTotal = 0;
        foreach (string id in ids)
            movedTotal += existingStorage.Deposit(id, int.MaxValue);

        ShowFeedback(movedTotal > 0 ? "Stored " + movedTotal + " items in total." : "Your backpack is empty.");
    }

    private void OnGUI()
    {
        if (existingStorage == null || inventory == null || !IsNear() || !RefactoryUILayout.CanDraw(this))
            return;

        if (!open)
        {
            GUI.Box(new Rect(12f, Screen.height - 65f, 245f, 36f), Loc.T("[F] OPEN BASE STORAGE"));
            return;
        }

        float width = Mathf.Min(730f, Mathf.Max(250f, Screen.width - 24f));
        float height = Mathf.Min(545f, Mathf.Max(220f, Screen.height - 24f));
        Rect area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
        GUILayout.BeginArea(area, GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("BASE STORAGE") + "  /  REFACTORY v" + Application.version, GUILayout.ExpandWidth(true));
        if (GUILayout.Button(Loc.T("CLOSE [F]"), GUILayout.Width(110f)))
            SetOpen(false);
        GUILayout.EndHorizontal();

        GUILayout.Space(5f);
        GUILayout.Label(Loc.T("W/S: select  |  A: deposit 1  |  D: withdraw 1  |  SHIFT+A/D: all"));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Loc.T("DEPOSIT EVERYTHING"), GUILayout.Height(35f)))
            DepositEverything();
        GUILayout.EndHorizontal();

        if (Time.unscaledTime < feedbackUntil)
            GUILayout.Label(feedback);
        else
            GUILayout.Label(Loc.T("Backpack = carried resources  /  Storage = safe resources at base"));

        List<string> ids = VisibleIds();
        if (ids.Count == 0)
        {
            GUILayout.Space(16f);
            GUILayout.Label(Loc.T("Storage is empty. Bring resources back from the dungeon."));
        }
        else
        {
            selected = Mathf.Clamp(selected, 0, ids.Count - 1);
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button((i == selected ? "> " : "  ") + ItemDatabase.DisplayName(id), GUILayout.ExpandWidth(true)))
                    selected = i;
                GUILayout.Label(Loc.T("Bag: ") + inventory.GetItemCount(id) + Loc.T("   Storage: ") + existingStorage.GetStoredCount(id), GUILayout.Width(190f));
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.T("Deposit 1"))) Deposit(id, 1);
                if (GUILayout.Button(Loc.T("Deposit all"))) Deposit(id, int.MaxValue);
                if (GUILayout.Button(Loc.T("Withdraw 1"))) Withdraw(id, 1);
                if (GUILayout.Button(Loc.T("Withdraw all"))) Withdraw(id, int.MaxValue);
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
        }
        GUILayout.EndArea();
    }
}
