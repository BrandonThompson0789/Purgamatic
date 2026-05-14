using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// UI Button for inserting, taking, and swapping items from an inventory slot

public class InventorySlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public int inventorySlot;
    public Inventory inventory;
    private InventorySlot slot;
    private ToolTip toolTip;

    public void Awake(){
        toolTip = FindObjectOfType<ToolTip>();
        InitializeSlotReference();
    }

    public void SetInventory(Inventory newInventory){
        inventory = newInventory;
        InitializeSlotReference();
    }

    private void InitializeSlotReference(){
        if(inventory == null){
            slot = null;
            return;
        }

        if(inventorySlot < 0 || inventorySlot >= inventory.inventorySlots.Count){
            slot = null;
            Debug.LogWarning($"InventorySlotUI '{name}' has out-of-range inventorySlot index {inventorySlot}.");
            return;
        }

        slot = inventory.inventorySlots[inventorySlot];
        transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = slot.groupName;
    }

    public void OnPointerClick(PointerEventData eventData){ 
        if(slot.item == null){
            slot.AddItem(ref HeldItem.slot.item, inventory.triggersObjectives, inventory);
        }else if(HeldItem.slot.item == null){
            HeldItem.slot.AddItem(ref slot.item);
        }else if(HeldItem.slot.item.itemName != slot.item.itemName){
            if(slot.canSlotsBeSwapped(HeldItem.slot))
                InventorySlot.swap(ref slot, ref HeldItem.slot);
        }else{
            //Item.combine(ref slot.item, ref HeldItem.slot.item, slot.maxQuantityOverride);
            slot.AddItem(ref HeldItem.slot.item, inventory.triggersObjectives, inventory);
        }
    }
    public void OnPointerEnter(PointerEventData eventData){
        if(slot == null)
            return;
        if(slot.item == null)
            return;
        if(toolTip == null)
            toolTip = FindObjectOfType<ToolTip>();
        toolTip.show(true);
        toolTip.SetText(slot.item.itemName + " - " + slot.item.description);
    }
    public void OnPointerExit(PointerEventData eventData){
        if(slot == null)
            return;
        toolTip.show(false);
    }

    public void Update(){
        if(slot == null)
            return;
        if(slot.item != null)
        {
            GetComponent<Image>().sprite = slot.item.icon;
            GetComponent<Image>().color = new Color(1, 1, 1, 1);
            transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = slot.item.quantity.ToString();
        }
        else
        {
            GetComponent<Image>().sprite = null;
            GetComponent<Image>().color = new Color(1, 1, 1, 0);
            transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "";
        }

    }
}
