using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DroppedItem : MonoBehaviour
{
    public InventorySlot slot;
    private Canvas itemCanvas;
    [SerializeField] private float lifeTime = 30f;

    void Awake()
    {
        slot = GetComponentInParent<Inventory>().inventorySlots[0];
        itemCanvas = GetComponentInChildren<Canvas>();
        if(slot == null){
            Debug.LogError("DroppedItem: slot is null");
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if(slot.item == null){
            Debug.LogError("DroppedItem: slot is null or item is null");
            Destroy(gameObject);
            return;
        }
        RefreshVisuals();
        if(lifeTime > 0)
            Invoke("DestroySelf", lifeTime);
    }

    private void DestroySelf()
    {
        Item.Destroy(slot.item);
        Destroy(gameObject);
    }

    public void SetLifeTime(float newLifeTime)
    {
        lifeTime = newLifeTime;
        CancelInvoke(nameof(DestroySelf));
        if(lifeTime > 0f)
            Invoke(nameof(DestroySelf), lifeTime);
    }

    private void RefreshVisuals()
    {
        if(itemCanvas == null || slot == null || slot.item == null)
            return;

        foreach(RawImage image in itemCanvas.GetComponentsInChildren<RawImage>())
        {
            image.texture = slot.item.icon.texture;
        }
    }

    public void RefreshFromSlot()
    {
        RefreshVisuals();
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if(Physics.Raycast(ray, out hit) && hit.collider.gameObject == gameObject)
            {
                Debug.Log("DroppedItem: hit object: " + hit.collider.gameObject.name);
                Item.combine(ref HeldItem.slot.item, ref slot.item);
                if(slot.item == null){
                    Destroy(gameObject);
                    return;
                }
            }
        }
    }
    public static bool createDroppedItem(Item item, Vector3 position, GameObject droppedItemPrefab){
        if(item == null){
            Debug.LogWarning("DroppedItem: cannot create dropped item for null item.");
            return false;
        }

        if(droppedItemPrefab == null){
            Debug.LogError("DroppedItem: droppedItemPrefab is not assigned on HeldItem.");
            return false;
        }

        GameObject droppedItem = Instantiate(droppedItemPrefab, position, Quaternion.identity);
        Inventory inventory = droppedItem.GetComponent<Inventory>();
        if(inventory == null || inventory.inventorySlots.Count == 0){
            Debug.LogError("DroppedItem: spawned prefab is missing Inventory or has no slots.");
            Destroy(droppedItem);
            return false;
        }

        inventory.inventorySlots[0].item = item;
        DroppedItem droppedItemComponent = droppedItem.GetComponent<DroppedItem>();
        if(droppedItemComponent != null)
            droppedItemComponent.RefreshVisuals();
        return true;
    }
}
