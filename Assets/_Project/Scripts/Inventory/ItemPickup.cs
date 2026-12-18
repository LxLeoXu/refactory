using UnityEngine;

// Daj na prefab loot predmetu: Collider2D -> Is Trigger = true.
public class ItemPickup : MonoBehaviour
{
        void OnEnable()=>RefactoryEnemyLootArtV030.Track(this,true);
    void OnDisable()=>RefactoryEnemyLootArtV030.Track(this,false);
    public string itemId = "iron";
    [Min(1)] public int amount = 1;

    private bool collected;
    float nextAttempt;

    public void Setup(string id,int count)=>Setup(id,count,false);
    public void Setup(string id, int count,bool keepVisual)
    {
        itemId = id;
        if((id=="crystal_shard" || id=="charged_crystal" || id=="ancient_circuit" || id=="unstable_core") &&
            !keepVisual && TryGetComponent<SpriteRenderer>(out var image))
            image.sprite=RefactorySpriteCatalog.Load("ItemIcons/"+id);
        amount = Mathf.Max(1, count);
    }

    private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);
    private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

    private void TryCollect(Collider2D other)
    {
        if (collected || Time.time < nextAttempt) return;
        var stats=other.GetComponentInParent<PlayerStats>();
        if(stats==null || stats.IsDead || !stats.CompareTag("Player"))return;
        Inventory inventory = stats.GetComponent<Inventory>();
        if(inventory==null)return;
        nextAttempt=Time.time+0.4f;
        int received=inventory.TryAddItem(itemId,amount);
        if(received==0){GameplayFeedback.Show(Loc.T("Batoh je plny - loot zostava na zemi"));return;}
        amount-=received;
        GJGameMusic.Play(SoundCue.Pickup);RefactoryCombatFeelV030.Fx(transform.position,Color.cyan,4);
        GameplayFeedback.Show("+"+received+" "+ItemDatabase.DisplayName(itemId));
        if(amount>0)return;
        collected=true;Destroy(gameObject);
    }
}
