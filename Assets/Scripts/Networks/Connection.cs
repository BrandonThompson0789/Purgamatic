using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Connection : MonoBehaviour
{
    public enum ConnectionType{
        Lemm,
    }
    
    private GameObject north;
    private GameObject south;
    private GameObject east;
    private GameObject west;
    public ConnectionType connectionType;
    [SerializeField] private List<Network> networks = new List<Network>();
    public IReadOnlyList<Network> Networks => networks;

    public void Awake()
    {
        Transform tmp = transform.Find("North");
        if(tmp != null)
            north = tmp.gameObject;
        tmp = transform.Find("South");
        if(tmp != null)
            south = tmp.gameObject;
        tmp = transform.Find("East");
        if(tmp != null)
            east = tmp.gameObject;
        tmp = transform.Find("West");
        if(tmp != null)
            west = tmp.gameObject;
    }
    public void updateConnections(){
        //check adjacent grid cells for matching connection types
        if(north != null)
            north.SetActive(checkConnection(Vector2Int.up));
        if(south != null)
            south.SetActive(checkConnection(Vector2Int.down));
        if(east != null)
            east.SetActive(checkConnection(Vector2Int.right));
        if(west != null)
            west.SetActive(checkConnection(Vector2Int.left));

        //updateNetworkMembership();
    }

    private bool checkConnection(Vector2Int direction){
        if(GridManager.Instance == null)
            return false;

        Building building = GetComponent<Building>();
        if(building == null)
            return false;

        foreach(Vector2Int footprintCell in building.GetOccupiedGridCells()){
            Vector2Int adjacentGridPos = footprintCell + direction;
            foreach(Connection adjacentConnection in GridManager.Instance.GetConnectionsAtCell(adjacentGridPos)){
                if(adjacentConnection == null || adjacentConnection == this)
                    continue;
                if(adjacentConnection.connectionType != connectionType)
                    continue;
                if(CanDirectlyConnectTo(adjacentConnection))
                    return true;
            }
        }

        return false;
    }

    public void updateNetworkMembership(){ }

    public List<Connection> GetAdjacentMatchingConnections(){
        List<Connection> adjacentConnections = new List<Connection>();
        if(GridManager.Instance == null)
            return adjacentConnections;        

        Building building = GetComponent<Building>();
        if(building == null)
            return adjacentConnections;

        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.right, Vector2Int.left };

        foreach(Vector2Int footprintCell in building.GetOccupiedGridCells()){
            foreach(Vector2Int direction in directions){
                Vector2Int adjacentGridPos = footprintCell + direction;
                foreach(Connection adjacentConnection in GridManager.Instance.GetConnectionsAtCell(adjacentGridPos)){
                    if(adjacentConnection == null || adjacentConnection == this)
                        continue;
                    if(adjacentConnection.connectionType != connectionType)
                        continue;
                    if(!CanDirectlyConnectTo(adjacentConnection))
                        continue;

                    if(!adjacentConnections.Contains(adjacentConnection))
                        adjacentConnections.Add(adjacentConnection);
                }
            }
        }

        return adjacentConnections;
    }

    public bool IsNetworkCarrier(){
        Building building = GetComponent<Building>();
        if(building == null)
            return false;
        return building.buildingTypes.Contains(Building.BuildingType.Network);
    }

    public void AddNetwork(Network network){
        if(network == null)
            return;
        if(!networks.Contains(network))
            networks.Add(network);
    }

    public void RemoveNetwork(Network network){
        if(network == null)
            return;
        networks.Remove(network);
    }

    public void ClearNetworks(){
        networks.Clear();
    }

    private bool CanDirectlyConnectTo(Connection other){
        if(other == null)
            return false;

        bool thisIsNetworkCarrier = IsNetworkCarrier();
        bool otherIsNetworkCarrier = other.IsNetworkCarrier();

        // Non-network buildings can only connect into the graph through a Network building.
        return thisIsNetworkCarrier || otherIsNetworkCarrier;
    }
}
