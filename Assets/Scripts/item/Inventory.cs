using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    [Min(0)]
    [SerializeField] public int inventorySlotCount;
    [SerializeField] public List<InventorySlot> inventorySlots = new List<InventorySlot>();
    [SerializeField] public bool triggersObjectives = false;

    public void addItems(ref List<Item> items, string groupName){
        for(int i=0; i<items.Count; i++){
            Item item = items[i];
            foreach (InventorySlot slot in inventorySlots)
                if(groupName==null || groupName==string.Empty || slot.groupName.Equals(groupName))
                    if(slot.AddItem(ref item, triggersObjectives, this)){
                        Item.Destroy(item);
                        items.RemoveAt(i);
                        i--;
                        break;   
                    }
        }
    }

    public bool canItemsBeAddedCleanly(List<Item> items, string groupName){
        List<Item> compactedSlots = compactList(inventorySlots, groupName);
        List<Item> compactedItems = compactList(items);
        //combine the compacted items and slots into a single list
        for(int x=0; x<compactedSlots.Count; x++)
            for(int y=0; y<compactedItems.Count; y++){
                Item slot = compactedSlots[x];
                Item item = compactedItems[y];
                Item.combine(ref slot, ref item, int.MaxValue);
                Item.Destroy(item);
                compactedItems.RemoveAt(y);
                y--;
            }
        compactedSlots.AddRange(compactedItems);

        List<InventorySlot> unoccupiedSlots = unoccupiedCopy(inventorySlots);
        
        for(int i=0; i<compactedSlots.Count; i++){
            Item item = compactedSlots[i];
            foreach (InventorySlot slot in unoccupiedSlots)
                if(groupName==null || groupName==string.Empty || slot.groupName.Equals(groupName))
                    if(slot.AddItem(ref item)){
                        Item.Destroy(item);
                        compactedSlots.RemoveAt(i);
                        i--;
                        break;
                    }
        }
        bool result = compactedSlots.Count == 0;
        Item.Destroy(compactedSlots);
        Item.Destroy(compactedItems);
        InventorySlot.Destroy(ref unoccupiedSlots);
        return result;
    }

    private static List<Item> compactList(List<Item> items){
        Dictionary<string, Item> compactedItems = new Dictionary<string, Item>();
        foreach (Item item in items)
            if(item!=null)
                if(!compactedItems.TryAdd(item.itemName, Item.InstantiateCopy(item)))
                    compactedItems[item.itemName].quantity += item.quantity;
        return new List<Item>(compactedItems.Values);
    }
    private static List<Item> compactList(List<InventorySlot> slots, string groupName){
        Dictionary<string, Item> compactedItems = new Dictionary<string, Item>();
        foreach (InventorySlot slot in slots)
            if(slot.item!=null && (groupName==null || groupName==string.Empty || slot.groupName.Equals(groupName)))
                if(!compactedItems.TryAdd(slot.item.itemName, Item.InstantiateCopy(slot.item)))
                    compactedItems[slot.item.itemName].quantity += slot.item.quantity;
        return new List<Item>(compactedItems.Values);
    }

    private void OnValidate()
    {
        inventorySlotCount = Mathf.Max(0, inventorySlotCount);

        while (inventorySlots.Count < inventorySlotCount)
            inventorySlots.Add(new InventorySlot());

        while (inventorySlots.Count > inventorySlotCount)
            inventorySlots.RemoveAt(inventorySlots.Count - 1);

        foreach (InventorySlot slot in inventorySlots)
            slot.RefreshItemDisplayForInspector();
    }

    static List<InventorySlot> unoccupiedCopy(List<InventorySlot> slots){
        List<InventorySlot> unoccupiedSlots = new List<InventorySlot>(slots.Count);
        foreach (InventorySlot slot in slots)
            unoccupiedSlots.Add(slot.unoccupiedCopy());
        return unoccupiedSlots;
    }

    /// <summary>Non-null physical storage: not <see cref="InventoryLink"/>.</summary>
    public static bool IsPhysicalStorage(Inventory inventory)
    {
        return inventory != null && inventory.GetType() != typeof(InventoryLink);
    }

    /// <summary>Moves every item from <paramref name="source"/> into this inventory, stacking where possible. Anything that cannot fit is dropped at <paramref name="dropWorldPosition"/>.</summary>
    public void PullAllFromInventoryOrDrop(Inventory source, Vector3 dropWorldPosition, GameObject droppedItemPrefab)
    {
        if(!IsPhysicalStorage(source))
            return;
        if(!IsPhysicalStorage(this)){
            DropAllSlots(source, dropWorldPosition, droppedItemPrefab);
            return;
        }
        foreach(var slot in source.inventorySlots){
            if(slot == null || slot.item == null)
                continue;
            Item moving = slot.item;
            slot.item = null;
            AbsorbItemMergeOrDrop(ref moving, dropWorldPosition, droppedItemPrefab);
        }
    }

    /// <summary>Empties every occupied slot onto the ground (or destroys runtime-only leftovers if no drop prefab).</summary>
    public static void DropAllSlots(Inventory source, Vector3 dropWorldPosition, GameObject droppedItemPrefab)
    {
        if(!IsPhysicalStorage(source))
            return;
        foreach(var slot in source.inventorySlots){
            if(slot == null || slot.item == null)
                continue;
            Item moving = slot.item;
            slot.item = null;
            DropSingleItemOrDestroy(ref moving, dropWorldPosition, droppedItemPrefab);
        }
    }

    /// <summary>Tries to merge <paramref name="moving"/> into this inventory; drops any remainder at <paramref name="dropWorldPosition"/>.</summary>
    public void AbsorbItemMergeOrDrop(ref Item moving, Vector3 dropWorldPosition, GameObject droppedItemPrefab)
    {
        if(moving == null)
            return;
        if(!IsPhysicalStorage(this)){
            DropSingleItemOrDestroy(ref moving, dropWorldPosition, droppedItemPrefab);
            return;
        }

        int guard = 0;
        while(moving != null && guard++ < 4096){
            int quantityBefore = moving.quantity;
            foreach(var slot in inventorySlots){
                if(slot == null)
                    continue;
                slot.AddItem(ref moving, false, this);
                if(moving == null)
                    return;
            }
            if(moving.quantity == quantityBefore)
                break;
        }

        DropSingleItemOrDestroy(ref moving, dropWorldPosition, droppedItemPrefab);
    }

    static void DropSingleItemOrDestroy(ref Item moving, Vector3 dropWorldPosition, GameObject droppedItemPrefab)
    {
        if(moving == null)
            return;
        if(droppedItemPrefab != null)
            DroppedItem.createDroppedItem(moving, dropWorldPosition, droppedItemPrefab);
        else
            Item.Destroy(moving);
        moving = null;
    }

    /// <summary>Drops a single stack at the world position (used when there is no receiving inventory).</summary>
    public static void DropItemAtWorld(Item item, Vector3 dropWorldPosition, GameObject droppedItemPrefab)
    {
        Item moving = item;
        DropSingleItemOrDestroy(ref moving, dropWorldPosition, droppedItemPrefab);
    }
}
