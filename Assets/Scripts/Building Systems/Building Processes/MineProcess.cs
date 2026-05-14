using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MineProcess : BuildingProcess
{
    [SerializeField] private Recipe recipe;
    [SerializeField] private float outputRate; //outputRate*quantity * randomchance
    private CollisionTrigger collisionTrigger;
    public string triggerId;

    public void Start(){
        if (string.IsNullOrWhiteSpace(triggerId)){
            Debug.LogError("MineProcess: triggerId is not set.", this);
            return;
        }

        //Find collision trigger with matching parameter triggerId
        
        foreach(var trigger in GameObject.FindObjectsOfType<CollisionTrigger>()){
            if (trigger.triggerId == triggerId){
                collisionTrigger = trigger;
                break;
            }
        }

        
    }

    public override void execute(){
        //Find output slots 0 and 1 of current building inventory
        Inventory inventory=transform.GetComponent<Inventory>();
        List<Item> itemsToAdd=new List<Item>();
        foreach(RecipePair pair in recipe.outputItems){
            //outputRate
            float random=Random.Range(0, 100);
            int quantity=Mathf.RoundToInt((pair.quantity*outputRate)*(random/100));
            if(quantity>0){
                Item itemCopy=Item.InstantiateCopy(pair.item);
                itemCopy.quantity=quantity;
                itemsToAdd.Add(itemCopy);
            }
        }
        inventory.addItems(ref itemsToAdd, "output");

    }

    public override void pause(){

    }

    public override float getProgressNormalized(){
        return 0f;
    }

    public override void setState(ProcessState state){
        this.state = state;
    }

    public override void onGridUpdate(Building building){
    }

    public void Update(){
        if (collisionTrigger == null){
            return;
        }

        while(collisionTrigger.triggerCount > 0){
            execute();
            collisionTrigger.triggerCount--;
        }
    }
}
