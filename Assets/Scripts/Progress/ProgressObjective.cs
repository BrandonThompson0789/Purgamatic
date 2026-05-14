using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "New Progress Objective", menuName = "Create New Objective")]
public class ProgressObjective : ScriptableObject
{
    public enum TriggerType{
        OnBuildingPlaced,
        OnBuildingDemolished,
        OnItemCollected
    }

    [SerializeField] private string objectiveId = "objective.id";
    [SerializeField] private string displayName = "Objective";
    [SerializeField] private string description = "Objective Description";
    [SerializeField] private TriggerType triggerType = TriggerType.OnBuildingPlaced;
    [SerializeField] private string targetName = "";
    [SerializeField] private int requiredCount = 1;
    [SerializeField] private Sprite icon;
    [SerializeField] private List<ProgressObjective> dependencies = new List<ProgressObjective>();

    public string ObjectiveId => objectiveId;
    public string DisplayName => displayName;   
    public string Description => description;
    public Sprite Icon => icon;
    public TriggerType EventType => triggerType;
    public string TargetName => targetName;
    public int RequiredCount => Mathf.Max(1, requiredCount);
    public List<ProgressObjective> Dependencies => dependencies;
    
    public bool Matches(Building building)
    {
        if(building == null)
            return false;
        if(string.IsNullOrEmpty(targetName))
            return true;
        return building.buildingName == targetName;
    }

    public bool Matches(Item item)
    {
        if(item == null)
            return false;
        if(string.IsNullOrEmpty(targetName))
            return true;
        return item.itemName == targetName;
    }
}
