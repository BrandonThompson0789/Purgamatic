using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BuildingType = Building.BuildingType;

public class BuildingRequirement_OnBuildingByName : BuildingRequirements
{
    [SerializeField] bool _isSatisfied = false;
    public bool isSatisfied => _isSatisfied;
    
    [Tooltip("If true, the requirement is negated.")]
    public bool negate=false;
    [Tooltip("The building type to check for on.")]
    public List<string> onBuildingNames = new List<string>();

    public override bool checkRequirement(Building building)
    {
        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int gridPos = GridManager.Instance.WorldToGrid(building.transform.position - centerOffset);
        bool result = true;
        for(int i=0; i< building.occupiedCellOffsets.Length; i++){
            if(!checkCellRequirement(building, i)){
                result = false;
                break;
            }
        }
        _isSatisfied = result;
        return _isSatisfied;
    }

    public override bool checkCellRequirement(Building building, int cellIndex)
    {
        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int gridPos = GridManager.Instance.WorldToGrid(building.transform.position - centerOffset);
        Vector2Int cellPos = gridPos + building.occupiedCellOffsets[cellIndex];
        List<GameObject> occupants = new List<GameObject>();
        GridManager.Instance.CollectOccupantsAtCell(cellPos, occupants);
        bool result = negate==true ? true : false;
        foreach(var occupant in occupants){
            if(occupant != null && occupant.TryGetComponent<Building>(out var buildingComponent) && onBuildingNames.Contains(buildingComponent.buildingName)){
                result = !negate;
                break;
            }
        }
        return result;
    }

    public override bool shouldValidateOnDemolish(Building building){
        // Negated overlap rules are typically "placement only"
        // (e.g. platform cannot be placed where another building already exists).
        return !negate;
    }

    public override void onBuildingPlaced(Building building)
    {
    }

    public override void onBuildingDemolished(Building building)
    {
    }

    public override string getBuildFailureReason(Building building)
    {
        if(negate){
            return "Cannot build on any of the following buildings: " + string.Join(", ", onBuildingNames) + ".";
        }else{
            return "Must build on one of the following buildings: " + string.Join(", ", onBuildingNames) + ".";
        }
    }
}