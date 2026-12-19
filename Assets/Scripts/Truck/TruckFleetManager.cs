using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// applies the truck rules; when it delivers the waste, how it returns to origin cell, and reloading the waste (temp)
/// </summary>
public class TruckFleetManager : MonoBehaviour
{
    public static TruckFleetManager Instance 
    {
        get; private set;
    }

    public static event Action<WasteData, Facility, bool> OnDelivery;

    [Header("Fleet")]
    [SerializeField] private List<TruckData> startingTrucks = new List<TruckData>();
    [SerializeField] private int maxTrucks = 5;
    [SerializeField] private List<Vector2Int> originCells = new List<Vector2Int>();

    [SerializeField] private float sellRefundPercentage = 0.5f;

    [Header("References")]
    [SerializeField] private MapManager testing;

    [Header("Input")]
    [SerializeField] private InputAction leftMouseClick =
        new InputAction("LeftClick", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] private InputAction mousePosition =
        new InputAction("MousePosition", InputActionType.Value, "<Pointer>/position");

    private readonly List<Truck> trucks = new List<Truck>();
    private Truck selectedTruck;

    public Truck SelectedTruck => selectedTruck;

    public int TruckCount()
    {
        return trucks.Count;
    }

    public bool CanAddTruck()
    {
        if (trucks.Count < maxTrucks && trucks.Count < originCells.Count)
            return true;
        else
            return false;
    }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
        }
    }

    public void SpawnStartingTrucks()
    {
        foreach (TruckData data in startingTrucks)
            TrySpawnTruck(data);
    }

    public bool TrySpawnTruck(TruckData data)
    { 
        if (!CanAddTruck())
        {
            Debug.Log("TRUCK FLEET IS FULL");
            return false;
        }

        Vector2Int? availableOrigin = null;
        foreach (Vector2Int cell in originCells)
        {
            bool occupied = trucks.Exists(truck => truck.OriginCell == cell);
            if (!occupied)
            {
                availableOrigin = cell;
                break;
            }
        }
        if (availableOrigin == null)
        {
            Debug.LogWarning("No available origin cell for new truck.");
            return false;
        }
        Vector2Int origin = availableOrigin.Value;
        Vector3 position = Pathfinding.Instance.GetCellCenter(origin.x, origin.y);

        Truck truck = Instantiate(data.prefab, position, GridSpace.Upright);
        truck.Init(data, origin);

        // TODO: this will have to be moved when waste spawns from timer

        truck.ReachedTarget += HandleReachedTarget;
        trucks.Add(truck);
        return true;
    }

    private void Update()
    {
        if (leftMouseClick.WasPressedThisFrame())
            HandleClick();
    }

    private void HandleClick()
    {
        if (Pathfinding.Instance == null || Pause.GameIsPaused) return;
        //if (EventSystem.current.IsPointerOverGameObject()) return; // clicked UI

        Vector2 screen = mousePosition.ReadValue<Vector2>();
        if (IsPointerOverUI(screen)) return;

        // click a truck or deselect it if its already selected
        if (Physics.Raycast(Camera.main.ScreenPointToRay(screen), out RaycastHit hit))
        {
            Truck clicked = hit.collider.GetComponentInParent<Truck>();
            if (clicked != null)
            {
                Select(clicked == selectedTruck ? null : clicked);
                return;
            }
        }

        // clicked the map with a truck a selected so send it there. it will reroute if already moving
        if (selectedTruck == null) return;

        Pathfinding.Instance.GetGrid().GetXY(GetMouseWorldPosition(screen), out int x, out int y);
        Vector2Int cell = new Vector2Int(x, y);
        testing.TryGetFacility(cell, out Facility facility);

        if (!selectedTruck.GoTo(cell, facility))
            Debug.Log($"No route to {cell}");
    }

    private void Select(Truck truck)
    {
        if (selectedTruck != null)
            selectedTruck.SetSelected(false);
        selectedTruck = truck;
        if (selectedTruck != null)
            selectedTruck.SetSelected(true);
    }

    public bool TryLoadWast(int wasteId)
    {
        if (selectedTruck == null)
        {
            Debug.LogWarning("No truck selected. Cannot load waste.");
            return false;
        }
        Debug.Log($"Selected truck: {selectedTruck.name}");
        Debug.Log($"HasCargo: {selectedTruck.HasCargo}");
        Debug.Log($"WasteCargo: {selectedTruck.WasteCargo}");
        Debug.Log($"Cargo ID: {selectedTruck.WasteCargo?.ID}");

        if(selectedTruck.HasCargo)
        {
            Debug.LogWarning("Selected truck already has cargo. Cannot load waste.");
            return false;
        }

        if(selectedTruck.State != TruckState.IDLE || selectedTruck.TargetCell != selectedTruck.OriginCell)
        {
            Debug.LogWarning("Selected truck is not idle. Cannot load waste.");
            return false;
        }

        return WasteManager.Instance.TransferWaste(wasteId, selectedTruck);
    }
    private void HandleReachedTarget(Truck truck)
    {
        if (truck.Destination != null)
        {
            if (truck.HasCargo)
            {
                ActiveWasteInstance cargo = truck.UnloadCargo();
                WasteData wasteData = cargo.wasteData;

                bool correct = truck.Destination.Accepts(wasteData.wasteType);

                GameManager.Instance.ProcessDeliveryResult(correct);

                Debug.Log($"{wasteData.wasteName} → " + $"{truck.Destination.Data.displayName}: " + $"{(correct ? "CORRECT" : "WRONG")}");

                OnDelivery?.Invoke(cargo.wasteData, truck.Destination, correct);
            }

            truck.GoTo(truck.OriginCell, null); // go back to the original spot
        }
        else
        {
            if(truck.TargetCell != truck.OriginCell)
            {
                Debug.LogWarning("Truck reached a target cell but has no destination and is not at origin.");
                truck.GoTo(truck.OriginCell, null); // go back to the original spot
            }
            else
            {
                Debug.LogWarning("Truck reached a target cell but has no destination and is already at origin.");
            }
        }
        
    }

    private Vector3 GetMouseWorldPosition(Vector2 screen)
    {
        Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -Camera.main.transform.position.z));
        world.z = 0f;
        return world;
    }
    private bool IsPointerOverUI(Vector2 screen)
    {
        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = screen };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, results);

        foreach (RaycastResult result in results)
        {
            if (result.module is GraphicRaycaster) return true;   // hit came from a Canvas, so it's UI
        }
        return false;
    }

    private void OnEnable()
    {
        leftMouseClick.Enable();
        mousePosition.Enable();
    }
    private void OnDisable()
    {
        leftMouseClick.Disable();
        mousePosition.Disable();
    } 

    public bool TryPurchaseTruck(TruckData truckData, int cost)
    {
        if (!CanAddTruck())
        {
            Debug.LogWarning("Cannot purchase truck. Fleet is full.");
            return false;
        }

        if (!GameManager.Instance.TrySpendMoney(cost))
        {
            Debug.LogWarning("Not enough money to purchase truck.");
            return false;
        }

        if (TrySpawnTruck(truckData))
        {
            Debug.Log($"Purchased {truckData.name} for ${cost}.");
            return true;
        }

        GameManager.Instance.AddMoney(cost);
        return false;
    }

    public bool TrySellTruck()
    {
        if (selectedTruck == null)
        {
            Debug.LogWarning("Cannot sell truck. Truck reference is null.");
            return false;
        }

        if (selectedTruck.State != TruckState.IDLE || selectedTruck.TargetCell != selectedTruck.OriginCell)
        {
            Debug.LogWarning("Cannot sell truck. Truck is not idle or not at its origin cell.");
            return false;
        }
        
        Truck truckToSell = selectedTruck;

        int refundAmount = Mathf.RoundToInt(truckToSell.Data.cost * sellRefundPercentage);

        Select(null); // Deselect the truck before selling it
        truckToSell.ReachedTarget -= HandleReachedTarget;
        trucks.Remove(truckToSell);
        GameManager.Instance.AddMoney(refundAmount);

        Destroy(truckToSell.gameObject);
        
        return true;
    }

    public void SellTruck()
    {
        TrySellTruck();
    }

    // A truck is ready if it's empty, idle and parked at its origin.
    private static bool IsReady(Truck truck)
    {
        return !truck.HasCargo
            && truck.State == TruckState.IDLE
            && truck.TargetCell == truck.OriginCell;
    }

    public int ReadyTruckCount()
    {
        int count = 0;
        foreach (Truck truck in trucks)
        {
            if (IsReady(truck)) count++;
        }
        return count;
    }
}
