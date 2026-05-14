using System.Collections;
using System.Collections.Generic;
using UnityEngine;


//Abstract class for building requirements
public abstract class BuildingRequirements : MonoBehaviour
{
    public abstract bool checkRequirement(Building building);
    public abstract bool checkCellRequirement(Building building, int cellIndex);
    public abstract void onBuildingPlaced(Building building);
    public abstract void onBuildingDemolished(Building building);
    public virtual string getBuildFailureReason(Building building){
        return "Cannot build this.";
    }
    // Most requirements should still be true after placement.
    // Override for placement-only rules that should not block demolition.
    public virtual bool shouldValidateOnDemolish(Building building){
        return true;
    }
}