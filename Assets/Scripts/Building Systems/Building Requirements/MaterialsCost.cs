using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BuildingType = Building.BuildingType;

public class BuildingRequirement_MaterialsCost : BuildingRequirements
{
    [SerializeField] private Recipe materialsCostRecipe;
    private Inventory playerInventory;
    void Awake(){
        GameObject invGo = GameObject.FindGameObjectWithTag("PlayerInventory");
        if(invGo != null)
            playerInventory = invGo.GetComponent<Inventory>();
    }
    public override bool checkRequirement(Building building)
    {
        if(materialsCostRecipe == null || materialsCostRecipe.inputItems.Count == 0)
            return true;
        if(playerInventory == null)
            return false;
        return Recipe.canProduceOutput(materialsCostRecipe, playerInventory.inventorySlots);
    }

    public override bool checkCellRequirement(Building building, int cellIndex)
    {
        return true;
    }

    public override bool shouldValidateOnDemolish(Building building){
        return false;
    }

    public override void onBuildingPlaced(Building building){
        if(building != null && building.suppressMaterialsCostOnNextPlace){
            building.suppressMaterialsCostOnNextPlace = false;
            return;
        }
        if(materialsCostRecipe == null || materialsCostRecipe.inputItems.Count == 0 || playerInventory == null)
            return;
        Recipe.removeRequiredItems(materialsCostRecipe, ref playerInventory.inventorySlots);
    }

    public override void onBuildingDemolished(Building building){
        List<Item> outputItems = Recipe.produceOutput(materialsCostRecipe);
        
        if(outputItems != null){
            foreach(var item in outputItems){
                if(item != null){
                    DroppedItem.createDroppedItem(item, transform.position, HeldItem.Instance.droppedItemPrefab);
                }
            }
        }
    }

    public override string getBuildFailureReason(Building building)
    {
        if(materialsCostRecipe == null || materialsCostRecipe.inputItems.Count == 0){
            return "Cannot build this.";
        }

        var lines = new List<string>();
        foreach(RecipePair pair in materialsCostRecipe.inputItems){
            if(pair == null || pair.item == null || pair.quantity <= 0)
                continue;
            lines.Add($"{pair.item.itemName} × {pair.quantity}");
        }

        if(lines.Count == 0)
            return "Cannot build this.";
        return "Must have the following items:\n" + string.Join("\n", lines);
    }

    public string getMaterialsCostString(){
        if(materialsCostRecipe == null || materialsCostRecipe.inputItems.Count == 0)
            return "";
        var lines = new List<string>();
        foreach(RecipePair pair in materialsCostRecipe.inputItems){
            if(pair == null || pair.item == null || pair.quantity <= 0)
                continue;
            lines.Add($"{pair.item.itemName} × {pair.quantity}");
        }
        return "Cost:\n" + string.Join("\n", lines);
    }
}