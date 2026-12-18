using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;

// Visual-only. Does not change health, damage, movement, input, loot or timeScale.
[DisallowMultipleComponent]
[DefaultExecutionOrder(800)]
public class RefactoryCombatFeelV030 : MonoBehaviour
{
    [Header("Feedback")]
    public bool damageNumbers = true;
    public bool impactSparks = true;
    public bool dashBurst = true;
    public bool fallbackDashTrail = true;
    [Tooltip("Uses the existing CameraFollow.Shake. Off by default.")]
    public bool cameraShake = false;
    [Range(0f, 0.25f)] public float shakeMagnitude = 0.08f;
    [Range(0.1f, 0.6f)] public float scanInterval = 0.2f;
    [Range(0.1f, 2f)] public float minimumPlayerDamage = 1f;
    [Range(1f, 8f)] public float numberFontSize = 3.5f;
    [Range(16, 200)] public int maxLiveEffects = 96;
    public TMP_FontAsset numberFont;
    [Header("Play Mode diagnostics")]
    [SerializeField] int trackedActors;
    [SerializeField] int hitFeedbackCount;
    [SerializeField] int dashFeedbackCount;
    [SerializeField] int liveEffects;

    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static RefactoryCombatFeelV030 instance;
    static readonly string[] HealthNames = { "CurrentHealth", "currentHealth", "Health", "health", "CurrentHP", "currentHP", "hp" };
    static readonly string[] DashNames = { "IsDashing", "isDashing" };
    readonly Dictionary<Type, MemberInfo> healthMembers = new();
    readonly Dictionary<MonoBehaviour, Actor> actors = new();
    readonly List<MonoBehaviour> remove = new();
    readonly List<Effect> effects = new();
    MonoBehaviour playerController;
    MemberInfo dashMember, oldTrailMember;
    bool wasDashing, warnedFont;
    float nextScan, nextGhost, nextShake;
    Texture2D pixelTexture;
    Sprite pixelSprite;
    Transform fxRoot;

    sealed class Actor
    {
        public MemberInfo health;
        public float previous, pending;
        public bool player;
    }
    struct Effect
    {
        public GameObject go;
        public SpriteRenderer sprite;
        public TextMeshPro text;
        public Vector3 velocity;
        public Color color;
        public float age, duration;
    }

    void OnEnable()
    {
        if (instance != null && instance != this)
        {
            Debug.LogWarning("Day 13: duplicate controller disabled.", this);
            enabled = false;
            return;
        }
        instance = this;
        nextScan = 0f;
        wasDashing = false;
        nextGhost = nextShake = 0f;
    }

    void OnDisable()
    {
        if (instance == this) instance = null;
        foreach (Effect e in effects) if (e.go != null) Destroy(e.go);
        effects.Clear();
        actors.Clear();
        playerController = null;
        dashMember = oldTrailMember = null;
        trackedActors = liveEffects = 0;
    }

    void OnDestroy()
    {
        if (pixelSprite != null) Destroy(pixelSprite);
        if (pixelTexture != null) Destroy(pixelTexture);
        if (fxRoot != null) Destroy(fxRoot.gameObject);
    }

