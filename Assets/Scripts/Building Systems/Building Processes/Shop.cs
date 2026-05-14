using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BuildingProcess_Shop : BuildingProcess
{
    private const int MaxShopOutputs = 3;

    [SerializeField] private string sourceSceneName = "Shop Scene";
    [SerializeField] private string inputGroupName = "input";
    [SerializeField] private string outputGroupName = "output";
    [SerializeField] private string shopDragPlaneTag = "ShopDragplane";
    [SerializeField] private List<Recipe> recipes = new List<Recipe>();

    private readonly List<GameObject> activeChoiceRoots = new List<GameObject>();
    private readonly List<RecipePair> validOutputsBuffer = new List<RecipePair>();

    private CollisionTrigger cachedCollectorTrigger;
    private Transform cachedDragPlaneTransform;
    private bool warnedShopSpawnPrereq;

    public override void execute()
    {
        if(state != ProcessState.idle)
            return;

        Inventory buildingInventory = GetComponent<Inventory>();
        if(buildingInventory == null || buildingInventory.inventorySlots == null)
            return;

        if(!TryGetRecipeFromInput(buildingInventory.inventorySlots, out Recipe matchedRecipe))
            return;

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return;

        if(GetShopCollectorFromSourceScene() == null)
        {
            Debug.LogWarning("Shop: no ShopCollector with CollisionTrigger found in '" + sourceSceneName + "'.", this);
            return;
        }

        FillValidOutputPairs(matchedRecipe);
        if(validOutputsBuffer.Count == 0)
            return;

        if(!TryValidateShopSpawnersReady(sourceScene))
        {
            if(!warnedShopSpawnPrereq)
            {
                warnedShopSpawnPrereq = true;
                Debug.LogWarning(
                    "Shop: need one tagged ObjectSpawner per reward (ShopSpawner1 … ShopSpawner" + validOutputsBuffer.Count +
                    ") in '" + sourceSceneName + "', each with a prefab and room under Max Active Spawned Objects. Fix the scene to stop this message.",
                    this);
            }

            return;
        }

        warnedShopSpawnPrereq = false;

        List<Item> refundCopies = CloneInputItemsFromRecipe(matchedRecipe);
        Recipe.removeRequiredItems(matchedRecipe, ref buildingInventory.inventorySlots, inputGroupName);

        if(!TrySpawnAndConfigureChoices(sourceScene))
        {
            buildingInventory.addItems(ref refundCopies, inputGroupName);
            foreach(Item leftover in refundCopies)
                Item.Destroy(leftover);
            refundCopies.Clear();
            return;
        }

        CollisionTrigger collectorTrigger = GetShopCollectorFromSourceScene();
        if(collectorTrigger != null)
        {
            if(collectorTrigger.targetObjects == null)
                collectorTrigger.targetObjects = new List<GameObject>();
            collectorTrigger.triggerCount = 0;
            collectorTrigger.lastTriggeredTarget = null;
            foreach(GameObject choiceRoot in activeChoiceRoots)
            {
                if(choiceRoot != null)
                    collectorTrigger.targetObjects.Add(choiceRoot);
            }
        }

        progressNormalized = 1f;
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
                ProcessRunning();
                break;
            case ProcessState.completed:
            case ProcessState.paused:
            case ProcessState.failed:
            default:
                break;
        }
    }

    private void ProcessRunning()
    {
        activeChoiceRoots.RemoveAll(static r => r == null);
        if(activeChoiceRoots.Count == 0)
        {
            ClearShopCollectorTargets();
            state = ProcessState.idle;
            progressNormalized = 0f;
            return;
        }

        CollisionTrigger collectorTrigger = GetShopCollectorFromSourceScene();
        if(collectorTrigger == null)
            return;

        while(collectorTrigger.triggerCount > 0)
        {
            collectorTrigger.triggerCount--;
            GameObject pickRoot = collectorTrigger.lastTriggeredTarget;
            collectorTrigger.lastTriggeredTarget = null;

            if(pickRoot == null || !activeChoiceRoots.Contains(pickRoot))
                continue;

            DroppedItem droppedItem = pickRoot.GetComponentInChildren<DroppedItem>(true);
            if(droppedItem == null || droppedItem.slot == null)
                continue;

            if(!TryMoveDroppedItemToShopOutput(droppedItem))
            {
                collectorTrigger.triggerCount++;
                break;
            }

            ClearShopCollectorTargets();
            DestroyUnpickedChoices(pickRoot);
            if(droppedItem.slot.item == null)
                Destroy(pickRoot);

            activeChoiceRoots.Clear();
            state = ProcessState.idle;
            progressNormalized = 0f;
            return;
        }
    }

    private bool TryGetRecipeFromInput(List<InventorySlot> inventorySlots, out Recipe matchedRecipe)
    {
        matchedRecipe = null;
        if(recipes == null)
            return false;

        foreach(Recipe recipe in recipes)
        {
            if(recipe == null)
                continue;
            if(recipe.outputItems == null || recipe.outputItems.Count == 0)
                continue;
            if(!HasAtLeastOneValidOutput(recipe))
                continue;
            if(!Recipe.canProduceOutput(recipe, inventorySlots, inputGroupName))
                continue;

            matchedRecipe = recipe;
            return true;
        }

        return false;
    }

    private static bool HasAtLeastOneValidOutput(Recipe recipe)
    {
        if(recipe.outputItems == null)
            return false;

        for(int i = 0; i < recipe.outputItems.Count; i++)
        {
            RecipePair pair = recipe.outputItems[i];
            if(pair != null && pair.item != null && pair.quantity > 0)
                return true;
        }

        return false;
    }

    private static List<Item> CloneInputItemsFromRecipe(Recipe recipe)
    {
        List<Item> items = new List<Item>();
        if(recipe?.inputItems == null)
            return items;

        foreach(RecipePair pair in recipe.inputItems)
        {
            if(pair?.item == null || pair.quantity <= 0)
                continue;
            Item copy = Item.InstantiateCopy(pair.item);
            copy.quantity = pair.quantity;
            items.Add(copy);
        }

        return items;
    }

    private void FillValidOutputPairs(Recipe recipe)
    {
        validOutputsBuffer.Clear();
        if(recipe?.outputItems == null)
            return;

        for(int i = 0; i < recipe.outputItems.Count && validOutputsBuffer.Count < MaxShopOutputs; i++)
        {
            RecipePair pair = recipe.outputItems[i];
            if(pair != null && pair.item != null && pair.quantity > 0)
                validOutputsBuffer.Add(pair);
        }
    }

    private bool TryValidateShopSpawnersReady(Scene sourceScene)
    {
        for(int i = 0; i < validOutputsBuffer.Count; i++)
        {
            ObjectSpawner spawner = GetSpawnerByTagFromScene(sourceScene, $"ShopSpawner{i + 1}");
            if(spawner == null || !spawner.CanSpawn())
                return false;
        }

        return true;
    }

    private bool TrySpawnAndConfigureChoices(Scene sourceScene)
    {
        activeChoiceRoots.Clear();

        if(!sourceScene.IsValid() || !sourceScene.isLoaded || validOutputsBuffer.Count == 0)
            return false;

        for(int i = 0; i < validOutputsBuffer.Count; i++)
        {
            ObjectSpawner spawner = GetSpawnerByTagFromScene(sourceScene, $"ShopSpawner{i + 1}");
            if(spawner == null || !spawner.CanSpawn())
            {
                CleanupSpawnedChoices();
                return false;
            }

            GameObject spawnedObject = spawner.SpawnObject();
            if(spawnedObject == null)
            {
                CleanupSpawnedChoices();
                return false;
            }

            DroppedItem droppedItem = spawnedObject.GetComponentInChildren<DroppedItem>(true);
            if(droppedItem == null || droppedItem.slot == null)
            {
                Debug.LogWarning("Shop spawned object is missing DroppedItem or DroppedItem.slot.", spawnedObject);
                Destroy(spawnedObject);
                CleanupSpawnedChoices();
                return false;
            }

            Item transferItem = Item.InstantiateCopy(validOutputsBuffer[i].item);
            transferItem.quantity = Mathf.Max(1, validOutputsBuffer[i].quantity);

            Item.Destroy(droppedItem.slot.item);
            droppedItem.slot.item = transferItem;
            droppedItem.SetLifeTime(0f);
            droppedItem.RefreshFromSlot();

            InteractableObject interactable = spawnedObject.GetComponentInChildren<InteractableObject>(true);
            if(interactable == null)
                interactable = spawnedObject.AddComponent<InteractableObject>();
            Transform dragPlaneTransform = GetDragPlaneTransformFromSourceScene();
            if(dragPlaneTransform != null)
                interactable.SetDragPlaneTransform(dragPlaneTransform);
            interactable.ConfigureUprightStabilization(0f, 0f, 0f);

            activeChoiceRoots.Add(spawnedObject);
        }

        return activeChoiceRoots.Count > 0;
    }

    private void CleanupSpawnedChoices()
    {
        for(int i = 0; i < activeChoiceRoots.Count; i++)
        {
            if(activeChoiceRoots[i] != null)
                Destroy(activeChoiceRoots[i]);
        }

        activeChoiceRoots.Clear();
    }

    private void DestroyUnpickedChoices(GameObject pickedRoot)
    {
        for(int i = 0; i < activeChoiceRoots.Count; i++)
        {
            GameObject root = activeChoiceRoots[i];
            if(root == null || root == pickedRoot)
                continue;
            Destroy(root);
        }
    }

    private void ClearShopCollectorTargets()
    {
        CollisionTrigger collectorTrigger = GetShopCollectorFromSourceScene();
        if(collectorTrigger == null || collectorTrigger.targetObjects == null)
            return;

        for(int i = 0; i < activeChoiceRoots.Count; i++)
        {
            GameObject root = activeChoiceRoots[i];
            if(root != null)
                collectorTrigger.targetObjects.Remove(root);
        }
    }

    private bool TryMoveDroppedItemToShopOutput(DroppedItem activeDroppedItem)
    {
        if(activeDroppedItem == null || activeDroppedItem.slot == null || activeDroppedItem.slot.item == null)
            return false;

        Inventory shopInventory = GetComponent<Inventory>();
        if(shopInventory == null || shopInventory.inventorySlots == null)
            return false;

        Item movedItem = activeDroppedItem.slot.item;
        foreach(InventorySlot slot in shopInventory.inventorySlots)
        {
            if(slot == null || !string.Equals(slot.groupName, outputGroupName, System.StringComparison.Ordinal))
                continue;

            if(slot.AddItem(ref movedItem, shopInventory.triggersObjectives, shopInventory))
            {
                activeDroppedItem.slot.item = movedItem;
                activeDroppedItem.RefreshFromSlot();
                return true;
            }
        }

        activeDroppedItem.slot.item = movedItem;
        return false;
    }

    private ObjectSpawner GetSpawnerByTagFromScene(Scene sourceScene, string objectTag)
    {
        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for(int t = 0; t < transforms.Length; t++)
            {
                GameObject obj = transforms[t].gameObject;
                if(!obj.CompareTag(objectTag))
                    continue;

                ObjectSpawner spawner = obj.GetComponent<ObjectSpawner>();
                if(spawner == null)
                    spawner = obj.GetComponentInChildren<ObjectSpawner>(true);
                if(spawner != null)
                    return spawner;
            }
        }

        return null;
    }

    private CollisionTrigger GetShopCollectorFromSourceScene()
    {
        if(cachedCollectorTrigger != null)
            return cachedCollectorTrigger;

        cachedCollectorTrigger = GetCollisionTriggerByTagFromScene("ShopCollector");
        return cachedCollectorTrigger;
    }

    private CollisionTrigger GetCollisionTriggerByTagFromScene(string objectTag)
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

    private Transform GetDragPlaneTransformFromSourceScene()
    {
        if(cachedDragPlaneTransform != null)
            return cachedDragPlaneTransform;

        if(string.IsNullOrWhiteSpace(shopDragPlaneTag))
            return null;

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return null;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for(int t = 0; t < transforms.Length; t++)
            {
                if(!transforms[t].CompareTag(shopDragPlaneTag))
                    continue;

                cachedDragPlaneTransform = transforms[t];
                return cachedDragPlaneTransform;
            }
        }

        return null;
    }
}
