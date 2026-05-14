using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class HeldItem : MonoBehaviour
{
    public static InventorySlot slot;
    private static GameObject slotUI;
    [SerializeField] public GameObject droppedItemPrefab;
    public static HeldItem Instance;
    private static void SetImageAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }

    public void Start()
    {
        slot = transform.GetComponent<Inventory>().inventorySlots[0];
        //Find slotUI in the canvas
        slotUI = GameObject.Find("Canvas").transform.Find("Held Item UI").gameObject;
        Instance = this;
    }
    public void Update(){
        if(slotUI!=null){
            if(slot.item!=null){
                SetImageAlpha(slotUI.transform.GetComponent<Image>(), 100/255f);
                SetImageAlpha(slotUI.transform.GetChild(0).GetComponent<Image>(), 100/255f);
                slotUI.transform.GetChild(1).GetComponent<Image>().sprite = slot.item.icon;
                SetImageAlpha(slotUI.transform.GetChild(1).GetComponent<Image>(), 255/255f);
                slotUI.transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = slot.item.quantity.ToString();
            }
            else{
                SetImageAlpha(slotUI.transform.GetComponent<Image>(), 0f);
                SetImageAlpha(slotUI.transform.GetChild(0).GetComponent<Image>(), 0f);
                SetImageAlpha(slotUI.transform.GetChild(1).GetComponent<Image>(), 0f);
                slotUI.transform.GetChild(1).GetComponent<Image>().sprite = null;
                slotUI.transform.GetChild(2).GetComponent<TextMeshProUGUI>().text = "";
            }
            slotUI.transform.position = Input.mousePosition+new Vector3(
                slotUI.transform.GetComponent<RectTransform>().sizeDelta.x/2+10,
                slotUI.transform.GetComponent<RectTransform>().sizeDelta.y/2,
                10);
            //Ensure tooltip is on top of all other UI elements
            slotUI.transform.SetAsLastSibling();
        }

        if(Input.GetMouseButtonDown(0)){
            if(!(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())){
                //Raycast from the mouse position to the ground
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if(Physics.Raycast(ray, out hit)){
                    Vector3 position = hit.point;
                    //If not clicking on a dropped item, create a new one
                    GameObject foundObject = hit.collider.gameObject;
                    if(foundObject.tag == "DroppedItem"){
                        Item.combine(ref HeldItem.slot.item, ref foundObject.GetComponent<Inventory>().inventorySlots[0].item);
                        if(foundObject.GetComponent<Inventory>().inventorySlots[0].item == null){
                            Destroy(foundObject);
                        }
                    }else if(HeldItem.slot.item != null){
                        if(DroppedItem.createDroppedItem(slot.item, position, droppedItemPrefab))
                        HeldItem.slot.item = null;
                    }
                }
            }
        }
    }
    public static void clearItem()
    {
        Item.Destroy(HeldItem.slot.item);
        HeldItem.slot.item = null;
    }
}
