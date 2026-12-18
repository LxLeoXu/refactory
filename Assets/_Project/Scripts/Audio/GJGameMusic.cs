using UnityEngine;

// Originalne hudobne loopy: Base / Dungeon / Boss.
// NemenÃ­ existujuce komponenty hraca ani dungeonu.
[DisallowMultipleComponent]
public partial class GJGameMusic : MonoBehaviour
{
    public enum MusicArea { Base, Dungeon, Boss }

    [Header("Hudba")]
    public AudioClip baseMusic;
    public AudioClip dungeonMusic;
    public AudioClip bossMusic;

    [Header("Nastavenia")]
    [Range(0f, 1f)] public float volume = 0.32f;
    [Min(0.05f)] public float crossfadeSeconds = 1.0f;
    public bool autoDetectRoom = true;
    public bool persistBetweenScenes = true;

    private static GJGameMusic instance;
    private AudioSource first;
    private AudioSource second;
    private AudioSource current;
    private Transform player;
    private float nextCheck;
    private MusicArea activeArea;
    private RunManager run;
    private float firstGain, secondGain;
    public MusicArea ActiveArea => activeArea;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        if (persistBetweenScenes) DontDestroyOnLoad(gameObject);

        first = GetComponent<AudioSource>();
        if (first == null) first = gameObject.AddComponent<AudioSource>();
        second = gameObject.AddComponent<AudioSource>();
        Configure(first);
        Configure(second);
        InitSound();
    }

    static void Configure(AudioSource source)
    {
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;  // 2D hudba, nezavisi od vzdialenosti
        source.volume = 0f;
    }

    void Start()
    {
        if(!menu)ChangeMusic(MusicArea.Base);
    }

    void Update()
    {
        if(!MixSound())return;
        if (!menu && autoDetectRoom && Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 0.35f;
            DetectRoom();
        }

        float step = Time.unscaledDeltaTime /
                     Mathf.Max(0.05f, crossfadeSeconds);
        if (first != null) Fade(first, ref firstGain, step);
        if (second != null) Fade(second, ref secondGain, step);
    }

    void Fade(AudioSource source, ref float gain, float step)
    {
        gain = Mathf.MoveTowards(gain, source == current ? 1f : 0f, step);
        source.volume = gain * Mathf.Clamp01(volume) * PolishOptions.Gain(1);
        if (source != current && source.isPlaying && gain <= 0.0001f) source.Stop();
    }

    void DetectRoom()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found != null) player = found.transform;
        }

        if (player == null)
        {
            ChangeMusic(MusicArea.Base);
            return;
        }

        if(run == null) run = FindFirstObjectByType<RunManager>();
        if(run != null)
        {
            // Door thresholds are outside Room's entry trigger. A running
            // expedition remains dungeon music until RunManager ends it.
            if(!run.IsInDungeon || (run.playerStats != null && run.playerStats.IsDead))
            { ChangeMusic(MusicArea.Base); return; }
            if(run.dungeon != null)
                foreach(var room in run.dungeon.GeneratedRooms)
                    if(IsBossFight(room)) { ChangeMusic(MusicArea.Boss); return; }
            ChangeMusic(MusicArea.Dungeon); return;
        }
        // Standalone test scenes without RunManager use the entire room bounds.
        foreach(var room in FindObjectsByType<Room>(FindObjectsSortMode.None))
            if(ContainsPlayer(room))
            { ChangeMusic(IsBossFight(room) ? MusicArea.Boss : MusicArea.Dungeon); return; }
        ChangeMusic(MusicArea.Base);
    }

    bool ContainsPlayer(Room room)
    {
        if(room==null || !room.isActiveAndEnabled || player==null) return false;
        Vector2 p=room.transform.InverseTransformPoint(player.position);
        return Mathf.Abs(p.x)<=room.Size.x*0.5f && Mathf.Abs(p.y)<=room.Size.y*0.5f;
    }
    bool IsBossFight(Room room) => ContainsPlayer(room) && room.type==RoomType.Boss && room.HasEntered && !room.IsCleared;

    void ChangeMusic(MusicArea area)
    {
        activeArea=area;
        AudioClip clip=area==MusicArea.Boss ? bossMusic : area==MusicArea.Dungeon ? dungeonMusic : baseMusic;
        // Missing optional tracks fall back without restarting a playing track.
        if(clip==null) clip=dungeonMusic!=null && area==MusicArea.Boss ? dungeonMusic : baseMusic;
        if(clip==null) { current=null; return; }
        if(current!=null && current.clip==clip && current.isPlaying) return;
        // A -> B -> A during a fade: keep A's playback position and reverse fade.
        if(first.clip==clip && first.isPlaying) { current=first; return; }
        if(second.clip==clip && second.isPlaying) { current=second; return; }
        AudioSource incoming=firstGain<=secondGain ? first : second;
        incoming.Stop(); incoming.clip=clip; incoming.volume=0f;
        if(incoming==first) firstGain=0f; else secondGain=0f;
        incoming.Play(); current=incoming;
    }

    [ContextMenu("Test - Base Music")]
    public void PlayBase()
    {
        autoDetectRoom = false;
        ChangeMusic(MusicArea.Base);
    }

    [ContextMenu("Test - Dungeon Music")]
    public void PlayDungeon()
    {
        autoDetectRoom = false;
        ChangeMusic(MusicArea.Dungeon);
    }

    [ContextMenu("Test - Boss Music")]
    public void PlayBoss()
    {
        autoDetectRoom = false;
        ChangeMusic(MusicArea.Boss);
    }

    [ContextMenu("Use Automatic Room Detection")]
    public void EnableAutomaticMusic()
    {
        autoDetectRoom = true;
        nextCheck = 0f;
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded-=Loaded;
        if (instance == this) instance = null;
    }
}
