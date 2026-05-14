using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using BuildingType = Building.BuildingType;

public class GridManager : MonoBehaviour
{

    public static GridManager Instance;

    public float griddCellSize = 1f;

    private readonly Dictionary<Vector2Int, List<GameObject>> cellOccupants = new();

    void Awake(){
        Instance = this;

        //search preexisting buildings and add them to the cellOccupants dictionary
        foreach(var building in GameObject.FindObjectsOfType<GameObject>()){
            if(building.TryGetComponent<Building>(out var buildingComponent)){
                GameObject buildingInstance = building.GetComponent<Building>().gameObject;
                addBuilding(ref buildingInstance);
            }
        }
    }

    public Vector2Int WorldToGrid(Vector3 worldPos){
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / griddCellSize),
            Mathf.RoundToInt(worldPos.z / griddCellSize)
        );
    }

    public Vector3 GridToWorld(Vector2Int gridPos){
        return new Vector3(
            gridPos.x * griddCellSize, 
            0, 
            gridPos.y * griddCellSize
        );
    }

    public bool IsOccupied(Vector2Int pos){
        return cellOccupants.TryGetValue(pos, out var list) && list != null && list.Count > 0;
    }

    public bool cellContainsBuildingType(Vector2Int pos, BuildingType buildingType){
        return cellOccupants.TryGetValue(pos, out var list) && 
        list != null && list.Count > 0 && 
        list.Any(b => b != null &&
                      b.TryGetComponent<Building>(out var building) &&
                      building.buildingTypes.Contains(buildingType));
    }

    public bool cellContainsConnectionType(Vector2Int pos, Connection.ConnectionType connectionType){
        return cellOccupants.TryGetValue(pos, out var list) &&
        list != null && list.Count > 0 &&
        list.Any(b => b != null &&
                      b.TryGetComponent<Connection>(out var connection) &&
                      connection.connectionType == connectionType);
    }

    public List<Connection> GetConnectionsAtCell(Vector2Int pos){
        List<Connection> results = new List<Connection>();
        if(!cellOccupants.TryGetValue(pos, out var list) || list == null || list.Count == 0)
            return results;

        foreach(var occupant in list)
            if(occupant != null && occupant.TryGetComponent<Connection>(out var connection))
                results.Add(connection);

        return results;
    }

    /// <summary>All registered objects in a grid cell (buildings, roads, etc.). Clears <paramref name="results"/> first.</summary>
    public void CollectOccupantsAtCell(Vector2Int pos, List<GameObject> results){
        results.Clear();
        if(!cellOccupants.TryGetValue(pos, out var list) || list == null)
            return;
        foreach(var occupant in list){
            if(occupant != null)
                results.Add(occupant);
        }
    }

    public void addBuilding(ref GameObject buildingInstance){
        var building = buildingInstance.GetComponent<Building>();
        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int gridPos = WorldToGrid(buildingInstance.transform.position - centerOffset);
        foreach(var offset in building.occupiedCellOffsets){
            if(!cellOccupants.TryGetValue(gridPos + offset, out var list)){
                list = new List<GameObject>();
                cellOccupants[gridPos + offset] = list;
            }
            list.Add(buildingInstance);
        }
    }

    public void removeBuilding(GameObject buildingInstance){
        if(buildingInstance == null)
            return;

        if(!buildingInstance.TryGetComponent<Building>(out var building))
            return;

        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int gridPos = WorldToGrid(buildingInstance.transform.position - centerOffset);
        foreach(var offset in building.occupiedCellOffsets){
            Vector2Int occupiedCell = gridPos + offset;
            if(!cellOccupants.TryGetValue(occupiedCell, out var list) || list == null)
                continue;

            list.RemoveAll(occupant => occupant == null || occupant == buildingInstance);
            if(list.Count == 0)
                cellOccupants.Remove(occupiedCell);
        }
    }

    public bool IsBuildingRegistered(Building building){
        if(building == null)
            return false;

        GameObject buildingObject = building.gameObject;
        foreach(var cellEntry in cellOccupants.Values){
            if(cellEntry == null)
                continue;
            if(cellEntry.Contains(buildingObject))
                return true;
        }

        return false;
    }
}
