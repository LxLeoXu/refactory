using UnityEngine;

// Visual confirmation only; damage is resolved by the boss, never by this effect.
public sealed class BossAttackPulse : MonoBehaviour
{
    SpriteRenderer visual;
    float endsAt;
    public static void Spawn(Vector2 position,float radius,Transform parent)
    {
        var go=new GameObject("Shockwave_Impact"); go.transform.SetParent(parent,true);
        go.transform.position=position; go.transform.localScale=Vector3.one*(radius*2f);
        var pulse=go.AddComponent<BossAttackPulse>();
        pulse.visual=go.AddComponent<SpriteRenderer>(); pulse.visual.sprite=BossAttackArt.Ring;
        pulse.visual.sortingOrder=7; pulse.endsAt=Time.time+0.35f;
        Destroy(go,0.4f);
    }
    void Update()
    {
        if(visual!=null) visual.color=new Color(1f,0.45f,0.12f,Mathf.Clamp01((endsAt-Time.time)/0.35f));
    }
}
