using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollisionTrigger : MonoBehaviour
{
    [SerializeField] public List<GameObject> targetObjects;
    public string triggerId;
    public int triggerCount=0;
    public float triggerInterval=.1f;
    /// <summary>Most recent target from <see cref="targetObjects"/> that caused <see cref="triggerCount"/> to increment.</summary>
    public GameObject lastTriggeredTarget;
    private float timeUntilNextTrigger=0f;

    void OnTriggerEnter(Collider other){
        Debug.Log("Collision detected: " + other.gameObject.name);
        GameObject resolved = ResolveTarget(other);
        if(resolved != null)
        {
            triggerCount++;
            lastTriggeredTarget = resolved;
            timeUntilNextTrigger=Time.time+triggerInterval;
        }
    }

    private GameObject ResolveTarget(Collider other)
    {
        if(targetObjects == null || targetObjects.Count == 0)
            return null;

        if(targetObjects.Contains(other.gameObject))
            return other.gameObject;

        for(int i = 0; i < targetObjects.Count; i++)
        {
            GameObject t = targetObjects[i];
            if(t != null && other.transform.IsChildOf(t.transform))
                return t;
        }

        return null;
    }
}
