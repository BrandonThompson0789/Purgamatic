using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// This class is used to represent an item in the game.
/// It is used to store the item's name, description, and icon.
/// It is also used to store the item's properties and effects.
/// </summary>
[CreateAssetMenu(fileName = "New Item", menuName = "Create New Item")]
[System.Serializable]
public class Item : ScriptableObject
{
    private bool isRuntimeCopy;

    public static Item InstantiateCopy(Item template)
    {
        if (template == null)
            return null;
        Item copy = UnityEngine.Object.Instantiate(template);
        copy.isRuntimeCopy = true;
        string label = string.IsNullOrEmpty(copy.itemName) ? "Item" : copy.itemName;
        copy.name = $"{label} Id:{copy.GetInstanceID()}";
        return copy;
    }

    [SerializeField] public string itemName;
    [SerializeField] public string description;
    [SerializeField] public Sprite icon;
    [SerializeField] public int quantity;
    [SerializeField] public int maxQuantity;

    public Item()
    {
    }

    public Item(Item other)
    {
        if (other == null)
        {
            return;
        }

        itemName = other.itemName;
        description = other.description;
        quantity = other.quantity;
        maxQuantity = other.maxQuantity;
    }

    public static void Destroy(Item item)
    {
        if (item == null || !item.isRuntimeCopy)
            return;
        UnityEngine.Object.Destroy(item);
    }
    public static void Destroy(List<Item> items)
    {
        foreach (Item item in items){
            if (item == null || !item.isRuntimeCopy)
                return;
            UnityEngine.Object.Destroy(item);
        }
    }

    //Combines the source item into the target item, returning true if there is no overflow
    public static bool combine(ref Item target, ref Item source, int maxQuantityOverride=0){
        if(source==null)
            return true;
        int maxQuantity = maxQuantityOverride > 0 ? maxQuantityOverride : target?.maxQuantity ?? source.maxQuantity;
        if(target==null){
            target = InstantiateCopy(source);
            int quantityToAdd = Mathf.Min(source.quantity, maxQuantity);
            target.quantity = quantityToAdd;
            source.quantity -= quantityToAdd;
            if(source.quantity <= 0){
                Destroy(source);
                source = null;
                return true;
            }
            return false;
        }
        if(target.itemName == source.itemName){
            if(target.quantity>=maxQuantity)
                return false;
            int remaining = (target.quantity + source.quantity)-maxQuantity;
            if(remaining > 0){
                target.quantity = maxQuantity;
                source.quantity = remaining;
                return false;
            }
            target.quantity += source.quantity;
            Destroy(source);
            source = null;
            return true;
        }
        return false;
    }

    //Returns true if combining the items would not result in an overflow
    public static bool canCombineCleanly(Item target, Item source, int maxQuantityOverride=0){
        if(source==null)
            return true;

        int maxQuantity = maxQuantityOverride > 0 ? maxQuantityOverride : target?.maxQuantity ?? source.maxQuantity;
        if(target==null)
            return source.quantity <= maxQuantity;
        if(target.itemName != source.itemName)
            return false;
        int remaining = (target.quantity + source.quantity)-maxQuantity;
        if(remaining > 0)
            return false;
        return true;
    }
}
