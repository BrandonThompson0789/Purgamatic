using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Network : ScriptableObject
{
    private static readonly List<Network> activeNetworks = new List<Network>();
    private readonly List<Connection> connections = new List<Connection>();

    public IReadOnlyList<Connection> Connections => connections;
    public static IReadOnlyList<Network> ActiveNetworks => activeNetworks;

    public static Network CreateNetwork()
    {
        Network network = CreateInstance<Network>();
        activeNetworks.Add(network);
        Debug.Log("Created network");
        return network;
    }

    public static void RefreshAllNetworks()
    {
        Connection[] allConnections = FindObjectsOfType<Connection>();
        List<Connection> registeredConnections = new List<Connection>(allConnections.Length);
        foreach(Connection connection in allConnections){
            if(connection == null)
                continue;
            connection.ClearNetworks();

            Building building = connection.GetComponent<Building>();
            if(building == null)
                continue;

            if(GridManager.Instance != null && !GridManager.Instance.IsBuildingRegistered(building))
                continue;

            registeredConnections.Add(connection);
        }
        activeNetworks.Clear();

        // Build road-only connected components first.
        HashSet<Connection> visitedRoadConnections = new HashSet<Connection>();
        foreach(Connection start in registeredConnections){
            if(start == null || !start.IsNetworkCarrier() || visitedRoadConnections.Contains(start))
                continue;

            Network network = CreateNetwork();
            Queue<Connection> queue = new Queue<Connection>();
            queue.Enqueue(start);
            visitedRoadConnections.Add(start);

            while(queue.Count > 0){
                Connection current = queue.Dequeue();
                network.AddConnection(current);

                foreach(Connection adjacent in current.GetAdjacentMatchingConnections()){
                    if(adjacent == null || !adjacent.IsNetworkCarrier() || visitedRoadConnections.Contains(adjacent))
                        continue;

                    visitedRoadConnections.Add(adjacent);
                    queue.Enqueue(adjacent);
                }
            }
        }

        // Attach non-road buildings to nearby road networks without merging those networks.
        foreach(Connection connection in registeredConnections){
            if(connection == null || connection.IsNetworkCarrier())
                continue;

            HashSet<Network> adjacentRoadNetworks = new HashSet<Network>();
            foreach(Connection adjacent in connection.GetAdjacentMatchingConnections()){
                if(adjacent == null || !adjacent.IsNetworkCarrier())
                    continue;

                foreach(Network network in adjacent.Networks){
                    if(network != null)
                        adjacentRoadNetworks.Add(network);
                }
            }

            foreach(Network network in adjacentRoadNetworks){
                network.AddConnection(connection);
            }
        }
    }

    public void AddConnection(Connection connection)
    {
        if(connection == null)
            return;

        if(!connections.Contains(connection))
            connections.Add(connection);
        connection.AddNetwork(this);
    }

    public void RemoveConnection(Connection connection)
    {
        if(connection == null)
            return;

        connections.Remove(connection);
        connection.RemoveNetwork(this);
    }

    public void MergeFrom(Network other)
    {
        if(other == null || other == this)
            return;
        
        foreach(Connection connection in other.connections.ToList())
            AddConnection(connection);

        other.connections.Clear();
        activeNetworks.Remove(other);
    }

}
