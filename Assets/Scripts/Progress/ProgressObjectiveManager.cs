using System.Collections.Generic;
using UnityEngine;

public class ProgressObjectiveManager : MonoBehaviour
{
    public static ProgressObjectiveManager Instance { get; private set; }

    [SerializeField] private List<ProgressObjective> objectives = new List<ProgressObjective>();

    private readonly Dictionary<string, int> objectiveProgress = new Dictionary<string, int>();
    private readonly HashSet<string> completedObjectives = new HashSet<string>();

    public IReadOnlyDictionary<string, int> ObjectiveProgress => objectiveProgress;
    public IReadOnlyCollection<string> CompletedObjectives => completedObjectives;

    private void Awake()
    {
        if(Instance != null && Instance != this){
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializeObjectives();
    }

    private void InitializeObjectives()
    {
        objectiveProgress.Clear();
        completedObjectives.Clear();

        foreach(ProgressObjective objective in objectives){
            if(objective == null || string.IsNullOrEmpty(objective.ObjectiveId))
                continue;
            if(!objectiveProgress.ContainsKey(objective.ObjectiveId))
                objectiveProgress.Add(objective.ObjectiveId, 0);
        }
    }

    public static void NotifyTrigger(ProgressObjective.TriggerType triggerType, Building building)
    {
        if(Instance == null)
            return;
        Debug.Log($"Notifying trigger: {triggerType} for building: {building.buildingName}");
        Instance.ProcessBuildingTrigger(triggerType, building);
    }

    public static void NotifyTrigger(ProgressObjective.TriggerType triggerType, Item item)
    {
        NotifyTrigger(triggerType, item, item.quantity);
    }

    public static void NotifyTrigger(ProgressObjective.TriggerType triggerType, Item item, int quantity)
    {
        if(Instance == null)
            return;
        Debug.Log($"Notifying trigger: {triggerType} for item: {item.itemName}");
        Instance.ProcessItemTrigger(triggerType, item, quantity);
    }

    public static void CompleteObjective(string objectiveId)
    {
        if(Instance == null || string.IsNullOrEmpty(objectiveId))
            return;
        Instance.MarkCompleted(objectiveId);
    }

    public static bool IsObjectiveCompleted(string objectiveId)
    {
        if(Instance == null || string.IsNullOrEmpty(objectiveId))
            return false;
        return Instance.completedObjectives.Contains(objectiveId);
    }

    public static int GetObjectiveProgress(string objectiveId)
    {
        if(Instance == null || string.IsNullOrEmpty(objectiveId))
            return 0;
        if(!Instance.objectiveProgress.TryGetValue(objectiveId, out int progress))
            return 0;
        return progress;
    }

    private void ProcessBuildingTrigger(ProgressObjective.TriggerType triggerType, Building building)
    {
        if(building == null)
            return;

        foreach(ProgressObjective objective in objectives){
            if(objective == null)
                continue;
            if(objective.EventType != triggerType)
                continue;
            if(!objective.Matches(building))
                continue;

            AddProgress(objective.ObjectiveId, objective.RequiredCount, 1);
        }
    }

    private void ProcessItemTrigger(ProgressObjective.TriggerType triggerType, Item item, int quantity)
    {
        if(item == null)
            return;

        foreach(ProgressObjective objective in objectives){
            if(objective == null)
                continue;
            if(objective.EventType != triggerType)
                continue;
            if(!objective.Matches(item))
                continue;

            AddProgress(objective.ObjectiveId, objective.RequiredCount, Mathf.Max(1, quantity), true);
        }
    }

    private void AddProgress(string objectiveId, int requiredCount, int delta, bool setCount=false)
    {
        if(string.IsNullOrEmpty(objectiveId))
            return;
        if(completedObjectives.Contains(objectiveId))
            return;
        if(!objectiveProgress.ContainsKey(objectiveId))
            objectiveProgress.Add(objectiveId, 0);

        if(setCount){
            objectiveProgress[objectiveId] = requiredCount;
        }else{
            objectiveProgress[objectiveId] += delta;
        }
        if(objectiveProgress[objectiveId] >= Mathf.Max(1, requiredCount))
            MarkCompleted(objectiveId);
    }

    private void MarkCompleted(string objectiveId)
    {
        if(string.IsNullOrEmpty(objectiveId))
            return;
        completedObjectives.Add(objectiveId);
        NotificationManager.AddNotification(new Notification(GetObjective(objectiveId).Icon, $"{GetObjective(objectiveId).DisplayName} completed"));
    }

    private ProgressObjective GetObjective(string objectiveId)
    {
        foreach(ProgressObjective objective in objectives){
            if(objective == null)
                continue;
            if(objective.ObjectiveId == objectiveId)
                return objective;
        }
        return null;
    }
}
