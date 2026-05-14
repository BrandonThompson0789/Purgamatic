using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class ToolTipInfo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string text;
    private ToolTip toolTip;

    void Start(){
        toolTip = FindObjectOfType<ToolTip>();
    }

    public void OnPointerEnter(PointerEventData eventData){
        toolTip.show(true);
        toolTip.SetText(text);
    }
    public void OnPointerExit(PointerEventData eventData){
        toolTip.show(false);
    }
}
