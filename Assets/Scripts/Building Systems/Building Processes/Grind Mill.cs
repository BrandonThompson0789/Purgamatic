using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BuildingProcess_GrindMill : BuildingProcess
{
    [Serializable]
    private class GrindMillTriggerConfig
    {
        [SerializeField] public string objectTag;
        [SerializeField] public float progressionAmount = 0.25f;
    }

    [SerializeField] private string sourceSceneName = "Grind Mill Scene";
    [SerializeField] private string inputGroupName = "input";
    [SerializeField] private string outputGroupName = "output";
    [SerializeField] private List<Recipe> recipes = new List<Recipe>();
    [SerializeField] private List<GrindMillTriggerConfig> triggerConfigs = new List<GrindMillTriggerConfig>
    {
        new GrindMillTriggerConfig { objectTag = "GrindMillTrigger1", progressionAmount = 0.25f },
        new GrindMillTriggerConfig { objectTag = "GrindMillTrigger2", progressionAmount = 0.25f },
        new GrindMillTriggerConfig { objectTag = "GrindMillTrigger3", progressionAmount = 0.25f },
        new GrindMillTriggerConfig { objectTag = "GrindMillTrigger4", progressionAmount = 0.25f }
    };

    private Recipe currentRecipe;
    private readonly List<CollisionTrigger> cachedTriggers = new List<CollisionTrigger>();
    private readonly List<GameObject> cachedTriggerObjects = new List<GameObject>();
    private readonly List<bool> triggerHitThisCycle = new List<bool>();

    public override void execute()
    {
        if(state != ProcessState.idle)
            return;

        Inventory buildingInventory = GetComponent<Inventory>();
        if(buildingInventory == null || buildingInventory.inventorySlots == null)
        {
            state = ProcessState.failed;
            return;
        }

        if(!TryGetRecipeFromInput(buildingInventory.inventorySlots, out Recipe matchedRecipe))
            return;

        Recipe.removeRequiredItems(matchedRecipe, ref buildingInventory.inventorySlots, inputGroupName);
        currentRecipe = matchedRecipe;
        progressNormalized = 0f;
        startTime = Time.time;
        endTime = 0f;

        EnsureTriggerCache();
        ResetTriggerCycle();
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
                ProcessTriggers();
                if(progressNormalized >= 1f)
                    state = ProcessState.completed;
                break;
            case ProcessState.completed:
                TryStoreRecipeOutput();
                break;
            case ProcessState.paused:
                break;
            case ProcessState.failed:
            default:
                break;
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
            if(!Recipe.canProduceOutput(recipe, inventorySlots, inputGroupName))
                continue;

            matchedRecipe = recipe;
            return true;
        }

        return false;
    }

    private void ProcessTriggers()
    {
        EnsureTriggerCache();
        if(cachedTriggers.Count == 0)
            return;

        bool anyTriggerActivated = false;
        int hitCount = 0;

        for(int i = 0; i < cachedTriggers.Count; i++)
        {
            if(triggerHitThisCycle[i])
            {
                hitCount++;
                continue;
            }

            CollisionTrigger trigger = cachedTriggers[i];
            if(trigger == null)
                continue;

            if(trigger.triggerCount <= 0)
                continue;

            trigger.triggerCount = 0;
            triggerHitThisCycle[i] = true;
            hitCount++;
            anyTriggerActivated = true;

            float increase = Mathf.Max(0f, triggerConfigs[i].progressionAmount);
            progressNormalized = Mathf.Clamp01(progressNormalized + increase);
            SetTriggerActive(i, false);
        }

        if(anyTriggerActivated && hitCount >= cachedTriggers.Count)
            ResetTriggerCycle();
    }

    private void TryStoreRecipeOutput()
    {
        if(currentRecipe == null)
            return;

        Inventory buildingInventory = GetComponent<Inventory>();
        if(buildingInventory == null || buildingInventory.inventorySlots == null)
        {
            state = ProcessState.failed;
            return;
        }

        List<Item> outputItems = Recipe.produceOutput(currentRecipe);
        if(!buildingInventory.canItemsBeAddedCleanly(outputItems, outputGroupName))
        {
            Item.Destroy(outputItems);
            return;
        }

        buildingInventory.addItems(ref outputItems, outputGroupName);
        Item.Destroy(outputItems);

        currentRecipe = null;
        progressNormalized = 0f;
        startTime = 0f;
        endTime = 0f;
        ResetTriggerCycle();
        state = ProcessState.idle;
    }

    private void EnsureTriggerCache()
    {
        if(cachedTriggers.Count == 4 && cachedTriggerObjects.Count == 4 && triggerHitThisCycle.Count == 4)
            return;

        cachedTriggers.Clear();
        cachedTriggerObjects.Clear();
        triggerHitThisCycle.Clear();

        Scene sourceScene = SceneManager.GetSceneByName(sourceSceneName);
        if(!sourceScene.IsValid() || !sourceScene.isLoaded)
            return;

        GameObject[] roots = sourceScene.GetRootGameObjects();
        for(int i = 0; i < triggerConfigs.Count; i++)
        {
            string targetTag = triggerConfigs[i].objectTag;
            CollisionTrigger foundTrigger = null;
            GameObject foundObject = null;

            for(int r = 0; r < roots.Length; r++)
            {
                Transform[] transforms = roots[r].GetComponentsInChildren<Transform>(true);
                for(int t = 0; t < transforms.Length; t++)
                {
                    GameObject candidate = transforms[t].gameObject;
                    if(string.IsNullOrWhiteSpace(targetTag) || !candidate.CompareTag(targetTag))
                        continue;

                    foundObject = candidate;
                    foundTrigger = foundObject.GetComponent<CollisionTrigger>();
                    if(foundTrigger == null)
                        foundTrigger = foundObject.GetComponentInChildren<CollisionTrigger>(true);
                    if(foundTrigger == null)
                        foundTrigger = foundObject.GetComponentInParent<CollisionTrigger>();
                    break;
                }

                if(foundTrigger != null || foundObject != null)
                    break;
            }

            cachedTriggers.Add(foundTrigger);
            cachedTriggerObjects.Add(foundObject);
            triggerHitThisCycle.Add(false);
        }
    }

    private void ResetTriggerCycle()
    {
        for(int i = 0; i < triggerHitThisCycle.Count; i++)
        {
            triggerHitThisCycle[i] = false;
            CollisionTrigger trigger = cachedTriggers[i];
            if(trigger != null)
                trigger.triggerCount = 0;

            SetTriggerActive(i, true);
        }
    }

    private void SetTriggerActive(int index, bool isActive)
    {
        if(index < 0 || index >= cachedTriggerObjects.Count)
            return;
        if(cachedTriggerObjects[index] == null)
            return;

        cachedTriggerObjects[index].SetActive(isActive);
    }
}
