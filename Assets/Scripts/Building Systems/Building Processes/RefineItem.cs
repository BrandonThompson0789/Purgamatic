using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingProcess_RefineItem : BuildingProcess
{
    public List<Recipe> recipes = new List<Recipe>();
    public Recipe currentRecipe = null;
    public override void execute()
    {
        if(state == ProcessState.idle){
            Inventory buildingInventory = GetComponent<Inventory>();
            if(buildingInventory==null){
                state = ProcessState.failed;
                return;
            }
            List<InventorySlot> inventory = buildingInventory.inventorySlots;
            if(inventory==null || inventory.Count == 0){
                state = ProcessState.failed;
                return;
            }
            foreach (Recipe recipe in recipes)
                if(recipe!=null && Recipe.canProduceOutput(recipe, inventory, "input")){
                    Recipe.removeRequiredItems(recipe, ref inventory);
                    state = ProcessState.running;
                    startTime = Time.time;
                    endTime = startTime + duration;
                    currentRecipe = recipe;
                    return;
                }
        }
    }
    public override void pause()
    {
        state = ProcessState.paused;
    }
    public override float getProgressNormalized()
    {
        return (Time.time - startTime) / (endTime - startTime);
    }
    public override void setState(ProcessState state)
    {
        this.state = state;
    }

    public override void onGridUpdate(Building building)
    {
    }

    public void Update()
    {
        progressNormalized = getProgressNormalized();
        Inventory buildingInventory = GetComponent<Inventory>();
        List<InventorySlot> inventory = buildingInventory.inventorySlots;
        switch(state){
            case ProcessState.running:
                if(Time.time >= endTime){
                    state = ProcessState.completed;
                }
                break;
            case ProcessState.paused:
                //offset start and end times by the amount of time paused
                startTime += Time.deltaTime;
                endTime += Time.deltaTime;
                break;
            case ProcessState.completed:
                List<Item> outputItems = Recipe.produceOutput(currentRecipe);
                if(buildingInventory.canItemsBeAddedCleanly(outputItems, "output")){
                    buildingInventory.addItems(ref outputItems, "output");
                    state = ProcessState.idle;
                }
                break;
            case ProcessState.idle:
                execute();
                break;
        }
    }
}
