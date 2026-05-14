using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class BuildingButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{

    public Building buildingPrefab;
    [SerializeField] BuildingIconCatalogData buildingIconCatalogData;
    private ToolTip toolTip;

    // Start is called before the first frame update
    void Start()
    {
        if (buildingIconCatalogData != null &&
            buildingIconCatalogData.TryGetIconForPrefab(buildingPrefab.transform.root.gameObject, out var iconSprite))
            GetComponent<Image>().sprite = iconSprite;
        toolTip = FindObjectOfType<ToolTip>();
    }

    // Update is called once per frame
    void Update()
    {
    }
    public void OnPointerEnter(PointerEventData eventData){
        toolTip.show(true);
        BuildingRequirement_MaterialsCost materialsCost = buildingPrefab.GetComponent<BuildingRequirement_MaterialsCost>();
        string description = buildingPrefab.buildingDescription;
        if(materialsCost != null){
            description += "\n"+materialsCost.getMaterialsCostString();
        }
        toolTip.SetText(description);
    }
    public void OnPointerExit(PointerEventData eventData){
        toolTip.show(false);
    }
    public void OnPointerClick(PointerEventData eventData){        
        GameObject buildModeSystem = GameObject.Find("Building Mode");
        buildModeSystem.GetComponent<BuildMode>().SetSelectedBuilding(buildingPrefab);
    }
}
