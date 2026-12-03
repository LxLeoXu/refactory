using UnityEngine;

// Daj na prefab loot predmetu: Collider2D -> Is Trigger = true.
public class ItemPickup : MonoBehaviour
{
    public string itemId = "iron";
    [Min(1)] public int amount = 1;

    private bool collected;
    float nextAttempt;

    public void Setup(string id, int count)
    {
        itemId = id;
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
        if(received==0){GameplayFeedback.Show("Batoh je plny - loot zostava na zemi");return;}
        amount-=received;
        GameplayFeedback.Show("+"+received+" "+ItemDatabase.DisplayName(itemId));
        if(amount>0)return;
        collected=true;Destroy(gameObject);
    }
}
