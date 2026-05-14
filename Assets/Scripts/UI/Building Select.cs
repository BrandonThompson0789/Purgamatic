using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class BuildingSelect : MonoBehaviour
{
    public Building currentBuilding;
    public GameObject buildingUI;
    private BuildMode buildMode;

    void Start(){
        buildMode = GameObject.Find("Building Mode").GetComponent<BuildMode>();
    }

    public void Update(){
        if(DemolishMode.Instance.demolishMode)
            return;
        if(!Input.GetMouseButtonDown(0))
            return;
        if(buildMode.selectedPrefab!=null)
            return;
        if(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if(currentBuilding!=null){
            //Unhighlight the building
            buildingUI.SetActive(false);
            ClearBuildingUIContent();
            currentBuilding.GetComponent<Renderer>().material.color = Color.white;
            currentBuilding = null;
        }

        Building building = GetBuildingFromRaycast();
        if(building!=null && building.BuildingUI!=null){
            currentBuilding = building;
            buildingUI.SetActive(true);
            PopulateBuildingUI(currentBuilding);
            //Highlight the building
            building.GetComponent<Renderer>().material.color = Color.yellow;
        }
    }

    //Populate the building UI with the building's data
    void PopulateBuildingUI(Building building){
        buildingUI.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = building.buildingName;
        Transform content = buildingUI.transform.GetChild(0).GetComponent<Transform>();
        if(content == null){
            Debug.LogWarning("Building UI Content panel was not found.");
            return;
        }

        ClearBuildingUIContent();
        GameObject contentInstance = Instantiate(building.BuildingUI, content);

        //auto set any inventory UI elements to the current building's inventory
        Inventory inventory = building.GetComponent<Inventory>();
        if(inventory != null){
            // Pull all slot UIs, including nested children in the instantiated prefab.
            InventorySlotUI[] inventorySlotUIs = contentInstance.GetComponentsInChildren<InventorySlotUI>(true);
            foreach(InventorySlotUI inventorySlotUI in inventorySlotUIs)
                inventorySlotUI.SetInventory(inventory);
        }
        ProgressUI[] progressUIs = contentInstance.GetComponentsInChildren<ProgressUI>(true);
        foreach(ProgressUI progressUI in progressUIs)
            progressUI.SetBuilding(building);

        RectTransform rectTransform = contentInstance.GetComponent<RectTransform>();

        //Increase BuildingUI size by size of new content
        RectTransform windowRect = buildingUI.GetComponent<RectTransform>();
        if(windowRect == null)
            return;
        windowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, windowRect.rect.width + rectTransform.rect.width);
        windowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, windowRect.rect.height + rectTransform.rect.height);
    }

    void ClearBuildingUIContent(){
        Transform content = buildingUI.transform.GetChild(0).GetComponent<Transform>();
        //Reduce BuildingUI size by size of content
        RectTransform windowRect = buildingUI.GetComponent<RectTransform>();
        RectTransform contentRect = content.GetComponent<RectTransform>();
        if(windowRect == null)
            return;
        windowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, windowRect.rect.width - contentRect.rect.width);
        windowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, windowRect.rect.height - contentRect.rect.height);
        if(content == null)
            return;

        for(int i = content.childCount - 1; i >= 0; i--){
            Destroy(content.GetChild(i).gameObject);
        }
    }

    Building GetBuildingFromRaycast(){
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if(Physics.Raycast(ray, out hit)){
            // Resolve buildings attached to the hit object or any of its parents.
            return hit.collider.GetComponentInParent<Building>();
        }
        return null;
    }
}
