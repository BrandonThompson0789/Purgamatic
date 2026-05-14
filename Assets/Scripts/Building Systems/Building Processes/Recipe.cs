using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

[System.Serializable]
public class RecipePair{
    [SerializeField] public Item item;
    [SerializeField] public int quantity;
}

[CreateAssetMenu(fileName = "New Recipe", menuName = "Create New Recipe")]
[System.Serializable]
public class Recipe : ScriptableObject
{
    [SerializeField] public string recipeName;
    [SerializeField] public List<RecipePair> inputItems = new List<RecipePair>();
    [SerializeField] public List<RecipePair> outputItems = new List<RecipePair>();

    public static bool canProduceOutput(Recipe recipe, List<InventorySlot> inventory, string groupName=""){


        Dictionary<string, int> recipeCount = getRecipeCount(recipe);
        
        foreach (InventorySlot inventorySlot in inventory) //Check provided inventory
            if(inventorySlot.item != null)
                if(groupName=="" || inventorySlot.groupName == groupName) //Only check input items
                    if(recipeCount.ContainsKey(inventorySlot.item.itemName)) //Check if item is in recipe
                        if(recipeCount[inventorySlot.item.itemName] > 0){ //Don't over-check recipe counts
                            recipeCount[inventorySlot.item.itemName]-=inventorySlot.item.quantity; //Subtract item quantity from recipe count
                            if(recipeCount[inventorySlot.item.itemName] <= 0)
                                recipeCount.Remove(inventorySlot.item.itemName); //Remove item from recipe count if it's not needed anymore
                        }

        return recipeCount.Count == 0; //If recipe count is empty, all items are in the inventory
    }

    public static List<Item> produceOutput(Recipe recipe){
        List<Item> outputItemsResult = new List<Item>();
        foreach (RecipePair outputItem in recipe.outputItems){
            Item item = Item.InstantiateCopy(outputItem.item);
            item.quantity = outputItem.quantity;
            outputItemsResult.Add(item);
        }
        return outputItemsResult;
    }

    public static Dictionary<string, int> getRecipeCount(Recipe recipe){

        Dictionary<string, int> recipeCount = new Dictionary<string, int>();
        foreach (RecipePair inputItem in recipe.inputItems)
            if(inputItem.item != null && inputItem.quantity > 0)
            if(recipeCount.TryAdd(inputItem.item.itemName, inputItem.quantity)){
            }else{
                recipeCount[inputItem.item.itemName]+=inputItem.quantity;
            }

        return recipeCount;
    }

    public static void removeRequiredItems(Recipe recipe, ref List<InventorySlot> inventory, string groupName=""){
        Dictionary<string, int> recipeCount = getRecipeCount(recipe);
        foreach (InventorySlot inventorySlot in inventory)
            if(groupName=="" || inventorySlot.groupName == groupName) //Only check input items
                if(inventorySlot.item != null)
                    if(recipeCount.ContainsKey(inventorySlot.item.itemName))
                        if(recipeCount[inventorySlot.item.itemName] >= inventorySlot.item.quantity){
                            recipeCount[inventorySlot.item.itemName]-=inventorySlot.item.quantity;
                            Item.Destroy(inventorySlot.item);
                            inventorySlot.item = null; //Remove item from inventory
                        }else{
                            inventorySlot.item.quantity-=recipeCount[inventorySlot.item.itemName];
                            recipeCount.Remove(inventorySlot.item.itemName);
                        }
    }
}