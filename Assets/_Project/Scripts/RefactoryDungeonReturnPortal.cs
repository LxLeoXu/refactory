using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Physical return portal, shown only after the boss room has been cleared.
/// Calls the EXISTING run-ending flow via a UnityEvent; it never edits loot
/// or independently teleports the player.
/// Keep this component OUTSIDE the DungeonGenerator hierarchy, because that
/// hierarchy is deleted/rebuilt whenever a new run is generated.
/// </summary>
[DisallowMultipleComponent]
public sealed class RefactoryDungeonReturnPortal : MonoBehaviour
{
    [Header("Scene references")]
    [SerializeField] private DungeonGenerator dungeonGenerator;
    [SerializeField] private Transform player;
    [SerializeField] private Sprite portalSprite;

    [Header("Interaction")]
    [SerializeField, Min(0.5f)] private float interactionDistance = 2.5f;
    [SerializeField] private bool showPrompt = true;

    [Header("Existing run system - connect RunManager.FinishRun")]
    [SerializeField] private UnityEvent onReturnToBase = new UnityEvent();

    private Room bossRoom;
    private GameObject portalVisual;
    private SpriteRenderer portalRenderer;
    private float nextScanTime;
    private bool returnRequested;
    private static Sprite fallbackSprite;

    public UnityEvent ReturnEvent => onReturnToBase;

    public void Configure(DungeonGenerator generator, Transform playerTransform, Sprite visualSprite)
    {
        dungeonGenerator = generator;
        player = playerTransform;
        if (visualSprite != null) portalSprite = visualSprite;
    }

    private void Awake()
    {
        if (dungeonGenerator == null)
            dungeonGenerator = FindFirstObjectByType<DungeonGenerator>();
        if (player == null && dungeonGenerator != null)
            player = dungeonGenerator.player;

        portalVisual = new GameObject("ReturnPortalVisual");
        portalVisual.transform.SetParent(transform, false);
        portalRenderer = portalVisual.AddComponent<SpriteRenderer>();
        portalRenderer.sprite = portalSprite != null ? portalSprite : GetFallbackSprite();
        portalRenderer.color = new Color(0.35f, 0.95f, 0.95f, 1f);
        portalRenderer.sortingOrder = 20;
        portalVisual.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
        portalVisual.SetActive(false);
    }

    float nextGlint;
        private void Update()
    {
        if (dungeonGenerator == null || player == null)
            return;

        // The procedural dungeon is rebuilt for each run. Rediscover its boss room.
        if (Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime + 0.5f;
            RefreshBossRoom();
        }

        bool unlocked = bossRoom != null && bossRoom.gameObject.activeInHierarchy &&
                        bossRoom.IsCleared;
        if (portalVisual.activeSelf != unlocked)
            portalVisual.SetActive(unlocked);

        if(unlocked && Time.time>nextGlint){nextGlint=Time.time+.72f;RefactoryCombatFeelV030.Fx(transform.position,Color.cyan,3);}
        if (!unlocked || Time.timeScale <= 0f || returnRequested)
            return;

        if ((player.position - transform.position).sqrMagnitude >
            interactionDistance * interactionDistance)
            return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            ReturnToBase();
    }

    private void RefreshBossRoom()
    {
        Room found = null;
        var rooms = dungeonGenerator.GeneratedRooms;
        if (rooms != null)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                Room room = rooms[i];
                if (room != null && room.gameObject.activeInHierarchy && room.type == RoomType.Boss)
                {
                    found = room;
                    break;
                }
            }
        }

        if (found != bossRoom)
        {
            bossRoom = found;
            returnRequested = false;
        }
        if (bossRoom != null)
        {
            // Portal appears near the room's center, once the boss is defeated.
            transform.position = bossRoom.transform.position + new Vector3(0f, bossRoom.Overmind?-3f:-1.5f, 0f);
        }
    }

    public void ReturnToBase()
    {
        if (returnRequested || bossRoom == null || !bossRoom.IsCleared)
            return;

        if (onReturnToBase == null || onReturnToBase.GetPersistentEventCount() == 0)
        {
            Debug.LogError("REFACTORY Return Portal: assign RunManager.FinishRun() in On Return To Base!", this);
            return;
        }

        returnRequested = true;
        GJGameMusic.Play(SoundCue.Portal);
        onReturnToBase.Invoke();
        if (portalVisual != null) portalVisual.SetActive(false);
        Debug.Log("REFACTORY Return Portal: requested return using the existing run manager.", this);
    }

    private void OnGUI()
    {
        if (!showPrompt || returnRequested || portalVisual == null ||
            !portalVisual.activeInHierarchy || player == null || Time.timeScale <= 0f)
            return;

        if ((player.position - transform.position).sqrMagnitude >
            interactionDistance * interactionDistance)
            return;

        const float width = 300f;
        GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height - 110f, width, 38f),
            Loc.T("[E] RETURN TO BASE"));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }

    private static Sprite GetFallbackSprite()
    {
        if (fallbackSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            fallbackSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), tex.width);
        }
        return fallbackSprite;
    }
}
