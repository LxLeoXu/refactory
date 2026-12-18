using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Physical base gate. It calls the existing RunManager's start flow when assigned,
/// or DungeonGenerator.Generate() as a standalone fallback.
/// No changes to DungeonGenerator.cs are required.
/// </summary>
[DisallowMultipleComponent]
public sealed class RefactoryPhysicalDungeonGate : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DungeonGenerator dungeonGenerator;
    [SerializeField] private Transform player;
    [SerializeField] private Transform baseSpawn;

    [Header("Interaction")]
    [SerializeField, Min(0.5f)] private float interactDistance = 2.5f;
    [SerializeField] private bool placePlayerAtBaseOnStart = true;
    [SerializeField] private bool showInteractionPrompt = true;

    [Header("Existing run system (recommended)")]
    [Tooltip("Assign RunManager.StartRun() here, when available. If empty, call DungeonGenerator.Generate() directly.")]
    [SerializeField] private UnityEvent onEnterDungeon = new UnityEvent();

    private bool entering;
    DungeonBiomes biomes;

    // Allows the editor installer to configure references without reflection.
    public void Configure(DungeonGenerator generator, Transform playerTransform, Transform spawn)
    {
        dungeonGenerator = generator;
        player = playerTransform;
        baseSpawn = spawn;
    }

    public UnityEvent EnterDungeonEvent => onEnterDungeon;

    private void Awake()
    {
        if (dungeonGenerator == null)
            dungeonGenerator = FindFirstObjectByType<DungeonGenerator>();

        if (player == null && dungeonGenerator != null)
            player = dungeonGenerator.player;

        // All scene-object Awake methods finish before DungeonGenerator.Start().
        // This prevents the dungeon from spawning / teleporting the player immediately.
        if (dungeonGenerator != null)
        {
            dungeonGenerator.generateOnStart = false;
            biomes=dungeonGenerator.GetComponent<DungeonBiomes>();
        }
    }

    private void Start()
    {
        if (!placePlayerAtBaseOnStart || player == null || baseSpawn == null)
            return;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = baseSpawn.position;
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            player.position = baseSpawn.position;
        }
        Physics2D.SyncTransforms();
    }

    private void Update()
    {
        if (player == null || Time.timeScale <= 0f)
            return;

        bool near = (player.position - transform.position).sqrMagnitude <=
                    interactDistance * interactDistance;

        // Once the player has left the gate, allow interaction on the next visit.
        if (!near)
        {
            entering = false;
            return;
        }

        if(entering && biomes && !biomes.Choosing && biomes.run && !biomes.run.IsInDungeon)entering=false;
        if(!RefactoryUILayout.CanDraw(this))return;
        if (entering || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        EnterDungeon();
    }

    public void EnterDungeon()
    {
        if (entering) return;
        if (dungeonGenerator == null)
        {
            Debug.LogError("RefactoryPhysicalDungeonGate: DungeonGenerator reference is missing.", this);
            return;
        }

        entering = true;
        if (onEnterDungeon != null && onEnterDungeon.GetPersistentEventCount() > 0)
        {
            // Preferred: existing RunManager.StartRun() (which calls Generate()).
            // Never call Generate() again here, or the dungeon would be generated twice.
            onEnterDungeon.Invoke();
            Debug.Log("RefactoryPhysicalDungeonGate: started the existing RunManager flow.", this);
        }
        else if(biomes && biomes.run)biomes.run.StartRun();
        else
        {
            // Fallback useful for a standalone dungeon test, but may bypass run bookkeeping.
            dungeonGenerator.Generate();
            Debug.LogWarning("RefactoryPhysicalDungeonGate: generated dungeon directly. For full run progression, assign RunManager.StartRun in On Enter Dungeon.", this);
        }
    }

    public void ResetGate()
    {
        entering = false;
    }

    private void OnGUI()
    {
        if (!RefactoryUILayout.CanDraw(this) || !showInteractionPrompt || player == null || entering || Time.timeScale <= 0f)
            return;

        if ((player.position - transform.position).sqrMagnitude > interactDistance * interactDistance)
            return;

        const float width = 300f;
        var rect = new Rect((Screen.width - width) / 2f, Screen.height - 110f, width, 38f);
        GUI.Box(rect, Loc.T("[E] ENTER DUNGEON"));
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.6f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}
