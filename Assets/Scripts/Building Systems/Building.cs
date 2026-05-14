using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Building : MonoBehaviour
{
    public enum BuildingType{
        Platform,
        Building,
        Network,
        None
    }
    public string buildingName = "Building";
    public string buildingDescription = "This is a building";
    public string buildingCategory = "Miscellaneous";
    public GameObject BuildingUI;
    public bool canBeDemolished = true;
    [Header("Shape")]
    [Tooltip("Vertical offset (Y) from grid to mesh center.")]
    public float liftOffset = 0f;
    [Tooltip("World-space XZ offset from the object pivot to the building's grid center.")]
    public Vector2 centerOffset = Vector2.zero;
    [Tooltip("Relative grid cells this building occupies.")]
    public Vector2Int[] occupiedCellOffsets = { Vector2Int.zero };
    private Vector2Int gridPosition;

    [Header("Upgrades")]
    [Tooltip("Prefab reference to the building this upgrade replaces (same footprint). When placed, that instance is removed without refunds or item drops. When this building is demolished, that base is spawned again without charging materials.")]
    public Building upgradesFrom = null;

    /// <summary>When true, the next <see cref="BuildingRequirements.onBuildingPlaced"/> pass skips material consumption (used when respawning the base after demolishing an upgrade).</summary>
    [System.NonSerialized]
    public bool suppressMaterialsCostOnNextPlace;

    [Header("Building Type")]
    [Tooltip("Types of buildings this building registers as.")]
    public List<BuildingType> buildingTypes = new List<BuildingType>();

    GameObject _buildingInstance;

    // Start is called before the first frame update
    void Start()
    {
        _buildingInstance = this.gameObject;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public bool checkPlacementRequirements()
    {
        var placementRequirements = this.GetComponents<BuildingRequirements>();
        foreach(var requirement in placementRequirements)
            if(!requirement.checkRequirement(this))
                return false;
        return true;
    }

    /// <summary>Human-readable lines for each requirement that currently fails placement.</summary>
    public string GetPlacementFailureSummary()
    {
        var lines = new List<string>();
        foreach(var requirement in GetComponents<BuildingRequirements>()){
            if(requirement == null)
                continue;
            if(requirement.checkRequirement(this))
                continue;
            lines.Add(requirement.getBuildFailureReason(this));
        }
        return lines.Count > 0 ? string.Join("\n", lines) : "Cannot place building here.";
    }

    public bool checkCellPlacementRequirements(int cellIndex)
    {
        var placementRequirements = this.GetComponents<BuildingRequirements>();
        foreach(var requirement in placementRequirements)
            if(!requirement.checkCellRequirement(this, cellIndex))
                return false;
        return true;
    }

    public Vector2Int getGridPosition()
    {
        return gridPosition;
    }
    public void setGridPosition(Vector2Int gridPosition)
    {
        this.gridPosition = gridPosition;
    }

    /// <summary>Every grid cell this building occupies (anchor + offsets), matching GridManager registration.</summary>
    public IEnumerable<Vector2Int> GetOccupiedGridCells()
    {
        if(occupiedCellOffsets == null || occupiedCellOffsets.Length == 0){
            yield return gridPosition;
            yield break;
        }
        foreach(var offset in occupiedCellOffsets)
            yield return gridPosition + offset;
    }

    public void onGridUpdate(Building building)
    {
        var connections = GetComponents<Connection>();
        foreach(var connection in connections){
            if(connection == null){
                continue;
            }
            connection.updateConnections();
        }

        var buildingProcesses = GetComponents<BuildingProcess>();
        foreach(var buildingProcess in buildingProcesses){
            if(buildingProcess == null){
                continue;
            }
            buildingProcess.onGridUpdate(building);
        }
    }

    public bool demolish()
    {
        if(!canBeDemolished)
            return false;
        if(GridManager.Instance == null)
            return false;

        GridManager.Instance.removeBuilding(gameObject);
        NotifyAllBuildingsOfGridUpdate(this);
        Network.RefreshAllNetworks();

        if(AnyBuildingNowInvalid(out string failureReason)){
            Debug.Log($"Cannot demolish {buildingName}: {failureReason}", this);
            GameObject buildingInstance = gameObject;
            GridManager.Instance.addBuilding(ref buildingInstance);
            NotifyAllBuildingsOfGridUpdate(this);
            Network.RefreshAllNetworks();
            return false;
        }

        Vector3 restoreWorldPos = transform.position;
        Quaternion restoreWorldRot = transform.rotation;
        Vector2Int restoreGridPos = gridPosition;
        Building restoreBasePrefab = upgradesFrom;

        foreach(var requirement in GetComponents<BuildingRequirements>()){
            requirement.onBuildingDemolished(this);
        }

        List<Item> stashedUpgradeItemsForRestore = null;
        Inventory inv = GetComponent<Inventory>();
        if(Inventory.IsPhysicalStorage(inv)){
            if(restoreBasePrefab != null){
                stashedUpgradeItemsForRestore = new List<Item>();
                foreach(var slot in inv.inventorySlots){
                    if(slot.item != null){
                        stashedUpgradeItemsForRestore.Add(slot.item);
                        slot.item = null;
                    }
                }
            }else{
                GameObject dropPrefab = HeldItem.Instance != null ? HeldItem.Instance.droppedItemPrefab : null;
                foreach(var slot in inv.inventorySlots){
                    if(slot.item != null){
                        if(dropPrefab != null)
                            DroppedItem.createDroppedItem(slot.item, transform.position, dropPrefab);
                        else
                            Item.Destroy(slot.item);
                        slot.item = null;
                    }
                }
            }
        }

        Destroy(gameObject);

        if(restoreBasePrefab != null)
            SpawnRestoredBaseAfterUpgradeDemolish(restoreBasePrefab, restoreWorldPos, restoreWorldRot, restoreGridPos, stashedUpgradeItemsForRestore);

        return true;
    }

    /// <summary>Removes this instance from the grid and destroys it without refunds, requirement teardown hooks, or inventory drops. Used when an upgrade replaces this building.</summary>
    public void RemoveFromGridSilentlyForUpgradeReplace()
    {
        if(GridManager.Instance == null)
            return;

        GridManager.Instance.removeBuilding(gameObject);
        NotifyAllBuildingsOfGridUpdate(this);
        Network.RefreshAllNetworks();
        Destroy(gameObject);
    }

    /// <summary>After placing an upgrade, removes any lower-tier building on the same cells that matches <see cref="upgradesFrom"/> (by <see cref="buildingName"/>).</summary>
    public void RemoveReplacedBuildingsAfterUpgradePlace()
    {
        if(upgradesFrom == null || GridManager.Instance == null)
            return;

        var toRemove = new HashSet<Building>();
        var scratch = new List<GameObject>();
        foreach(var cell in GetOccupiedGridCells()){
            GridManager.Instance.CollectOccupantsAtCell(cell, scratch);
            foreach(var occupant in scratch){
                if(occupant == null || !occupant.TryGetComponent<Building>(out var other) || other == this)
                    continue;
                if(MatchesUpgradeSourceBuilding(other, upgradesFrom))
                    toRemove.Add(other);
            }
        }

        GameObject dropPrefab = HeldItem.Instance != null ? HeldItem.Instance.droppedItemPrefab : null;
        Inventory upgradeInv = GetComponent<Inventory>();
        foreach(var old in toRemove){
            Inventory oldInv = old.GetComponent<Inventory>();
            if(Inventory.IsPhysicalStorage(oldInv)){
                if(Inventory.IsPhysicalStorage(upgradeInv))
                    upgradeInv.PullAllFromInventoryOrDrop(oldInv, transform.position, dropPrefab);
                else
                    Inventory.DropAllSlots(oldInv, transform.position, dropPrefab);
            }
            old.RemoveFromGridSilentlyForUpgradeReplace();
        }
    }

    /// <summary>True if <paramref name="occupant"/> is the same building type as the <paramref name="upgradeSourcePrefab"/> reference (matched by <see cref="buildingName"/>).</summary>
    public static bool MatchesUpgradeSourceBuilding(Building occupant, Building upgradeSourcePrefab)
    {
        if(occupant == null || upgradeSourcePrefab == null)
            return false;
        return occupant.buildingName == upgradeSourcePrefab.buildingName;
    }

    static void SpawnRestoredBaseAfterUpgradeDemolish(Building basePrefabBuilding, Vector3 worldPosition, Quaternion worldRotation, Vector2Int gridPos, List<Item> itemsFromDemolishedUpgrade)
    {
        if(basePrefabBuilding == null || GridManager.Instance == null)
            return;

        GameObject instance = Instantiate(basePrefabBuilding.gameObject, worldPosition, worldRotation);
        Building placed = instance.GetComponent<Building>();
        if(placed == null){
            Destroy(instance);
            return;
        }

        placed.suppressMaterialsCostOnNextPlace = true;
        GridManager.Instance.addBuilding(ref instance);
        placed.setGridPosition(gridPos);

        foreach(Building existingBuilding in FindObjectsOfType<Building>()){
            if(existingBuilding == null)
                continue;
            existingBuilding.onGridUpdate(placed);
        }
        Network.RefreshAllNetworks();

        foreach(var requirement in placed.GetComponents<BuildingRequirements>()){
            if(requirement != null)
                requirement.onBuildingPlaced(placed);
        }
        placed.suppressMaterialsCostOnNextPlace = false;

        if(itemsFromDemolishedUpgrade == null || itemsFromDemolishedUpgrade.Count == 0)
            return;

        GameObject dropPrefab = HeldItem.Instance != null ? HeldItem.Instance.droppedItemPrefab : null;
        Inventory placedInv = placed.GetComponent<Inventory>();
        if(Inventory.IsPhysicalStorage(placedInv)){
            for(int i = 0; i < itemsFromDemolishedUpgrade.Count; i++){
                Item moving = itemsFromDemolishedUpgrade[i];
                if(moving == null)
                    continue;
                placedInv.AbsorbItemMergeOrDrop(ref moving, worldPosition, dropPrefab);
            }
        }else{
            foreach(var it in itemsFromDemolishedUpgrade){
                if(it != null)
                    Inventory.DropItemAtWorld(it, worldPosition, dropPrefab);
            }
        }
    }

    private bool AnyBuildingNowInvalid(out string failureReason)
    {
        failureReason = string.Empty;
        foreach(var building in FindObjectsOfType<Building>()){
            if(building == null || building == this)
                continue;
            if(!GridManager.Instance.IsBuildingRegistered(building))
                continue;

            var placementRequirements = building.GetComponents<BuildingRequirements>();
            foreach(var requirement in placementRequirements){
                if(requirement == null)
                    continue;
                if(!requirement.shouldValidateOnDemolish(building))
                    continue;
                if(requirement.checkRequirement(building))
                    continue;

                string requirementName = requirement.GetType().Name;
                failureReason = $"'{building.buildingName}' would fail requirement '{requirementName}'.";
                return true;
            }
        }
        return false;
    }

    void NotifyAllBuildingsOfGridUpdate(Building gridChangeSource)
    {
        if(gridChangeSource == null)
            return;
        foreach(var existingBuilding in FindObjectsOfType<Building>()){
            if(existingBuilding == null)
                continue;
            existingBuilding.onGridUpdate(gridChangeSource);
        }
    }
    
}
