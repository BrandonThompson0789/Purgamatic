using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ProgressUI : MonoBehaviour
{
    public Building building;
    private BuildingProcess[] buildingProcesses;

    public void SetBuilding(Building newBuilding){
        building = newBuilding;
        buildingProcesses = building.GetComponentsInChildren<BuildingProcess>(true);
    }

    void Update(){
        float progressNormalized = 0f;
        int workingProcesses = 0;
        foreach(BuildingProcess buildingProcess in buildingProcesses){
            if(buildingProcess.state == BuildingProcess.ProcessState.ignored)
                continue;
            if(buildingProcess.state == BuildingProcess.ProcessState.running ||
            buildingProcess.state == BuildingProcess.ProcessState.paused)
                progressNormalized += buildingProcess.progressNormalized;
            workingProcesses++;
        }
        progressNormalized /= workingProcesses;
        transform.GetComponent<Image>().fillAmount = progressNormalized;
    }
}
