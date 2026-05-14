using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class Lemm : BaseNPC
{
    public enum WorkerState
    {
        Idle,
        ToPickup,
        ToDropoff
    }

    [Header("Lemm House")]
    public LemmHouse homeBuilding;

    public Connection destination;
    public InventorySlot inventorySlot = new InventorySlot();
    public int maxItems = 10;
    public WorkerState workerState = WorkerState.Idle;

    private readonly Queue<Vector3> pathQueue = new Queue<Vector3>();

    public bool HasPathQueue => pathQueue.Count > 0;

    public void setMaxItems(int maxItems){
        this.maxItems = maxItems;
        inventorySlot.maxQuantityOverride = maxItems;
    }

    public void SetPath(List<Vector3> waypoints){
        pathQueue.Clear();
        if(waypoints == null)
            return;
        foreach(var waypoint in waypoints)
            pathQueue.Enqueue(waypoint);
    }

    public bool TryAdvancePath(){
        if(HasTarget)
            return false;
        if(pathQueue.Count == 0)
            return false;

        MoveTo(pathQueue.Dequeue());
        return true;
    }

    public void UpdateCarrying(){
        GameObject carriedItem = null;
        foreach (Transform child in GetComponentsInChildren<Transform>(true)){
            if (child.CompareTag("DroppedItem")){
                carriedItem = child.gameObject;
                break;
            }
        }

        if(isCarrying){
            //Find Dropped Item on Lemm prefab and assign texture
            if(carriedItem != null){
                carriedItem.SetActive(true);
                Canvas canvas = carriedItem.GetComponentInChildren<Canvas>();
                if(canvas != null)
                    foreach(var image in canvas.GetComponentsInChildren<RawImage>(true))
                        if (image != null && inventorySlot.item != null && inventorySlot.item.icon != null)
                            image.texture = inventorySlot.item.icon.texture;
            }else{
                Debug.LogError("No dropped item found on Lemm prefab");
            }
        }else{
            if(carriedItem != null){
                carriedItem.SetActive(false);
            }
        }
    }
}
