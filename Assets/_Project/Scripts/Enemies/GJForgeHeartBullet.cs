using UnityEngine;

// Jednoducha boss strela a sprite kruhoveho varovania, bez dalsich prefabov.
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class GJForgeHeartBullet : MonoBehaviour
{
    Rigidbody2D body;
    Vector2 velocity;
    float damage;
    bool consumed;
    SpriteRenderer visual;
    BossCombatKind kind;
    public static Sprite WarningRingSprite => BossAttackArt.Ring;

    public static GJForgeHeartBullet Spawn(Vector2 origin, Vector2 direction,
        float speed, float damage, float lifetime, Transform parent, BossCombatKind kind = BossCombatKind.ForgeHeart)
    {
        if (direction.sqrMagnitude <= 0.001f) return null;
        GameObject go = new GameObject("ForgeHeart_Bullet");
        if (parent != null) go.transform.SetParent(parent, true);
        go.transform.position = origin;
        go.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = BossAttackArt.Shot(kind,0);
        sr.color = Color.white;
        sr.sortingOrder = 7;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.47f;

        GJForgeHeartBullet bullet = go.AddComponent<GJForgeHeartBullet>();
        bullet.visual = sr; bullet.kind = kind;
        bullet.body = rb;
        bullet.velocity = direction.normalized * speed;
        bullet.damage = damage;
        rb.linearVelocity = bullet.velocity;
        Destroy(go, Mathf.Max(0.2f, lifetime));
        return bullet;
    }

    void Update()
    {
        if(visual!=null) visual.sprite=BossAttackArt.Shot(kind,Mathf.FloorToInt(Time.time*10f));
    }

    void FixedUpdate()
    {
        if (body != null) body.linearVelocity = velocity;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed || other == null || other.CompareTag("Projectile") ||
            other.GetComponentInParent<GJForgeHeartBoss>() != null ||
            other.GetComponentInParent<Enemy>() != null) return;
        PlayerStats stats = other.GetComponentInParent<PlayerStats>();
        if (stats != null)
        {
            consumed = true;
            if (!stats.IsDead) stats.TakeDamage(damage, velocity.normalized);
            Destroy(gameObject);
            return;
        }
        if (other.isTrigger) return; // room trigger / pickup
        consumed = true;
        Destroy(gameObject);
    }
}
