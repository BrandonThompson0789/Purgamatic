using System.Collections.Generic;
using UnityEngine;

public class NetworkRuntimeViewer : MonoBehaviour
{
    [Tooltip("If true, refreshes the snapshot every frame while playing.")]
    [SerializeField] private bool autoRefresh = true;
    [SerializeField] private int networkCount = 0;
    [SerializeField] private List<string> networkSummaries = new List<string>();

    void Update()
    {
        if(!Application.isPlaying){
            return;
        }

        if(autoRefresh){
            RefreshSnapshot();
        }
    }

    [ContextMenu("Refresh Network Snapshot")]
    public void RefreshSnapshot()
    {
        networkSummaries.Clear();
        networkCount = Network.ActiveNetworks.Count;

        for(int i = 0; i < Network.ActiveNetworks.Count; i++){
            Network network = Network.ActiveNetworks[i];
            if(network == null){
                continue;
            }

            string summary = $"Network {i} - Connections: {network.Connections.Count}";
            foreach(Connection connection in network.Connections){
                if(connection == null){
                    continue;
                }

                Building building = connection.GetComponent<Building>();
                Vector2Int gridPos = building != null ? building.getGridPosition() : Vector2Int.zero;
                summary += $"\n  - {connection.name} ({connection.connectionType}) @ {gridPos}";
            }

            networkSummaries.Add(summary);
        }
    }
}
