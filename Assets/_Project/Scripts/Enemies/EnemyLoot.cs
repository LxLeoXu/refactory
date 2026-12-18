using UnityEngine;

// Pridaj na prefab nepriatela a prirad prefab s ItemPickup komponentom.
public class EnemyLoot : MonoBehaviour
{
    public GameObject pickupPrefab;
    public string itemId = "iron";
    [Min(1)] public int minAmount = 1;
    [Min(1)] public int maxAmount = 3;
    [Range(0f, 1f)] public float dropChance = 0.75f;

    [System.NonSerialized] public Transform roomParent;
    bool rolled;
    public void Drop()
    {
        if(rolled)return;
        rolled=true;
        if(pickupPrefab==null || dropChance<=0 || (dropChance<1 && Random.value>=dropChance))return;

        GameObject go = Instantiate(pickupPrefab, transform.position, Quaternion.identity,roomParent);
        ItemPickup pickup = go.GetComponent<ItemPickup>();
        if (pickup == null)
        {
            Debug.LogError("EnemyLoot: pickupPrefab nema komponent ItemPickup!");
            Destroy(go);
            return;
        }
        pickup.Setup(itemId, Random.Range(minAmount, Mathf.Max(minAmount, maxAmount) + 1));
    }
}
