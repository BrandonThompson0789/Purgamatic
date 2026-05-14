using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BuildingProcess_Blacksmith : BuildingProcess
{
    [SerializeField] private string sourceSceneName = "Blacksmith Scene";
    [SerializeField] private string inputGroupName = "input";
    [SerializeField] private string outputGroupName = "output";
    [SerializeField] private int hammerHitsToForge = 3;
    [SerializeField] private List<Recipe> recipes = new List<Recipe>();

    private ObjectSpawner cachedSpawner;
    private CollisionTrigger cachedHammerTrigger;
    private CollisionTrigger cachedCollectorTrigger;
    private Transform cachedDragPlaneTransform;
    private DroppedItem activeDroppedItem;
    private int hammerHitProgress;

    public override void execute()
    {
        if(state != ProcessState.idle)
            return;

        if(!TryGetInputSlotWithItem(out InventorySlot inputSlot))
            return;

        ObjectSpawner spawner = GetSpawnerFromSourceScene();
        if(spawner == null)
            return;

        GameObject spawnedObject = spawner.SpawnObject();
        if(spawnedObject == null)
            return;

        DroppedItem droppedItem = spawnedObject.GetComponent<DroppedItem>();
        if(droppedItem == null || droppedItem.slot == null)
        {
            Debug.LogWarning("Blacksmith spawned object is missing DroppedItem or DroppedItem.slot.", spawnedObject);
            return;
        }

        droppedItem.SetLifeTime(0f);
        InteractableObject interactable = spawnedObject.GetComponent<InteractableObject>();
        if(interactable == null)
            interactable = spawnedObject.AddComponent<InteractableObject>();
        Transform dragPlaneTransform = GetDragPlaneTransformFromSourceScene();
        if(dragPlaneTransform != null)
            interactable.SetDragPlaneTransform(dragPlaneTransform);

        Item transferItem = Item.InstantiateCopy(inputSlot.item);
        transferItem.quantity = 1;

        inputSlot.item.quantity -= 1;
        if(inputSlot.item.quantity <= 0)
        {
            Item.Destroy(inputSlot.item);
            inputSlot.item = null;
        }

        bool accepted = droppedItem.slot.AddItem(ref transferItem);
        if(!accepted || transferItem != null)
        {
            // Restore anything not accepted so we never lose source inventory.
            if(inputSlot.item == null)
                inputSlot.item = transferItem;
            else
                Item.combine(ref inputSlot.item, ref transferItem);
            Destroy(spawnedObject);
            return;
        }

        CollisionTrigger hammerTrigger = GetHammerCollisionTriggerFromSourceScene();
        if(hammerTrigger != null)
        {
            hammerTrigger.targetObjects.Add(spawnedObject);
            hammerTrigger.triggerCount = 0;
        }

        CollisionTrigger collectorTrigger = GetCollectorCollisionTriggerFromSourceScene();
        if(collectorTrigger != null)
        {
            collectorTrigger.targetObjects.Add(spawnedObject);
            collectorTrigger.triggerCount = 0;
        }

        activeDroppedItem = droppedItem;
        hammerHitProgress = 0;

        state = ProcessState.running;
    }

    public override void pause()
    {
        state = ProcessState.paused;
    }

    public override float getProgressNormalized()
    {
        return progressNormalized;
    }

    public override void setState(ProcessState state)
    {
        this.state = state;
    }

    public override void onGridUpdate(Building building)
    {
    }

    private void Update()
    {
        switch(state)
        {
            case ProcessState.idle:
                execute();
                break;
            case ProcessState.running:
                progressNormalized = 1f;
                ObjectSpawner spawner = GetSpawnerFromSourceScene();
                if(activeDroppedItem == null || activeDroppedItem.slot == null || spawner == null || spawner.GetSpawnedObjects().Count == 0)
                {
                    Debug.Log("No active dropped item or spawner or spawned objects");
                    state = ProcessState.idle;
                    progressNormalized = 0f;
                    activeDroppedItem = null;
                    hammerHitProgress = 0;
                    break;
                }
                
                ProcessHammerProgress();
                ProcessCollectorPickup();
                break;
            case ProcessState.completed:
                break;
            case ProcessState.paused:
            case ProcessState.failed:
            default:
                break;
        }
    }

    private bool TryGetInputSlotWithItem(out InventorySlot inputSlot)
    {
        inputSlot = null;
        Inventory inventory = GetComponent<Inventory>();
        if(inventory == null || inventory.inventorySlots == null)
            return false;

        foreach(InventorySlot slot in inventory.inventorySlots)
        {
            if(slot == null)
                continue;
            if(!string.Equals(slot.groupName, inputGroupName, System.StringComparison.Ordinal))
                continue;
            if(slot.item == null || slot.item.quantity <= 0)
                continue;

            inputSlot = slot;
            return true;
        }

        return false;
    }

    private ObjectSpawner GetSpawnerFromSourceScene()
    {
        if(cachedSpawner != null)
            return cachedSpawner;

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return null;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            ObjectSpawner spawner = roots[i].GetComponentInChildren<ObjectSpawner>(true);
            if(spawner != null)
            {
                cachedSpawner = spawner;
                return cachedSpawner;
            }
        }

        return null;
    }

    private CollisionTrigger GetHammerCollisionTriggerFromSourceScene()
    {
        if(cachedHammerTrigger != null)
            return cachedHammerTrigger;

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return null;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for(int t = 0; t < transforms.Length; t++)
            {
                GameObject obj = transforms[t].gameObject;
                if(!obj.CompareTag("BlacksmithHammer"))
                    continue;

                CollisionTrigger trigger = obj.GetComponent<CollisionTrigger>();
                if(trigger == null)
                    trigger = obj.GetComponentInChildren<CollisionTrigger>(true);
                if(trigger == null)
                    trigger = obj.GetComponentInParent<CollisionTrigger>();

                if(trigger != null)
                {
                    cachedHammerTrigger = trigger;
                    return cachedHammerTrigger;
                }
            }
        }

        return null;
    }

    private CollisionTrigger GetCollectorCollisionTriggerFromSourceScene()
    {
        if(cachedCollectorTrigger != null)
            return cachedCollectorTrigger;

        cachedCollectorTrigger = GetCollisionTriggerByTag("BlacksmithCollector");
        return cachedCollectorTrigger;
    }

    private Transform GetDragPlaneTransformFromSourceScene()
    {
        if(cachedDragPlaneTransform != null)
            return cachedDragPlaneTransform;

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return null;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for(int t = 0; t < transforms.Length; t++)
            {
                if(!transforms[t].CompareTag("BlacksmithDragplane"))
                    continue;

                cachedDragPlaneTransform = transforms[t];
                return cachedDragPlaneTransform;
            }
        }

        return null;
    }

    private CollisionTrigger GetCollisionTriggerByTag(string objectTag)
    {
        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return null;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for(int t = 0; t < transforms.Length; t++)
            {
                GameObject obj = transforms[t].gameObject;
                if(!obj.CompareTag(objectTag))
                    continue;

                CollisionTrigger trigger = obj.GetComponent<CollisionTrigger>();
                if(trigger == null)
                    trigger = obj.GetComponentInChildren<CollisionTrigger>(true);
                if(trigger == null)
                    trigger = obj.GetComponentInParent<CollisionTrigger>();

                if(trigger != null)
                    return trigger;
            }
        }

        return null;
    }

    private void ProcessHammerProgress()
    {
        CollisionTrigger hammerTrigger = GetHammerCollisionTriggerFromSourceScene();
        if(hammerTrigger == null || activeDroppedItem == null || activeDroppedItem.slot == null){
            Debug.Log("No hammer trigger or dropped item slot");
            return;
        }
        if(activeDroppedItem.slot.item == null)
        {
            Debug.Log("No item in dropped item slot");
            return;
        }

        while(hammerTrigger.triggerCount > 0)
        {
            hammerTrigger.triggerCount--;
            hammerHitProgress++;
            Debug.Log("Hammer hit progress: " + hammerHitProgress);
        }

        if(hammerHitProgress < Mathf.Max(1, hammerHitsToForge))
            return;

        hammerHitProgress = 0;
        TryConvertDroppedItemToRecipeOutput();
    }

    private void TryConvertDroppedItemToRecipeOutput()
    {
        if(activeDroppedItem == null || activeDroppedItem.slot == null || activeDroppedItem.slot.item == null)
            return;

        Item currentItem = activeDroppedItem.slot.item;
        Debug.Log("Current item: " + currentItem.itemName);
        if(!TryGetRecipeForInputItem(currentItem.itemName, out Recipe matchedRecipe))
            return;

        Debug.Log("Matched recipe: " + matchedRecipe.outputItems[0].item.itemName);
        Item.Destroy(activeDroppedItem.slot.item);
        activeDroppedItem.slot.item = Item.InstantiateCopy(matchedRecipe.outputItems[0].item);
        activeDroppedItem.slot.item.quantity = Mathf.Max(1, matchedRecipe.outputItems[0].quantity);
        activeDroppedItem.RefreshFromSlot();
    }

    private bool TryGetRecipeForInputItem(string inputItemName, out Recipe matchedRecipe)
    {
        matchedRecipe = null;
        if(string.IsNullOrWhiteSpace(inputItemName) || recipes == null || recipes.Count == 0)
            return false;

        foreach(Recipe candidate in recipes)
        {
            if(candidate == null || candidate.inputItems == null || candidate.outputItems == null)
                continue;
            if(candidate.inputItems.Count == 0 || candidate.outputItems.Count == 0)
                continue;
            if(candidate.inputItems[0] == null || candidate.outputItems[0] == null)
                continue;
            if(candidate.inputItems[0].item == null || candidate.outputItems[0].item == null)
                continue;

            if(string.Equals(candidate.inputItems[0].item.itemName, inputItemName, System.StringComparison.Ordinal))
            {
                matchedRecipe = candidate;
                return true;
            }
        }

        return false;
    }

    private void ProcessCollectorPickup()
    {
        CollisionTrigger collectorTrigger = GetCollectorCollisionTriggerFromSourceScene();
        if(collectorTrigger == null || activeDroppedItem == null || activeDroppedItem.slot == null)
            return;

        while(collectorTrigger.triggerCount > 0)
        {
            collectorTrigger.triggerCount--;
            if(!TryMoveDroppedItemToBlacksmithOutput())
                break;
        }
    }

    private bool TryMoveDroppedItemToBlacksmithOutput()
    {
        if(activeDroppedItem == null || activeDroppedItem.slot == null || activeDroppedItem.slot.item == null)
            return false;

        Inventory blacksmithInventory = GetComponent<Inventory>();
        if(blacksmithInventory == null || blacksmithInventory.inventorySlots == null)
            return false;

        Item movedItem = activeDroppedItem.slot.item;
        foreach(InventorySlot slot in blacksmithInventory.inventorySlots)
        {
            if(slot == null || !string.Equals(slot.groupName, outputGroupName, System.StringComparison.Ordinal))
                continue;

            if(slot.AddItem(ref movedItem, blacksmithInventory.triggersObjectives, blacksmithInventory))
            {
                activeDroppedItem.slot.item = movedItem;
                activeDroppedItem.RefreshFromSlot();
                if(activeDroppedItem.slot.item == null)
                    Destroy(activeDroppedItem.gameObject);
                return true;
            }
        }

        activeDroppedItem.slot.item = movedItem;
        return false;
    }
}