    void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;
        if (playerController == null && Time.time >= nextScan)
        {
            nextScan = Time.time + Mathf.Max(0.1f, scanInterval);
            Scan();
        }
        remove.Clear();
        foreach (var pair in actors)
        {
            MonoBehaviour source = pair.Key;
            if (source == null || !source.isActiveAndEnabled)
            {
                remove.Add(source);
                continue;
            }
            Actor actor = pair.Value;
            float now=((PlayerStats)source).Health;
            if (now > actor.previous) actor.pending = 0f;
            float lost = Mathf.Max(0f, actor.previous - Mathf.Max(0f, now));
            actor.previous = Mathf.Max(0f, now);
            if (lost <= 0f) continue;
            if (actor.player)
            {
                // Hunger can cause tiny HP changes every frame; aggregate instead of spamming.
                actor.pending += lost;
                if (actor.pending < Mathf.Max(0.1f, minimumPlayerDamage) && now > 0f) continue;
                float total = actor.pending;
                actor.pending = 0f;
                ShowHit(source.transform, total, true, lost >= 1f);
            }
            else ShowHit(source.transform, lost, false, true);
        }
        foreach (MonoBehaviour source in remove) actors.Remove(source);
        trackedActors = actors.Count;
        UpdateDash();
        UpdateEffects(Time.deltaTime);
    }

    void Scan()
    {
        if (playerController != null && !playerController.isActiveAndEnabled)
        { playerController = null; dashMember = oldTrailMember = null; wasDashing = false; }
        var pc=FindFirstObjectByType<PlayerController>();
        if(!pc)return;
        playerController=pc;
        dashMember=FindMember(pc.GetType(),DashNames,false);
        oldTrailMember=FindMember(pc.GetType(),new[]{"enableDashTrail"},false);
        if(pc.TryGetComponent<PlayerStats>(out var stats) && !actors.ContainsKey(stats))Register(stats,true);
    }

    Actor Register(MonoBehaviour source, bool player)
    {
        Type type = source.GetType();
        if (!healthMembers.TryGetValue(type, out MemberInfo member))
        {
            member = FindMember(type, HealthNames, true);
            healthMembers[type] = member;
            if (member == null) Debug.LogWarning("Day 13: no supported health member on " + type.Name, this);
        }
        if (!ReadNumber(source, member, out float hp)) return null;
        Actor actor = new Actor { health = member, previous = Mathf.Max(0f, hp), player = player };
        actors[source] = actor;
        return actor;
    }

    static MemberInfo FindMember(Type type, string[] names, bool numeric)
    {
        foreach (string name in names)
        {
            PropertyInfo p = type.GetProperty(name, Flags);
            if (p != null && p.CanRead && p.GetIndexParameters().Length == 0 && ValidType(p.PropertyType, numeric)) return p;
            FieldInfo f = type.GetField(name, Flags);
            if (f != null && ValidType(f.FieldType, numeric)) return f;
        }
        return null;
    }
    static bool ValidType(Type t, bool numeric) => numeric ? (t == typeof(float) || t == typeof(int) || t == typeof(double)) : t == typeof(bool);
    static object Read(MonoBehaviour source, MemberInfo member)
    {
        if (source == null || member == null) return null;
        try
        {
            if (member is PropertyInfo p) return p.GetValue(source);
            if (member is FieldInfo f) return f.GetValue(source);
        }
        catch (Exception) { }
        return null;
    }
    static bool ReadNumber(MonoBehaviour source, MemberInfo member, out float value)
    {
        object result = Read(source, member);
        value = result is float f ? f : result is int i ? i : result is double d ? (float)d : 0f;
        return result != null && !float.IsNaN(value) && !float.IsInfinity(value);
    }
    static bool ReadBool(MonoBehaviour source, MemberInfo member) => Read(source, member) is bool b && b;

    // OPTIONAL integration: call once AFTER subtracting actual HP, BEFORE Destroy.
    // Prevents missing a hit on an enemy that is destroyed before the next observation.
    // Updates the polling baseline so the same damage is not shown twice.
    public static void ReportEnemyHit(MonoBehaviour enemy, float actualDamage)
    {
        var self = instance;
        if (self == null || enemy == null || actualDamage <= 0f || float.IsNaN(actualDamage) || float.IsInfinity(actualDamage)) return;
        if (enemy.gameObject.scene != self.gameObject.scene) return;
        self.ShowHit(enemy.transform, actualDamage, false, true);
    }

    void ShowHit(Transform target, float amount, bool player, bool strong)
    {
        hitFeedbackCount++;
        SpriteRenderer source = target.GetComponentInChildren<SpriteRenderer>();
        Color color = player ? new Color(1f, 0.48f, 0.36f) : new Color(1f, 0.81f, 0.32f);
        Vector3 pos = source != null ? source.bounds.center : target.position;
        if(player)GJGameMusic.Play(SoundCue.Damage);
        if (damageNumbers) Number(pos + Vector3.up * (source != null ? source.bounds.extents.y + 0.15f : 0.6f), amount, color, source);
        if (impactSparks && strong) Burst(pos, color, source, 4);
        if (PolishOptions.Shake && cameraShake && strong && Time.time >= nextShake)
        {
            Camera cam = Camera.main;
            CameraFollow follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (follow != null && follow.isActiveAndEnabled)
            {
                follow.Shake(0.09f, shakeMagnitude*(player?1f:.48f));
                nextShake = Time.time + .32f;
            }
        }
    }

    void UpdateDash()
    {
        if (playerController == null || !playerController.isActiveAndEnabled) { wasDashing = false; return; }
        bool dashing = ((PlayerController)playerController).IsDashing;
        if (!dashing) { wasDashing = false; return; }
        SpriteRenderer source = playerController.GetComponentInChildren<SpriteRenderer>();
        if (!wasDashing)
        {
            dashFeedbackCount++;
            if (dashBurst) Burst(playerController.transform.position, new Color(0.3f, 0.9f, 1f), source, 5);
            nextGhost = Time.time;
        }
        wasDashing = true;
        // Existing DashUpgrade already creates afterimages. Never add a second trail.
        if (!fallbackDashTrail || oldTrailMember != null || source == null || source.sprite == null || Time.time < nextGhost) return;
        nextGhost = Time.time + 0.045f;
        if (!TryCreate("DashGhost", out GameObject go)) return;
        go.transform.position = source.transform.position;
        go.transform.rotation = source.transform.rotation;
        go.transform.localScale = source.transform.lossyScale;
        SpriteRenderer sr = GetOrAddEffectComponent<SpriteRenderer>(go);
        sr.sprite = source.sprite;
        sr.sharedMaterial = source.sharedMaterial;
        sr.flipX = source.flipX; sr.flipY = source.flipY;
        sr.drawMode = source.drawMode;
        if (sr.drawMode != SpriteDrawMode.Simple) sr.size = source.size;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder - 1;
        sr.color = new Color(0.55f, 0.9f, 1f, 0.3f);
        effects.Add(new Effect { go = go, sprite = sr, color = sr.color, duration = 0.18f });
    }

    readonly Stack<GameObject> sparks=new Stack<GameObject>(),numbers=new Stack<GameObject>(),ghosts=new Stack<GameObject>();
    Stack<GameObject> Pool(string key)=>key=="DamageNumber"?numbers:key=="DashGhost"?ghosts:sparks;
    public static void Fx(Vector3 p,Color color,int count)
    {
        if(instance && Time.timeScale>0 && !PolishOptions.Reduced)instance.Burst(p,color,null,count);
    }
    public static bool Trail(SpriteRenderer source,float lifetime,float opacity)
    {
        if(!instance)return false;
        if(PolishOptions.Reduced || !instance.TryCreate("DashGhost",out var go))return true;
        var sr=GetOrAddEffectComponent<SpriteRenderer>(go);
        go.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
        go.transform.localScale=source.transform.lossyScale;
        sr.sprite=source.sprite;sr.sharedMaterial=source.sharedMaterial;
        sr.flipX=source.flipX;sr.flipY=source.flipY;
        sr.sortingLayerID=source.sortingLayerID;sr.sortingOrder=source.sortingOrder-1;
        sr.color=new Color(.40f,.97f,1,opacity);
        instance.effects.Add(new Effect{go=go,sprite=sr,color=sr.color,duration=Mathf.Max(.05f,lifetime)});
        return true;
    }
    static T GetOrAddEffectComponent<T>(GameObject effect) where T : Component
    {
        if (effect.TryGetComponent<T>(out var component)) return component;
        return effect.AddComponent<T>();
    }

    bool TryCreate(string name, out GameObject go)
    {
        go = null;
        if (effects.Count >= Mathf.Max(16, maxLiveEffects)) return false;
        if (fxRoot == null)
        {
            fxRoot = new GameObject("V030_CombatEffects_Runtime").transform;
            fxRoot.SetParent(transform, false);
        }
        var pool=Pool(name);
        if(pool.Count>0){go=pool.Pop();go.SetActive(true);return true;}
        go = new GameObject(name);
        go.transform.SetParent(fxRoot, false);
        return true;
    }
    void EnsurePixel()
    {
        if (pixelSprite != null) return;
        pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixelTexture.name = "Day13_RuntimePixel";
        pixelTexture.filterMode = FilterMode.Point;
        pixelTexture.wrapMode = TextureWrapMode.Clamp;
        pixelTexture.SetPixel(0, 0, Color.white);
        pixelTexture.Apply(false, false);
        pixelSprite = Sprite.Create(pixelTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }
    void Burst(Vector3 pos, Color color, SpriteRenderer source, int count)
    {
        if(PolishOptions.Reduced)return;
        EnsurePixel();
        for (int i = 0; i < count; i++)
        {
            if (!TryCreate("ImpactPixel", out GameObject go)) break;
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (i % 2 == 0 ? 0.09f : 0.055f);
            SpriteRenderer sr = GetOrAddEffectComponent<SpriteRenderer>(go);
            sr.sprite = pixelSprite;
            sr.color = color;
            sr.sortingLayerID = source != null ? source.sortingLayerID : 0;
            sr.sortingOrder = (source != null ? source.sortingOrder : 0) + 8;
            // Deterministic directions: do not consume the dungeon's random sequence.
            float angle = (i / (float)count) * Mathf.PI * 2f + hitFeedbackCount * 0.7f;
            Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (1.6f + (i % 3) * 0.55f);
            effects.Add(new Effect { go = go, sprite = sr, color = color, velocity = count==1?Vector3.zero:vel, duration = count==1?.115f:.24f });
        }
    }
    void Number(Vector3 pos, float amount, Color color, SpriteRenderer source)
    {
        TMP_FontAsset font = numberFont != null ? numberFont : TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            if (!warnedFont) { warnedFont = true; Debug.LogWarning("Day 13: assign Number Font to show damage numbers.", this); }
            return;
        }
        if (!TryCreate("DamageNumber", out GameObject go)) return;
        go.transform.position = pos;
        TextMeshPro tmp = GetOrAddEffectComponent<TextMeshPro>(go);
        tmp.font = font;
        tmp.fontSize = numberFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1f);
        tmp.color = color;
        tmp.text = "-" + amount.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerID = source != null ? source.sortingLayerID : 0;
            mr.sortingOrder = (source != null ? source.sortingOrder : 0) + 15;
        }
        effects.Add(new Effect { go = go, text = tmp, color = color, velocity = Vector3.up * 0.85f, duration = 0.65f });
    }
    void UpdateEffects(float dt)
    {
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            Effect e = effects[i];
            e.age += dt;
            effects[i]=e;
            if (e.go == null || e.age >= e.duration)
            {
                if(e.go){e.go.SetActive(false);Pool(e.go.name).Push(e.go);}
                effects[i]=effects[effects.Count-1];effects.RemoveAt(effects.Count-1);
                continue;
            }
            e.go.transform.position += e.velocity * dt;
            Color color = e.color;
            color.a *= 1f - Mathf.Clamp01(e.age / e.duration);
            if (e.sprite != null) e.sprite.color = color;
            if (e.text != null) e.text.color = color;
        }
        liveEffects = effects.Count;
    }
}
