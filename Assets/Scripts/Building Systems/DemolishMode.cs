using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DemolishMode : MonoBehaviour
{
    [SerializeField] public bool demolishMode = false;
    public static DemolishMode Instance;

    void Awake(){
        Instance = this;
    }   

    // Update is called once per frame
    void Update()
    {
        if(demolishMode){
            if(Input.GetMouseButtonDown(0)){
                //Check that cursor is not over an UI elements
                if(!(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())){
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    RaycastHit hit;
                    if(Physics.Raycast(ray, out hit)){
                        // Walk up from the collider so we resolve the building that owns this mesh,
                        // not the first Building under a shared parent (e.g. pre-placed starting base).
                        Building building = hit.collider.GetComponentInParent<Building>(true);
                        if(building != null){
                            if(building.demolish())
                                ProgressObjectiveManager.NotifyTrigger(ProgressObjective.TriggerType.OnBuildingDemolished, building);
                        }
                    }
                }
            }
            if(Input.GetKeyDown(KeyCode.Escape))
                disableDemolishMode();
        }
        
    }

    public void enableDemolishMode(){
        if(BuildMode.Instance.selectedPrefab != null){
            BuildMode.Instance.SetSelectedBuilding(null);
        }
        demolishMode = true;
    }

    public void disableDemolishMode(){
        demolishMode = false;
        //Find UI Toggle with tag "DemolishModeToggle" and set it to false
        Toggle demolishModeToggle = GameObject.FindGameObjectWithTag("DemolishModeToggle").GetComponent<Toggle>();
        demolishModeToggle.isOn = false;
    }

    public void toggleDemolishMode(){
        if(demolishMode){
            disableDemolishMode();
        }else{
            enableDemolishMode();
        }
    }

    public void setDemolishMode(bool value){
        if(value){
            enableDemolishMode();
        }else{
            disableDemolishMode();
        }
    }
}
