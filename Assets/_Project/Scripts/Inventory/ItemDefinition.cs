using UnityEngine;

[CreateAssetMenu(menuName="REFACTORY/Item Definition")]
public sealed class ItemDefinition : ScriptableObject
{
    public ItemData data = new ItemData();
}
