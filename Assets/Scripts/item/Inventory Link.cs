using UnityEngine;

/// <summary>
/// Lightweight inventory proxy that points at another Inventory.
/// It does not store separate slots; it mirrors the target's slot list reference.
/// </summary>
public class InventoryLink : Inventory
{
    [SerializeField] private Inventory targetInventory;

    public Inventory TargetInventory => targetInventory;
    public bool isPlayerInventory = false;

    public void SetTargetInventory(Inventory inventory){
        targetInventory = inventory;
        SyncLink();
    }

    private void Awake(){
        if(isPlayerInventory)
            targetInventory = GameObject.FindGameObjectWithTag("PlayerInventory").GetComponent<Inventory>();
        SyncLink();
    }

    private void OnEnable(){
        SyncLink();
    }

    private void OnValidate(){
        SyncLink();
    }

    private void LateUpdate(){
        if (targetInventory == null)
            return;

        // Keep the alias stable if target is reassigned at runtime.
        if (!ReferenceEquals(inventorySlots, targetInventory.inventorySlots) || inventorySlotCount != targetInventory.inventorySlotCount)
            SyncLink();
    }

    private void SyncLink(){
        if (targetInventory == null)
            return;
        inventorySlotCount = targetInventory.inventorySlotCount;
        inventorySlots = targetInventory.inventorySlots;
        triggersObjectives = targetInventory.triggersObjectives;
        RefreshSlotDisplays();
    }

    private void RefreshSlotDisplays()
    {
        if (inventorySlots == null)
            return;

        foreach (InventorySlot slot in inventorySlots)
            if (slot != null)
                slot.RefreshItemDisplayForInspector();
    }
}
