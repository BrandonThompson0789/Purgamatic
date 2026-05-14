using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BuildingType = Building.BuildingType;

public class BuildingRequirement_IsAdjacent : BuildingRequirements
{
    [SerializeField] bool _isSatisfied = false;
    public bool isSatisfied => _isSatisfied;
    
    [Tooltip("If true, the requirement is negated.")]
    public bool negate=false;
    [Tooltip("The building type to check for touching.")]
    public BuildingType adjacentBuildingType = BuildingType.Platform;
    [Tooltip("Include diagonals in the check.")]
    public bool includeDiagonals = false;


    public override bool checkRequirement(Building building)
    {
        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int gridPos = GridManager.Instance.WorldToGrid(building.transform.position - centerOffset);
        bool result = false;
        for(int i=0; i< building.occupiedCellOffsets.Length; i++){
            if(checkCellRequirement(building, i)){
                result = true;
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
        bool result = false;
            
        Vector2Int cellPos = gridPos + building.occupiedCellOffsets[cellIndex];
        for(int x = -1; x <= 1; x++){
            for(int y = -1; y <= 1; y++){
                
                if(x == 0 && y == 0) continue;
                if(!includeDiagonals && Mathf.Abs(x) == Mathf.Abs(y)) continue;

                Vector2Int adjacentCellPos = cellPos + new Vector2Int(x, y);
                if(negate==false && 
                GridManager.Instance.cellContainsBuildingType(adjacentCellPos, adjacentBuildingType)){
                    result = true;
                    break;
                }
                if(negate==true && 
                !GridManager.Instance.cellContainsBuildingType(adjacentCellPos, adjacentBuildingType)){
                    result = true;
                    break;
                }
            }
        }
        
        _isSatisfied = result;
        return _isSatisfied;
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
            return "Cannot build adjacent to a " + adjacentBuildingType.ToString() + ".";
        }else{
            return "Must build adjacent to a " + adjacentBuildingType.ToString() + ".";
        }
    }
}