using UnityEngine;
using UnityEngine.InputSystem;

// One use per generated room. Floor markings never block movement.
public sealed class DungeonRuneStation : MonoBehaviour
{
    Room room;
    bool used;
    FactoryWeapons.WeaponType prototype;
    PlayerStats player;
    SpriteRenderer visual;
    Color readyColor;
    string feedback;
    float feedbackUntil, nextSearch;
    public bool IsUsed => used;

    public void Setup(Room owner, DungeonRoomKind kind)
    {
        room = owner;
        prototype = kind == DungeonRoomKind.Rest || kind == DungeonRoomKind.Treasure ? FactoryWeapons.WeaponType.ScrapShotgun
            : kind == DungeonRoomKind.Supply || kind == DungeonRoomKind.Maze || kind == DungeonRoomKind.Ruins ? FactoryWeapons.WeaponType.CrystalRifle : FactoryWeapons.WeaponType.FurnaceCannon;
        visual = GetComponent<SpriteRenderer>();
        readyColor = visual.color;
    }

    void Update()
    {
        if (player == null && Time.time >= nextSearch)
        {
            nextSearch = Time.time + 1f;
            var target = GameObject.FindGameObjectWithTag("Player");
            if (target != null) player = target.GetComponent<PlayerStats>();
        }
        if (visual != null)
            visual.color = used ? new Color(0.25f, 0.3f, 0.32f, 0.55f)
                : room != null && room.IsCleared ? readyColor : readyColor * 0.55f;
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            TryUse(player);
    }

    bool InReach(PlayerStats target)
    {
        if (target == null || target.IsDead || room == null || !room.HasEntered) return false;
        if (Vector2.Distance(target.transform.position, transform.position) > 1.5f) return false;
        foreach (var hit in Physics2D.LinecastAll(transform.position, target.transform.position))
            if (!hit.collider.isTrigger && !hit.transform.IsChildOf(target.transform)) return false;
        return true;
    }

    public bool TryUse(PlayerStats target)
    {
        if (used || !RefactoryUILayout.CanDraw(this) || !InReach(target) || !room.IsCleared) return false;
        if (!FactoryPrototypeResearch.IsUnlocked(prototype))
        {
            feedback = Loc.T("Najprv vyskumaj vo factory"); feedbackUntil = Time.time + 3f; return false;
        }
        var weapons = target.GetComponent<FactoryWeapons>();
        if (weapons == null || !weapons.IssuePrototype(prototype))
        { feedback = Loc.T("Tento prototyp uz mas alebo nie je dostupny"); feedbackUntil = Time.time + 3f; return false; }
        feedback = Loc.T("Prototyp do konca vypravy");
        used = true;
        feedbackUntil = Time.time + 3f;
        return true;
    }

    void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this) || !InReach(player) || Camera.main == null) return;
        var point = Camera.main.WorldToScreenPoint(transform.position);
        if (point.z <= 0) return;
        string label = Time.time < feedbackUntil ? feedback : used ? Loc.T("Stanica vycerpana")
            : !room.IsCleared ? Loc.T("Najprv poraz nepriatelov")
            : !FactoryPrototypeResearch.IsUnlocked(prototype) ? FactoryWeapons.WeaponName(prototype) + Loc.T(" - vyskum vo factory")
            : "[F] " + FactoryWeapons.WeaponName(prototype) + Loc.T(" (vyprava)");
        using (RefactoryUILayout.Begin(this))
        {
            float x = point.x / RefactoryUILayout.Scale;
            float y = (Screen.height - point.y) / RefactoryUILayout.Scale;
            GUI.Box(new Rect(Mathf.Clamp(x - 135, 0, RefactoryUILayout.Width - 270),
                Mathf.Clamp(y + 28, 0, RefactoryUILayout.Height - 32), 270, 30), label);
        }
    }
}
