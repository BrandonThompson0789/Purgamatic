using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Text.RegularExpressions;

[System.Serializable]
public class InventorySlot
{

    [SerializeField] public Item item;
    [SerializeField] public int maxQuantityOverride;
    [SerializeField] public string groupName;

    [SerializeField]
    [Tooltip("Reflects the assigned Item; refreshed when this inventory validates in the Inspector (edits here are overwritten).")]
    private string itemNameDisplay;
    [SerializeField]
    [Tooltip("Reflects the assigned Item; refreshed like Item Name Display.")]
    private int quantityDisplay;

    /// <summary>Regex patterns (per entry) matched against item name. Editable in the Inspector.</summary>
    [SerializeField] public List<string> whiteList = new List<string>();
    /// <summary>Regex patterns (per entry) matched against item name. Editable in the Inspector.</summary>
    [SerializeField] public List<string> blackList = new List<string>();

    private bool isRuntimeCopy;

    internal void RefreshItemDisplayForInspector()
    {
        if (item != null)
        {
            itemNameDisplay = item.itemName;
            quantityDisplay = item.quantity;
        }
        else
        {
            itemNameDisplay = string.Empty;
            quantityDisplay = 0;
        }
    }

    /// <summary>New slot instance with copied rules and a runtime copy of <see cref="item"/> (for dry-run checks).</summary>
    internal InventorySlot Copy()
    {
        var inv = new InventorySlot();
        inv.maxQuantityOverride = maxQuantityOverride;
        inv.groupName = groupName;
        inv.whiteList = whiteList != null ? new List<string>(whiteList) : new List<string>();
        inv.blackList = blackList != null ? new List<string>(blackList) : new List<string>();
        inv.item = item == null ? null : Item.InstantiateCopy(item);
        inv.isRuntimeCopy = true;
        return inv;
    }

    internal InventorySlot unoccupiedCopy()
    {
        var inv = new InventorySlot();
        inv.maxQuantityOverride = maxQuantityOverride;
        inv.groupName = groupName;
        inv.whiteList = whiteList != null ? new List<string>(whiteList) : new List<string>();
        inv.blackList = blackList != null ? new List<string>(blackList) : new List<string>();
        inv.item = null;
        inv.isRuntimeCopy = true;
        return inv;
    }

    //Adds the input item to the inventory slot, returning true if there is no overflow
    public bool AddItem(ref Item inputItem, bool triggersObjectives = false, Inventory inventory = null)
    {
        if(inputItem==null)
            return true;
        if(!IsItemAllowed(inputItem))
            return false;
        bool result = Item.combine(ref item, ref inputItem, maxQuantityOverride);
        if(triggersObjectives){
            int totalQuantity=0;
            if(inventory != null){
                foreach (InventorySlot slot in inventory.inventorySlots)
                    if(slot.item!=null && slot.item.itemName==item.itemName)
                        totalQuantity+=slot.item.quantity;
            }else{
                totalQuantity=item.quantity;
            }
            ProgressObjectiveManager.NotifyTrigger(ProgressObjective.TriggerType.OnItemCollected, item, totalQuantity);
        }
        return result;
    }

    //Returns true if the input item can be added to the inventory slot without overflowing
    public bool canItemBeAddedCleanly(Item inputItem){
        if(!IsItemAllowed(inputItem))
            return false;
        return Item.canCombineCleanly(item, inputItem, maxQuantityOverride);
    }

    public bool canSlotsBeSwapped(InventorySlot inputSlot){
        if(!IsItemAllowed(inputSlot.item))
            return false;
        if(!inputSlot.IsItemAllowed(item))
            return false;
        int thisQuantity = item?.quantity??0;
        int thatQuantity = inputSlot.item?.quantity??0;
        int thisMax = maxQuantityOverride > 0 ? maxQuantityOverride : inputSlot.item?.maxQuantity ?? 0;
        int thatMax = inputSlot.maxQuantityOverride > 0 ? inputSlot.maxQuantityOverride : item?.maxQuantity ?? 0;
        if(thisQuantity<=thatMax)
            if(thatQuantity<=thisMax)
                return true;
        return false;        
    }

    public static void swap(ref InventorySlot slot1, ref InventorySlot slot2){
        Item temp = slot1.item;
        slot1.item = slot2.item;
        slot2.item = temp;
    }

    public bool IsItemAllowed(Item candidate)
    {
        if (candidate == null)
            return true;

        string candidateName = candidate.itemName;

        //Check blacklist
        if (blackList != null && blackList.Count > 0)
            foreach (string pattern in blackList)
                if (MatchesPattern(candidateName, pattern) && pattern != "")
                {
                    //Check if whitelist excuses item
                    if (whiteList != null && whiteList.Count > 0)
                        foreach (string whitePattern in whiteList)
                            if (MatchesPattern(candidateName, whitePattern) && whitePattern != "")
                                return true;

                    return false;
                }
            
        //Check whitelist
        if (whiteList != null && whiteList.Count > 0){
            foreach (string pattern in whiteList)
                if (MatchesPattern(candidateName, pattern) && pattern != "")
                    return true;
            return false;
        }

        return true;
    }

    static bool MatchesPattern(string input, string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;
        try
        {
            return Regex.IsMatch(input.ToLower(), pattern.ToLower());
        }catch (System.ArgumentException){
            return false;
        }
    }

    public static void Destroy(ref List<InventorySlot> slots){
        foreach (InventorySlot slot in slots){
            if(slot==null || !slot.isRuntimeCopy)
                continue;
            Item.Destroy(slot.item);
        }
        slots.Clear();
    }
}
