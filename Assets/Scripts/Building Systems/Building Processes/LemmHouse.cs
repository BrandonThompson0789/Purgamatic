using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LemmHouse : BuildingProcess
{
    private enum RoadCorner
    {
        TopRight,
        TopLeft,
        BottomLeft,
        BottomRight
    }

    private struct RoadNode
    {
        public Connection road;
        public RoadCorner corner;

        public RoadNode(Connection road, RoadCorner corner)
        {
            this.road = road;
            this.corner = corner;
        }
    }

    private class DeliveryTask
    {
        public Building sourceBuilding;
        public Inventory sourceInventory;
        public int sourceSlotIndex;

        public Building destinationBuilding;
        public Inventory destinationInventory;
        public int destinationSlotIndex;

        public Item itemTemplate;
        public int quantity;
    }

    private class DeliveryReservation
    {
        public Lemm worker;
        public Inventory destinationInventory;
        public int destinationSlotIndex;
        public string itemName;
        public int quantity;
    }

    private class WorkerMotionState
    {
        public Vector3 lastMeaningfulPosition;
        public float lastMeaningfulMoveTime;
        public float spawnTime;
    }

    private struct DeliverySourcePick
    {
        public Building sourceBuilding;
        public Inventory sourceInventory;
        public int sourceSlotIndex;
        public int sourceAvailable;
    }

    private struct DeliveryDestinationPick
    {
        public Building destinationBuilding;
        public Inventory destinationInventory;
        public int destinationSlotIndex;
        public int transferQuantity;
    }

    private const string LemmFarmBuildingName = "Lemm Farm";
    private static readonly Vector2Int[] AdjacentCellOffsets = {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right,
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1)
    };

    [Header("Worker Spawning")]
    [SerializeField] private Lemm prefabWorker;
    [SerializeField] private float spawnRate = 1f;
    [SerializeField] private int maxWorkers = 2;

    private int baseMaxWorkers;
    private int effectiveMaxWorkers;
    private readonly HashSet<Building> adjacentLemmFarmsScratch = new HashSet<Building>();
    private readonly List<GameObject> cellOccupantsScratch = new List<GameObject>();
    private readonly List<Vector2Int> occupiedCellsScratch = new List<Vector2Int>();

    [Header("Worker Safety")]
    [SerializeField] private float stuckTimeoutSeconds = 2f;
    [SerializeField] private float meaningfulMoveDistance = 0.2f;
    [SerializeField] private float spawnStuckGraceSeconds = 0.5f;

    private readonly List<Lemm> workers = new List<Lemm>();
    private readonly Dictionary<Lemm, DeliveryTask> activeTasks = new Dictionary<Lemm, DeliveryTask>();
    private readonly List<DeliveryReservation> reservations = new List<DeliveryReservation>();
    private readonly Dictionary<Lemm, WorkerMotionState> workerMotionStates = new Dictionary<Lemm, WorkerMotionState>();
    private readonly List<DeliverySourcePick> deliverySourceBuffer = new List<DeliverySourcePick>();
    private readonly List<DeliveryDestinationPick> deliveryDestinationBuffer = new List<DeliveryDestinationPick>();
    private float spawnTimer = -1f;

    private const float CenterSquareFraction = 1f / 3f;
    private static readonly string[] InputGroup = new string[] { "input", "Player Storage" };
    private static readonly string[] OutputGroup = new string[] { "output", "Player Storage" };

    public void Awake(){
        spawnTimer = Time.time + spawnRate;
        baseMaxWorkers = maxWorkers;
        effectiveMaxWorkers = baseMaxWorkers;
    }

    void Start(){
        RefreshAdjacentFarmWorkerCapacity();
    }

    public void SpawnWorker(){
        if(prefabWorker == null)
            return;

        Connection roadConnection = FindBestSpawnRoad();
        if(roadConnection == null)
            return;

        Vector3 spawnPoint = GetClosestRoadCornerPosition(roadConnection, transform.position);
        Lemm worker = Instantiate(prefabWorker, spawnPoint, Quaternion.identity);
        worker.homeBuilding = this;
        worker.workerState = Lemm.WorkerState.Idle;
        worker.setMaxItems(worker.maxItems);
        workers.Add(worker);
        workerMotionStates[worker] = new WorkerMotionState{
            lastMeaningfulPosition = worker.transform.position,
            lastMeaningfulMoveTime = Time.time,
            spawnTime = Time.time
        };
    }

    void Update(){
        workers.RemoveAll(worker => worker == null);
        CleanupWorkerMotionStates();
        CleanupReservationsForInvalidWorkers();
        EnforceWorkerCap();

        if(state == ProcessState.idle && workers.Count < effectiveMaxWorkers){
            spawnTimer = Time.time + spawnRate;
            state = ProcessState.running;
        }

        if(state == ProcessState.running){
            if(Time.time >= spawnTimer){
                SpawnWorker();
                state = ProcessState.idle;
                progressNormalized = 0f;
            }else{
                float elapsed = spawnRate - Mathf.Max(0f, spawnTimer - Time.time);
                progressNormalized = spawnRate <= 0f ? 1f : Mathf.Clamp01(elapsed / spawnRate);
            }
        }

        for(int i = workers.Count - 1; i >= 0; i--){
            Lemm worker = workers[i];
            if(worker == null)
                continue;
            TickWorker(worker);
        }
    }

    public override void execute(){
        SpawnWorker();
    }
    public override void pause(){
        foreach(var worker in workers){
            
        }
    }
    public override float getProgressNormalized(){
        return progressNormalized;
    }
    public override void setState(ProcessState state){
        this.state = state;
    }
    public override void onGridUpdate(Building building){
        Network.RefreshAllNetworks();
        RefreshAdjacentFarmWorkerCapacity();
    }

    /// <summary>+2 workers per adjacent cell (including diagonals) with a building named Lemm Farm (matches grid registration).</summary>
    private void RefreshAdjacentFarmWorkerCapacity(){
        Building home = GetComponent<Building>();
        if(home == null || GridManager.Instance == null){
            effectiveMaxWorkers = baseMaxWorkers;
            return;
        }

        FillOccupiedGridCellsAlignedWithGridManager(home, occupiedCellsScratch);
        adjacentLemmFarmsScratch.Clear();

        foreach(var cell in occupiedCellsScratch){
            foreach(var offset in AdjacentCellOffsets){
                Vector2Int adjacentCell = cell + offset;
                GridManager.Instance.CollectOccupantsAtCell(adjacentCell, cellOccupantsScratch);
                foreach(var occupant in cellOccupantsScratch){
                    if(occupant == null)
                        continue;
                    if(!occupant.TryGetComponent<Building>(out var neighbor) || neighbor == home)
                        continue;
                    if(neighbor.buildingName == LemmFarmBuildingName)
                        adjacentLemmFarmsScratch.Add(neighbor);
                }
            }
        }

        effectiveMaxWorkers = baseMaxWorkers + adjacentLemmFarmsScratch.Count * 2;
        EnforceWorkerCap();
    }

    /// <summary>Drops count to <see cref="effectiveMaxWorkers"/>; prefers idle workers, then most recently spawned.</summary>
    private void EnforceWorkerCap(){
        while(workers.Count > effectiveMaxWorkers){
            Lemm remove = null;
            bool removeIdle = false;
            float removeSpawnTime = float.NegativeInfinity;

            foreach(var w in workers){
                if(w == null)
                    continue;

                bool idle = w.workerState == Lemm.WorkerState.Idle;
                float spawnTime = workerMotionStates.TryGetValue(w, out var motion) ? motion.spawnTime : 0f;

                if(remove == null){
                    remove = w;
                    removeIdle = idle;
                    removeSpawnTime = spawnTime;
                    continue;
                }

                if(idle && !removeIdle){
                    remove = w;
                    removeIdle = true;
                    removeSpawnTime = spawnTime;
                    continue;
                }
                if(!idle && removeIdle)
                    continue;

                if(spawnTime >= removeSpawnTime){
                    remove = w;
                    removeIdle = idle;
                    removeSpawnTime = spawnTime;
                }
            }

            if(remove == null)
                break;

            DestroyWorker(remove);
        }
    }

    private static void FillOccupiedGridCellsAlignedWithGridManager(Building building, List<Vector2Int> results){
        results.Clear();
        if(building == null || GridManager.Instance == null)
            return;

        Vector3 centerOffset = new Vector3(building.centerOffset.x, 0f, building.centerOffset.y);
        Vector2Int anchor = GridManager.Instance.WorldToGrid(building.transform.position - centerOffset);
        if(building.occupiedCellOffsets == null || building.occupiedCellOffsets.Length == 0){
            results.Add(anchor);
            return;
        }

        foreach(var o in building.occupiedCellOffsets)
            results.Add(anchor + o);
    }

    private void TickWorker(Lemm worker){
        if(!ValidateWorkerIntegrity(worker))
            return;

        worker.TryAdvancePath();

        if(worker.HasTarget || worker.HasPathQueue)
            return;

        if(activeTasks.TryGetValue(worker, out var activeTask)){
            if(worker.workerState == Lemm.WorkerState.ToPickup){
                HandlePickup(worker, activeTask);
                return;
            }

            if(worker.workerState == Lemm.WorkerState.ToDropoff){
                HandleDropoff(worker, activeTask);
                return;
            }
        }

        TryAssignTask(worker);
    }

    private bool ValidateWorkerIntegrity(Lemm worker){
        if(worker == null)
            return false;

        Network network = GetPrimaryNetwork();
        Connection connectionUnderWorker = GetRoadConnectionUnderWorker(worker.transform.position);
        bool onValidConnection = network != null
            && connectionUnderWorker != null
            && connectionUnderWorker.Networks.Contains(network);

        if(!onValidConnection){
            DestroyWorker(worker);
            return false;
        }

        if(IsWorkerStuck(worker)){
            DestroyWorker(worker);
            return false;
        }

        if(worker.workerState == Lemm.WorkerState.Idle)
            return true;

        bool goalInvalid = worker.destination == null
            || !worker.destination.Networks.Contains(network);
        if(goalInvalid){
            DropWorkerItem(worker);
            ClearWorkerTask(worker);
        }

        return true;
    }

    private Connection GetRoadConnectionUnderWorker(Vector3 worldPosition){
        if(GridManager.Instance == null)
            return null;

        Vector2Int centerCell = GridManager.Instance.WorldToGrid(worldPosition);
        Vector2Int[] searchCells = new Vector2Int[]{
            centerCell,
            centerCell + Vector2Int.up,
            centerCell + Vector2Int.down,
            centerCell + Vector2Int.left,
            centerCell + Vector2Int.right,
            centerCell + new Vector2Int(1, 1),
            centerCell + new Vector2Int(1, -1),
            centerCell + new Vector2Int(-1, 1),
            centerCell + new Vector2Int(-1, -1)
        };

        Connection bestRoad = null;
        float bestDistance = float.MaxValue;
        foreach(var cell in searchCells){
            foreach(var connection in GridManager.Instance.GetConnectionsAtCell(cell)){
                if(connection == null || !connection.IsNetworkCarrier())
                    continue;

                Vector3 delta = connection.transform.position - worldPosition;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if(distance < bestDistance){
                    bestDistance = distance;
                    bestRoad = connection;
                }
            }
        }

        if(bestRoad == null)
            return null;

        float maxConnectionDistance = Mathf.Max(0.01f, GridManager.Instance.griddCellSize * 1.5f);
        return bestDistance <= maxConnectionDistance * maxConnectionDistance
            ? bestRoad
            : null;
    }

    private void DestroyWorker(Lemm worker){
        if(worker == null)
            return;

        DropWorkerItem(worker);
        ReleaseReservation(worker);
        activeTasks.Remove(worker);
        workerMotionStates.Remove(worker);
        workers.Remove(worker);
        Destroy(worker.gameObject);
    }

    private bool IsWorkerStuck(Lemm worker){
        if(worker == null)
            return false;

        WorkerMotionState motionState = GetOrCreateMotionState(worker);
        if(Time.time - motionState.spawnTime < spawnStuckGraceSeconds)
            return false;

        if(worker.workerState == Lemm.WorkerState.Idle || (!worker.HasTarget && !worker.HasPathQueue)){
            motionState.lastMeaningfulPosition = worker.transform.position;
            motionState.lastMeaningfulMoveTime = Time.time;
            return false;
        }

        Vector3 delta = worker.transform.position - motionState.lastMeaningfulPosition;
        delta.y = 0f;
        float meaningfulMoveDistanceSquared = meaningfulMoveDistance * meaningfulMoveDistance;
        if(delta.sqrMagnitude >= meaningfulMoveDistanceSquared){
            motionState.lastMeaningfulPosition = worker.transform.position;
            motionState.lastMeaningfulMoveTime = Time.time;
            return false;
        }

        return Time.time - motionState.lastMeaningfulMoveTime >= stuckTimeoutSeconds;
    }

    private WorkerMotionState GetOrCreateMotionState(Lemm worker){
        if(workerMotionStates.TryGetValue(worker, out var state))
            return state;

        state = new WorkerMotionState{
            lastMeaningfulPosition = worker.transform.position,
            lastMeaningfulMoveTime = Time.time,
            spawnTime = Time.time
        };
        workerMotionStates[worker] = state;
        return state;
    }

    private void CleanupWorkerMotionStates(){
        List<Lemm> invalidWorkers = new List<Lemm>();
        foreach(var kvp in workerMotionStates){
            if(kvp.Key == null || !workers.Contains(kvp.Key))
                invalidWorkers.Add(kvp.Key);
        }

        foreach(var invalidWorker in invalidWorkers)
            workerMotionStates.Remove(invalidWorker);
    }

    private void DropWorkerItem(Lemm worker){
        if(worker == null || worker.inventorySlot == null || worker.inventorySlot.item == null)
            return;

        Item carriedItem = worker.inventorySlot.item;
        bool dropped = HeldItem.Instance != null
            && DroppedItem.createDroppedItem(carriedItem, worker.transform.position, HeldItem.Instance.droppedItemPrefab);
        if(!dropped)
            Item.Destroy(carriedItem);

        worker.inventorySlot.item = null;
        worker.SetCarrying(false);
        worker.UpdateCarrying();
    }

    private void TryAssignTask(Lemm worker){
        var network = GetPrimaryNetwork();
        if(network == null)
            return;

        if(!TryCreateDeliveryTask(network, worker, out var task))
            return;

        activeTasks[worker] = task;
        worker.workerState = Lemm.WorkerState.ToPickup;
        worker.destination = task.sourceBuilding.GetComponent<Connection>();

        ReserveDestination(worker, task);

        List<Vector3> pickupPath = BuildPathToBuilding(worker.transform.position, task.sourceBuilding, network);
        worker.SetPath(pickupPath);
        worker.TryAdvancePath();
    }

    private bool TryCreateDeliveryTask(Network network, Lemm worker, out DeliveryTask task){
        task = null;
        List<Building> buildings = network.Connections
            .Where(connection => connection != null && !connection.IsNetworkCarrier())
            .Select(connection => connection.GetComponent<Building>())
            .Where(building => building != null)
            .Distinct()
            .ToList();

        deliverySourceBuffer.Clear();
        foreach(var sourceBuilding in buildings){
            if(sourceBuilding == null || sourceBuilding == GetComponent<Building>())
                continue;

            Inventory sourceInventory = sourceBuilding.GetComponent<Inventory>();
            if(sourceInventory == null)
                continue;

            for(int sourceSlotIndex = 0; sourceSlotIndex < sourceInventory.inventorySlots.Count; sourceSlotIndex++){
                InventorySlot sourceSlot = sourceInventory.inventorySlots[sourceSlotIndex];
                if(sourceSlot == null || !OutputGroup.Contains(sourceSlot.groupName) || sourceSlot.item == null || sourceSlot.item.quantity <= 0)
                    continue;

                int carryCapacity = worker.maxItems;
                int sourceAvailable = Mathf.Min(carryCapacity, sourceSlot.item.quantity);
                if(sourceAvailable <= 0)
                    continue;

                var sourcePick = new DeliverySourcePick{
                    sourceBuilding = sourceBuilding,
                    sourceInventory = sourceInventory,
                    sourceSlotIndex = sourceSlotIndex,
                    sourceAvailable = sourceAvailable
                };

                CollectDeliveryDestinations(buildings, worker, sourcePick, deliveryDestinationBuffer);
                if(deliveryDestinationBuffer.Count > 0)
                    deliverySourceBuffer.Add(sourcePick);
            }
        }

        if(deliverySourceBuffer.Count == 0)
            return false;

        DeliverySourcePick chosenSource = deliverySourceBuffer[Random.Range(0, deliverySourceBuffer.Count)];
        CollectDeliveryDestinations(buildings, worker, chosenSource, deliveryDestinationBuffer);
        if(deliveryDestinationBuffer.Count == 0)
            return false;

        DeliveryDestinationPick chosenDest = deliveryDestinationBuffer[Random.Range(0, deliveryDestinationBuffer.Count)];
        InventorySlot chosenSourceSlot = chosenSource.sourceInventory.inventorySlots[chosenSource.sourceSlotIndex];

        task = new DeliveryTask{
            sourceBuilding = chosenSource.sourceBuilding,
            sourceInventory = chosenSource.sourceInventory,
            sourceSlotIndex = chosenSource.sourceSlotIndex,
            destinationBuilding = chosenDest.destinationBuilding,
            destinationInventory = chosenDest.destinationInventory,
            destinationSlotIndex = chosenDest.destinationSlotIndex,
            itemTemplate = chosenSourceSlot.item,
            quantity = chosenDest.transferQuantity
        };
        return true;
    }

    private void CollectDeliveryDestinations(List<Building> buildings, Lemm worker, DeliverySourcePick source, List<DeliveryDestinationPick> results){
        results.Clear();
        if(source.sourceInventory == null
            || source.sourceSlotIndex < 0
            || source.sourceSlotIndex >= source.sourceInventory.inventorySlots.Count)
            return;

        InventorySlot sourceSlot = source.sourceInventory.inventorySlots[source.sourceSlotIndex];
        if(sourceSlot == null || sourceSlot.item == null || sourceSlot.item.quantity <= 0)
            return;

        int sourceAvailable = Mathf.Min(source.sourceAvailable, sourceSlot.item.quantity);
        if(sourceAvailable <= 0)
            return;

        foreach(var destinationBuilding in buildings){
            if(destinationBuilding == null || destinationBuilding == source.sourceBuilding)
                continue;

            Inventory destinationInventory = destinationBuilding.GetComponent<Inventory>();
            if(destinationInventory == null)
                continue;

            for(int destinationSlotIndex = 0; destinationSlotIndex < destinationInventory.inventorySlots.Count; destinationSlotIndex++){
                InventorySlot destinationSlot = destinationInventory.inventorySlots[destinationSlotIndex];
                if(destinationSlot == null || !InputGroup.Contains(destinationSlot.groupName))
                    continue;
                if(!destinationSlot.IsItemAllowed(sourceSlot.item))
                    continue;

                int openCapacity = GetRemainingDestinationCapacity(
                    destinationInventory,
                    destinationSlotIndex,
                    sourceSlot.item.itemName,
                    sourceSlot.item.maxQuantity
                );
                int transferQuantity = Mathf.Min(sourceAvailable, openCapacity);
                if(transferQuantity <= 0)
                    continue;

                Item transferPreview = Item.InstantiateCopy(sourceSlot.item);
                transferPreview.quantity = transferQuantity;
                bool canAcceptCleanly = destinationSlot.canItemBeAddedCleanly(transferPreview);
                Item.Destroy(transferPreview);
                if(!canAcceptCleanly)
                    continue;

                results.Add(new DeliveryDestinationPick{
                    destinationBuilding = destinationBuilding,
                    destinationInventory = destinationInventory,
                    destinationSlotIndex = destinationSlotIndex,
                    transferQuantity = transferQuantity
                });
            }
        }
    }

    private void HandlePickup(Lemm worker, DeliveryTask task){
        if(task == null || task.sourceInventory == null){
            ClearWorkerTask(worker);
            return;
        }

        if(task.sourceSlotIndex < 0 || task.sourceSlotIndex >= task.sourceInventory.inventorySlots.Count){
            ClearWorkerTask(worker);
            return;
        }

        InventorySlot sourceSlot = task.sourceInventory.inventorySlots[task.sourceSlotIndex];
        if(sourceSlot == null || sourceSlot.item == null || sourceSlot.item.quantity <= 0){
            ClearWorkerTask(worker);
            return;
        }

        int quantity = Mathf.Min(task.quantity, sourceSlot.item.quantity);
        if(quantity <= 0){
            ClearWorkerTask(worker);
            return;
        }

        worker.inventorySlot.AddItem(ref sourceSlot.item);
        worker.SetCarrying(true);
        worker.workerState = Lemm.WorkerState.ToDropoff;
        worker.destination = task.destinationBuilding.GetComponent<Connection>();

        Network network = GetPrimaryNetwork();
        if(network == null){
            ClearWorkerTask(worker);
            return;
        }

        List<Vector3> dropoffPath = BuildPathToBuilding(worker.transform.position, task.destinationBuilding, network);
        worker.SetPath(dropoffPath);
        worker.TryAdvancePath();
        worker.UpdateCarrying();
    }

    private void HandleDropoff(Lemm worker, DeliveryTask task){
        if(task == null || task.destinationInventory == null || worker.inventorySlot.item == null){
            ClearWorkerTask(worker);
            return;
        }

        ReleaseReservation(worker);

        Item carried = worker.inventorySlot.item;
        bool triggersObjectives = task.destinationInventory.triggersObjectives;
        Inventory inv = task.destinationInventory;

        bool deliveredAll = TryDeliverCarriedToDestinationBuilding(inv, ref carried, triggersObjectives);
        worker.inventorySlot.item = carried;

        if(!deliveredAll){
            task.quantity = carried != null ? carried.quantity : 0;
            if(carried != null && carried.quantity > 0){
                if(TryFindReservationSlotForRemainder(inv, carried, out int reserveSlotIndex)){
                    task.destinationSlotIndex = reserveSlotIndex;
                    ReserveDestination(worker, task);
                    return;
                }
                if(TryRetargetWorkerToAlternateDropoff(worker, task, carried, task.destinationBuilding))
                    return;
                DropWorkerItem(worker);
                ClearWorkerTask(worker);
            }
            return;
        }

        worker.SetCarrying(false);
        ClearWorkerTask(worker);
        worker.UpdateCarrying();
    }

    /// <summary>
    /// Merges carried items into existing matching stacks (input group), then places any remainder in the first empty input slot.
    /// </summary>
    private bool TryDeliverCarriedToDestinationBuilding(Inventory destinationInventory, ref Item carried, bool triggersObjectives){
        if(carried == null || carried.quantity <= 0)
            return true;

        for(int i = 0; i < destinationInventory.inventorySlots.Count; i++){
            InventorySlot slot = destinationInventory.inventorySlots[i];
            if(slot == null || !InputGroup.Contains(slot.groupName))
                continue;
            if(slot.item == null || slot.item.itemName != carried.itemName)
                continue;
            if(!slot.IsItemAllowed(carried))
                continue;

            if(slot.AddItem(ref carried, triggersObjectives, destinationInventory)){
                carried = null;
                return true;
            }
            if(carried == null || carried.quantity <= 0)
                return true;
        }

        for(int i = 0; i < destinationInventory.inventorySlots.Count; i++){
            InventorySlot slot = destinationInventory.inventorySlots[i];
            if(slot == null || !InputGroup.Contains(slot.groupName))
                continue;
            if(slot.item != null)
                continue;
            if(!slot.IsItemAllowed(carried))
                continue;

            if(slot.AddItem(ref carried, triggersObjectives, destinationInventory)){
                carried = null;
                return true;
            }
            if(carried == null || carried.quantity <= 0)
                return true;
        }

        return carried == null || carried.quantity <= 0;
    }

    private bool TryFindReservationSlotForRemainder(Inventory inventory, Item carried, out int slotIndex){
        slotIndex = -1;
        if(inventory == null || carried == null || carried.quantity <= 0)
            return false;

        for(int i = 0; i < inventory.inventorySlots.Count; i++){
            InventorySlot slot = inventory.inventorySlots[i];
            if(slot == null || !InputGroup.Contains(slot.groupName))
                continue;
            if(!slot.IsItemAllowed(carried))
                continue;

            int openCapacity = GetRemainingDestinationCapacity(
                inventory,
                i,
                carried.itemName,
                carried.maxQuantity
            );
            if(openCapacity <= 0)
                continue;

            Item preview = Item.InstantiateCopy(carried);
            preview.quantity = Mathf.Min(carried.quantity, openCapacity);
            bool canAcceptCleanly = slot.canItemBeAddedCleanly(preview);
            Item.Destroy(preview);
            if(!canAcceptCleanly)
                continue;

            slotIndex = i;
            return true;
        }

        return false;
    }

    private bool TryRetargetWorkerToAlternateDropoff(Lemm worker, DeliveryTask task, Item carried, Building excludeBuilding){
        Network network = GetPrimaryNetwork();
        if(network == null || worker == null || task == null || carried == null || carried.quantity <= 0)
            return false;

        List<Building> buildings = network.Connections
            .Where(connection => connection != null && !connection.IsNetworkCarrier())
            .Select(connection => connection.GetComponent<Building>())
            .Where(building => building != null)
            .Distinct()
            .ToList();

        deliveryDestinationBuffer.Clear();
        CollectInputDestinationsForCarriedItem(buildings, carried, excludeBuilding, deliveryDestinationBuffer);
        if(deliveryDestinationBuffer.Count == 0)
            return false;

        DeliveryDestinationPick pick = deliveryDestinationBuffer[Random.Range(0, deliveryDestinationBuffer.Count)];
        task.destinationBuilding = pick.destinationBuilding;
        task.destinationInventory = pick.destinationInventory;
        task.destinationSlotIndex = pick.destinationSlotIndex;
        task.itemTemplate = carried;
        task.quantity = carried.quantity;

        worker.destination = task.destinationBuilding.GetComponent<Connection>();
        ReserveDestination(worker, task);
        List<Vector3> path = BuildPathToBuilding(worker.transform.position, task.destinationBuilding, network);
        worker.SetPath(path);
        worker.TryAdvancePath();
        return true;
    }

    private void CollectInputDestinationsForCarriedItem(
        List<Building> buildings,
        Item carried,
        Building excludeDestination,
        List<DeliveryDestinationPick> results
    ){
        results.Clear();
        if(carried == null || carried.quantity <= 0)
            return;

        foreach(var building in buildings){
            if(building == null || building == excludeDestination)
                continue;

            Inventory destinationInventory = building.GetComponent<Inventory>();
            if(destinationInventory == null)
                continue;

            for(int destinationSlotIndex = 0; destinationSlotIndex < destinationInventory.inventorySlots.Count; destinationSlotIndex++){
                InventorySlot destinationSlot = destinationInventory.inventorySlots[destinationSlotIndex];
                if(destinationSlot == null || !InputGroup.Contains(destinationSlot.groupName))
                    continue;
                if(!destinationSlot.IsItemAllowed(carried))
                    continue;

                int openCapacity = GetRemainingDestinationCapacity(
                    destinationInventory,
                    destinationSlotIndex,
                    carried.itemName,
                    carried.maxQuantity
                );
                int transferQuantity = Mathf.Min(carried.quantity, openCapacity);
                if(transferQuantity <= 0)
                    continue;

                Item transferPreview = Item.InstantiateCopy(carried);
                transferPreview.quantity = transferQuantity;
                bool canAcceptCleanly = destinationSlot.canItemBeAddedCleanly(transferPreview);
                Item.Destroy(transferPreview);
                if(!canAcceptCleanly)
                    continue;

                results.Add(new DeliveryDestinationPick{
                    destinationBuilding = building,
                    destinationInventory = destinationInventory,
                    destinationSlotIndex = destinationSlotIndex,
                    transferQuantity = transferQuantity
                });
            }
        }
    }

    private void ClearWorkerTask(Lemm worker){
        activeTasks.Remove(worker);
        ReleaseReservation(worker);
        if(worker != null){
            worker.destination = null;
            worker.workerState = Lemm.WorkerState.Idle;
            worker.SetPath(null);
        }
    }

    private Network GetPrimaryNetwork(){
        Connection homeConnection = GetComponent<Connection>();
        if(homeConnection == null || homeConnection.Networks == null || homeConnection.Networks.Count == 0)
            return null;
        return homeConnection.Networks[0];
    }

    private Connection FindBestSpawnRoad(){
        Network network = GetPrimaryNetwork();
        if(network == null)
            return null;

        Connection homeConnection = GetComponent<Connection>();
        if(homeConnection == null)
            return network.Connections.FirstOrDefault(connection => connection != null && connection.IsNetworkCarrier());

        Connection adjacentRoad = homeConnection
            .GetAdjacentMatchingConnections()
            .FirstOrDefault(connection => connection != null && connection.IsNetworkCarrier() && connection.Networks.Contains(network));
        if(adjacentRoad != null)
            return adjacentRoad;

        return network.Connections.FirstOrDefault(connection => connection != null && connection.IsNetworkCarrier());
    }

    private void ReserveDestination(Lemm worker, DeliveryTask task){
        ReleaseReservation(worker);

        reservations.Add(new DeliveryReservation{
            worker = worker,
            destinationInventory = task.destinationInventory,
            destinationSlotIndex = task.destinationSlotIndex,
            itemName = task.itemTemplate.itemName,
            quantity = task.quantity
        });
    }

    private void ReleaseReservation(Lemm worker){
        reservations.RemoveAll(reservation => reservation.worker == worker);
    }

    private int GetRemainingDestinationCapacity(Inventory inventory, int slotIndex, string itemName, int incomingItemMaxQuantity){
        if(inventory == null || slotIndex < 0 || slotIndex >= inventory.inventorySlots.Count)
            return 0;

        InventorySlot slot = inventory.inventorySlots[slotIndex];
        if(slot == null)
            return 0;

        int max = slot.maxQuantityOverride > 0
            ? slot.maxQuantityOverride
            : (slot.item != null ? slot.item.maxQuantity : Mathf.Max(0, incomingItemMaxQuantity));
        int current = slot.item != null ? slot.item.quantity : 0;

        int reserved = 0;
        foreach(var reservation in reservations){
            if(reservation.destinationInventory != inventory || reservation.destinationSlotIndex != slotIndex)
                continue;
            if(!string.Equals(reservation.itemName, itemName, System.StringComparison.Ordinal))
                continue;
            reserved += reservation.quantity;
        }

        return Mathf.Max(0, max - current - reserved);
    }

    private void CleanupReservationsForInvalidWorkers(){
        reservations.RemoveAll(reservation => reservation.worker == null || !activeTasks.ContainsKey(reservation.worker));
    }

    private List<Vector3> BuildPathToBuilding(Vector3 startPosition, Building targetBuilding, Network network){
        List<Vector3> waypoints = new List<Vector3>();
        if(targetBuilding == null || network == null)
            return waypoints;

        Connection targetConnection = targetBuilding.GetComponent<Connection>();
        if(targetConnection == null)
            return waypoints;

        List<Connection> roads = network.Connections
            .Where(connection => connection != null && connection.IsNetworkCarrier())
            .Distinct()
            .ToList();
        if(roads.Count == 0)
            return waypoints;

        List<Connection> targetRoads = targetConnection
            .GetAdjacentMatchingConnections()
            .Where(connection => connection != null && connection.IsNetworkCarrier() && connection.Networks.Contains(network))
            .Distinct()
            .ToList();
        if(targetRoads.Count == 0)
            return waypoints;

        RoadNode startNode = GetClosestNodeForRoads(roads, startPosition);
        RoadNode endNode = GetClosestNodeForRoads(targetRoads, targetBuilding.transform.position);
        List<RoadNode> nodePath = FindRoadPath(startNode, endNode, network);

        foreach(var node in nodePath)
            waypoints.Add(GetRoadCornerPosition(node.road, node.corner));

        Vector3 approachPoint = waypoints.Count > 0 ? waypoints[waypoints.Count - 1] : startPosition;
        waypoints.Add(GetBuildingTouchPoint(targetBuilding, approachPoint));
        return waypoints;
    }

    private RoadNode GetClosestNodeForRoads(List<Connection> roads, Vector3 point){
        RoadNode bestNode = new RoadNode(roads[0], RoadCorner.TopRight);
        float bestDistance = float.MaxValue;

        foreach(var road in roads){
            foreach(RoadCorner corner in System.Enum.GetValues(typeof(RoadCorner))){
                Vector3 nodePos = GetRoadCornerPosition(road, corner);
                float distance = Vector3.SqrMagnitude(nodePos - point);
                if(distance < bestDistance){
                    bestDistance = distance;
                    bestNode = new RoadNode(road, corner);
                }
            }
        }

        return bestNode;
    }

    private List<RoadNode> FindRoadPath(RoadNode startNode, RoadNode endNode, Network network){
        Queue<RoadNode> frontier = new Queue<RoadNode>();
        Dictionary<(int, int), (int, int)> cameFrom = new Dictionary<(int, int), (int, int)>();
        Dictionary<(int, int), RoadNode> nodeLookup = new Dictionary<(int, int), RoadNode>();

        (int, int) startKey = GetNodeKey(startNode);
        (int, int) endKey = GetNodeKey(endNode);

        frontier.Enqueue(startNode);
        cameFrom[startKey] = startKey;
        nodeLookup[startKey] = startNode;

        while(frontier.Count > 0){
            RoadNode current = frontier.Dequeue();
            (int, int) currentKey = GetNodeKey(current);
            if(currentKey == endKey)
                break;

            foreach(var next in GetOutgoingNodes(current, network)){
                (int, int) nextKey = GetNodeKey(next);
                if(cameFrom.ContainsKey(nextKey))
                    continue;

                frontier.Enqueue(next);
                cameFrom[nextKey] = currentKey;
                nodeLookup[nextKey] = next;
            }
        }

        if(!cameFrom.ContainsKey(endKey))
            return new List<RoadNode>{ startNode, endNode };

        List<RoadNode> path = new List<RoadNode>();
        (int, int) cursor = endKey;
        while(cursor != startKey){
            path.Add(nodeLookup[cursor]);
            cursor = cameFrom[cursor];
        }
        path.Add(startNode);
        path.Reverse();
        return path;
    }

    private IEnumerable<RoadNode> GetOutgoingNodes(RoadNode node, Network network){
        yield return new RoadNode(node.road, GetNextCounterClockwise(node.corner));

        Vector2Int direction = GetOutboundDirection(node.corner);
        Connection adjacentRoad = GetAdjacentRoad(node.road, direction, network);
        if(adjacentRoad != null)
            yield return new RoadNode(adjacentRoad, GetInboundCornerForDirection(direction));
    }

    private Connection GetAdjacentRoad(Connection road, Vector2Int direction, Network network){
        if(road == null || network == null || GridManager.Instance == null)
            return null;

        Building building = road.GetComponent<Building>();
        if(building == null)
            return null;

        Vector2Int adjacentCell = building.getGridPosition() + direction;
        foreach(var candidate in GridManager.Instance.GetConnectionsAtCell(adjacentCell)){
            if(candidate == null || !candidate.IsNetworkCarrier())
                continue;
            if(!candidate.Networks.Contains(network))
                continue;
            return candidate;
        }

        return null;
    }

    private static RoadCorner GetNextCounterClockwise(RoadCorner corner){
        switch(corner){
            case RoadCorner.TopRight: return RoadCorner.TopLeft;
            case RoadCorner.TopLeft: return RoadCorner.BottomLeft;
            case RoadCorner.BottomLeft: return RoadCorner.BottomRight;
            default: return RoadCorner.TopRight;
        }
    }

    private static Vector2Int GetOutboundDirection(RoadCorner corner){
        switch(corner){
            case RoadCorner.TopRight: return Vector2Int.up;
            case RoadCorner.TopLeft: return Vector2Int.left;
            case RoadCorner.BottomLeft: return Vector2Int.down;
            default: return Vector2Int.right;
        }
    }

    private static RoadCorner GetInboundCornerForDirection(Vector2Int direction){
        if(direction == Vector2Int.up)
            return RoadCorner.BottomRight;
        if(direction == Vector2Int.left)
            return RoadCorner.TopRight;
        if(direction == Vector2Int.down)
            return RoadCorner.TopLeft;
        return RoadCorner.BottomLeft;
    }

    private static (int, int) GetNodeKey(RoadNode node){
        int roadId = node.road != null ? node.road.GetInstanceID() : 0;
        int cornerId = (int)node.corner;
        return (roadId, cornerId);
    }

    private Vector3 GetClosestRoadCornerPosition(Connection road, Vector3 nearPosition){
        Vector3 bestPos = GetRoadCornerPosition(road, RoadCorner.TopRight);
        float bestDistance = Vector3.SqrMagnitude(bestPos - nearPosition);

        foreach(RoadCorner corner in System.Enum.GetValues(typeof(RoadCorner))){
            Vector3 candidate = GetRoadCornerPosition(road, corner);
            float distance = Vector3.SqrMagnitude(candidate - nearPosition);
            if(distance < bestDistance){
                bestDistance = distance;
                bestPos = candidate;
            }
        }

        return bestPos;
    }

    private Vector3 GetRoadCornerPosition(Connection road, RoadCorner corner){
        if(road == null)
            return transform.position;

        Building roadBuilding = road.GetComponent<Building>();
        if(roadBuilding == null || GridManager.Instance == null)
            return road.transform.position;

        Vector3 gridCenter = GridManager.Instance.GridToWorld(roadBuilding.getGridPosition());
        Vector3 centerOffset = new Vector3(roadBuilding.centerOffset.x, 0f, roadBuilding.centerOffset.y);
        Vector3 center = gridCenter + centerOffset;

        float halfCenter = GridManager.Instance.griddCellSize * CenterSquareFraction * 0.5f;
        switch(corner){
            case RoadCorner.TopRight: return center + new Vector3(halfCenter, 0f, halfCenter);
            case RoadCorner.TopLeft: return center + new Vector3(-halfCenter, 0f, halfCenter);
            case RoadCorner.BottomLeft: return center + new Vector3(-halfCenter, 0f, -halfCenter);
            default: return center + new Vector3(halfCenter, 0f, -halfCenter);
        }
    }

    private Vector3 GetBuildingTouchPoint(Building targetBuilding, Vector3 fromPosition){
        if(targetBuilding == null)
            return transform.position;

        Collider[] colliders = targetBuilding.GetComponentsInChildren<Collider>();
        if(colliders == null || colliders.Length == 0)
            return targetBuilding.transform.position;

        Vector3 closestPoint = colliders[0].ClosestPoint(fromPosition);
        float closestDistance = Vector3.SqrMagnitude(closestPoint - fromPosition);

        for(int i = 1; i < colliders.Length; i++){
            Collider collider = colliders[i];
            if(collider == null)
                continue;

            Vector3 candidate = collider.ClosestPoint(fromPosition);
            float candidateDistance = Vector3.SqrMagnitude(candidate - fromPosition);
            if(candidateDistance < closestDistance){
                closestDistance = candidateDistance;
                closestPoint = candidate;
            }
        }

        return closestPoint;
    }
}
