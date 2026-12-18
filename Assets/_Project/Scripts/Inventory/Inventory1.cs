using System;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Serializable] public class InventoryItem { public string itemId; public int amount; }
    // Keep the serialized list and existing ID-based API for scenes and recipes.
    public List<InventoryItem> items = new List<InventoryItem>();
    [Min(1)] public int capacity = 24;
    public int UsedSlots => items.Count;
    public event Action OnInventoryChanged;
    void Start() { NormalizeStacks(); }
    public void NormalizeStacks()
    {
        var normalized = new List<InventoryItem>();
        foreach (var item in items)
            if (item != null && !string.IsNullOrEmpty(item.itemId) && item.amount > 0)
                AddTo(normalized, item.itemId, item.amount, int.MaxValue);
        items = normalized; OnInventoryChanged?.Invoke(); // Legacy overflow is preserved, never deleted.
    }
    static int Count(List<InventoryItem> source, string id)
    {
        long total = 0;
        foreach (var item in source) if (item != null && item.itemId == id) total += Mathf.Max(0,item.amount);
        return (int)Math.Min(int.MaxValue,total);
    }
    static int AddTo(List<InventoryItem> target, string id, int amount, int slots)
    {
        int remaining = amount, limit = ItemDatabase.StackLimit(id);
        foreach (var item in target)
        {
            if (remaining == 0) break;
            if (item == null || item.itemId != id) continue;
            int n = Mathf.Min(remaining, Mathf.Max(0,limit-item.amount)); item.amount += n; remaining -= n;
        }
        while (remaining > 0 && target.Count < slots)
        {
            int n = Mathf.Min(remaining,limit); target.Add(new InventoryItem { itemId=id,amount=n }); remaining -= n;
        }
        return amount-remaining;
    }
    static void RemoveFrom(List<InventoryItem> target, string id, int amount)
    {
        for(int i=target.Count-1;i>=0 && amount>0;i--)
        {
            var item=target[i]; if(item==null || item.itemId!=id) continue;
            int n=Mathf.Min(amount,item.amount);item.amount-=n;amount-=n;
            if(item.amount==0) target.RemoveAt(i);
        }
    }
    List<InventoryItem> Copy()
    {
        var copy=new List<InventoryItem>();
        foreach(var item in items) if(item!=null && item.amount>0) copy.Add(new InventoryItem{itemId=item.itemId,amount=item.amount});
        return copy;
    }
    // Publish a single inventory change only after every stack and the world edit succeed.
    public bool TryBuildExchange(Dictionary<string,int> costs, Dictionary<string,int> returns, Func<bool> commit)
    {
        if (!PlanExchange(costs,null,0,out var plan)) return false;
        foreach (var pair in returns)
            if (pair.Value<=0 || ItemDatabase.Find(pair.Key)==null ||
                AddTo(plan,pair.Key,pair.Value,Mathf.Max(1,capacity))!=pair.Value) return false;
        if (!commit()) return false;
        items=plan;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool TryReturnBelt(int scrap, string id, int quantity)
    {
        if (scrap < 0 || quantity < 0 || (quantity > 0 && string.IsNullOrEmpty(id))) return false;
        var plan = Copy();
        int slots = Mathf.Max(1,capacity);
        if (scrap > 0 && AddTo(plan,"scrap",scrap,slots) != scrap) return false;
        if (quantity > 0 && AddTo(plan,id,quantity,slots) != quantity) return false;
        items = plan;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public int TryAddItem(string id,int amount)
    {
        if(string.IsNullOrWhiteSpace(id)||amount<=0)return 0;
        int added=AddTo(items,id,amount,Mathf.Max(1,capacity));
        if(added>0) OnInventoryChanged?.Invoke(); return added;
    }
    public void AddItem(string id,int amount) { TryAddItem(id,amount); }
    public bool RemoveItem(string id,int amount)
    {
        if(amount<=0 || GetItemCount(id)<amount)return false;
        RemoveFrom(items,id,amount);OnInventoryChanged?.Invoke();return true;
    }
    public int GetItemCount(string id) => string.IsNullOrEmpty(id) ? 0 : Count(items,id);
    public bool HasItem(string id,int amount) => amount>=0 && GetItemCount(id)>=amount;
    bool PlanExchange(Dictionary<string,int> costs,string result,int amount,out List<InventoryItem> plan)
    {
        plan=null; if(costs==null || amount<0 || (amount>0 && string.IsNullOrEmpty(result)))return false;
        foreach(var cost in costs) if(string.IsNullOrEmpty(cost.Key)||cost.Value<=0||GetItemCount(cost.Key)<cost.Value)return false;
        plan=Copy();foreach(var cost in costs)RemoveFrom(plan,cost.Key,cost.Value);
        return amount==0 || AddTo(plan,result,amount,Mathf.Max(1,capacity))==amount;
    }
    public bool CanExchange(Dictionary<string,int> costs,string result,int amount) => PlanExchange(costs,result,amount,out _);
    public bool TryExchange(Dictionary<string,int> costs,string result,int amount)
    {
        if(!PlanExchange(costs,result,amount,out var plan))return false;
        items=plan;OnInventoryChanged?.Invoke();return true;
    }
}
