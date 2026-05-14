using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ObjectSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject prefabToSpawn;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private int maxActiveSpawnedObjects = 1;
    [SerializeField] private int spawnLayer = 0;

    private readonly List<GameObject> spawnedObjects = new List<GameObject>();

    /// <summary>Returns true if <see cref="SpawnObject"/> can spawn right now (prefab set, under active cap).</summary>
    public bool CanSpawn()
    {
        CleanupDestroyedEntries();
        if(prefabToSpawn == null)
            return false;
        return spawnedObjects.Count < maxActiveSpawnedObjects;
    }

    /// <summary>
    /// Spawns one prefab instance if under the active limit.
    /// </summary>
    /// <returns>The spawned object, or null if spawn failed/limit reached.</returns>
    public GameObject SpawnObject()
    {
        CleanupDestroyedEntries();

        if (prefabToSpawn == null)
        {
            Debug.LogWarning("ObjectSpawner has no prefab assigned.", this);
            return null;
        }

        if (spawnedObjects.Count >= maxActiveSpawnedObjects)
            return null;

        Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : transform.position;
        Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

        GameObject spawnedObject = Instantiate(prefabToSpawn, spawnPosition, spawnRotation);
        SceneManager.MoveGameObjectToScene(spawnedObject, gameObject.scene);
        ApplyLayerRecursively(spawnedObject, spawnLayer);

        spawnedObjects.Add(spawnedObject);
        return spawnedObject;
    }

    /// <summary>
    /// Convenience call for external scripts that need success/fail + object reference.
    /// </summary>
    public bool TrySpawnObject(out GameObject spawnedObject)
    {
        spawnedObject = SpawnObject();
        return spawnedObject != null;
    }

    /// <summary>
    /// Returns the most recently spawned object that still exists.
    /// </summary>
    public GameObject GetLastSpawnedObject()
    {
        CleanupDestroyedEntries();
        return spawnedObjects.Count > 0 ? spawnedObjects[spawnedObjects.Count - 1] : null;
    }

    /// <summary>
    /// Returns a read-only view of currently tracked spawned objects.
    /// </summary>
    public IReadOnlyList<GameObject> GetSpawnedObjects()
    {
        CleanupDestroyedEntries();
        return spawnedObjects;
    }

    private void CleanupDestroyedEntries()
    {
        spawnedObjects.RemoveAll(obj => obj == null);
    }

    private static void ApplyLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
            ApplyLayerRecursively(child.gameObject, layer);
    }
}
