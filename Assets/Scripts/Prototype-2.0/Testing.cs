using CodeMonkey;
using CodeMonkey.Utils;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

[System.Serializable]
public struct FacilityPlacement
{
    public FacilityData data;
    public Vector2Int cell;
}

public class Testing : MonoBehaviour
{
    private Pathfinding pathfinding;

    [Header("Grid")]
    [SerializeField] private UnityEngine.Grid tilemapGrid;
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 10;

    //[Header("Visuals")]
    //[SerializeField] private PathfindingVisual pathfindingVisual;

    [Header("Trucks")]
    [SerializeField] private TruckData truckData;
    [SerializeField] private Vector2Int spawnCell = new Vector2Int(0, 0);
    [SerializeField] private WasteData testCargo;

    [Header("Input")]
    [SerializeField] private InputAction leftMouseClick =
        new InputAction("LeftClick", InputActionType.Button, "<Mouse>/leftButton");
    [SerializeField] private InputAction mousePosition =
        new InputAction("MousePosition", InputActionType.Value, "<Pointer>/position");

    [Header("Facility Info")]
    [SerializeField] private List<FacilityPlacement> facilityPlacements;
    [SerializeField] private Transform facilitiesParent; // empty object to hold all instantiated facilities

    [Header("Welcome UI")]
    [SerializeField] private GameObject welcomePanel;
    [SerializeField] private GameObject directionsPanel;

    [Header("Barriers")]
    [SerializeField] private Tilemap barrierTilemap;
    [SerializeField] private TileBase barrierTile;

    [Header("Gameplay UI")]
    [SerializeField] private TextMeshProUGUI timeRemaining;

    [SerializeField] private GameObject gridSpace; // contains all the visual tiles of the map
    private readonly HashSet<Vector2Int> presetBarriers = new HashSet<Vector2Int>();

    private readonly List<Facility> facilities = new List<Facility>();
    private readonly Dictionary<Vector2Int, Facility> facilitiesByCell = new Dictionary<Vector2Int, Facility>();

    private void Awake()
    {
        gridSpace.SetActive(false);
    }

    private void Start()
    {
        //pathfindingVisual.SetGrid(pathfinding.GetGrid());
    }

    private void Update()
    {
        GameplayUI();
    }

    public void BeginGame()
    {
        Debug.Log("begin game function called!");
        GameManager.Instance.StartShift();
        gridSpace.SetActive(true);
        CreateTileMapGrid();
        ApplyBarriers(); // sets what is and what isn't walkable on the tile
        PlaceFacilities(); // sets down locations of facilities. can be edited in inspector. need to create facility object and give it proper details
        //leftMouseClick.Enable();
    }

    private void CreateTileMapGrid()
    {
        if (tilemapGrid != null)
        {
            pathfinding = new Pathfinding(gridWidth, gridHeight,
                tilemapGrid.cellSize.x, tilemapGrid.transform.position);
        }
        else
            pathfinding = new Pathfinding(gridWidth, gridHeight);
    }

    private void PlaceFacilities()
    {
        foreach (FacilityPlacement placement in facilityPlacements)
        {
            PlaceFacility(placement.data, placement.cell);
        }
        Debug.Log("Facilities count: " + facilitiesByCell.Count);
    }

    private void PlaceFacility(FacilityData data, Vector2Int originCell)
    {
        if (!CanPlace(data, originCell)) return;

        // work out the world position
        Vector3 facilityLocation;
        facilityLocation = GetFootprintCenter(originCell, data.footprint);

        // instantiate
        Facility facility = Instantiate(data.prefab, facilityLocation, GridSpace.Upright, facilitiesParent);

        // init
        facility.Init(data, originCell);
        facilities.Add(facility);

        // loop the footprint
        for (int dx = 0; dx < data.footprint.x; dx++)
        {
            for (int dy = 0; dy < data.footprint.y; dy++)
            {
                // work out which cell this is
                Vector2Int cell = originCell + new Vector2Int(dx, dy);
                Debug.Log("PlaceFacility loop: " + cell);

                // get that cell's node and make it unwalkable
                pathfinding.GetNode(cell.x, cell.y).SetIsWalkable(false);

                // register the cell in facilitiesByCell
                facilitiesByCell[cell] = facility;
            }
        }
    }

    private bool CanPlace(FacilityData data, Vector2Int originCell)
    {
        // validate -- bail out early if something is wrong
        if (data == null)
        {
            Debug.LogWarning($"Facility placement at {originCell} has no FacilityData assigned");
            return false;
        }
        if (data.prefab == null)
        {
            Debug.LogWarning($"{data.name} has no prefab assigned");
            return false;
        }
        if (data.footprint.x < 1 || data.footprint.y < 1)
        {
            Debug.LogWarning($"{data.name} has an invalid footprint {data.footprint}");
            return false;
        }


        // Footprint: every cell must be on the grid, unoccupied.
        for (int dx = 0; dx < data.footprint.x; dx++)
        {
            for (int dy = 0; dy < data.footprint.y; dy++)
            {
                Vector2Int cell = originCell + new Vector2Int(dx, dy);

                if (!IsCellFree(cell, out string reason))
                {
                    Debug.LogWarning($"Can't place {data.name} at {originCell}: cell {cell} {reason}");
                    return false;
                }
            }
        }
        return true;
    }

    private bool IsCellFree(Vector2Int cell, out string reason)
    {
        if (!pathfinding.GetGrid().IsValidGridPosition(cell))
        {
            reason = "is off grid";
            return false;
        }
        if (facilitiesByCell.ContainsKey(cell))
        {
            reason = "is taken by another facility";
            return false;
        }
        if (!pathfinding.GetNode(cell.x, cell.y).isWalkable)
        {
            reason = "is not walkable";
            return false;
        }

        reason = null;
        return true;
    }

    private Vector3 GetFootprintCenter(Vector2Int originCell, Vector2Int footprint)
    {
        Grid<PathNode> grid = pathfinding.GetGrid();
        float cellSize = grid.GetCellSize();
        Vector3 corner = grid.GetWorldPosition(originCell.x, originCell.y);

        return corner + new Vector3(footprint.x * cellSize * 0.5f, footprint.y * cellSize * 0.5f, 0f);
    }

    private void OnLeftClick(InputAction.CallbackContext context)
    {
        if (pathfinding == null) return;
        if (!Pause.GameIsPaused)
        {
            if (Physics.Raycast(Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()), out RaycastHit hit))
                Debug.Log($"Ray hit: {hit.collider.name}");
            else
                Debug.Log("Ray hit nothing");

            Vector3 worldPosition = GetMouseWorldPosition();
            pathfinding.GetGrid().GetXY(worldPosition, out int x, out int y);
            Vector2Int clickedCell = new Vector2Int(x, y);
            bool targetIsFacility = facilitiesByCell.TryGetValue(clickedCell, out Facility destination);
            Debug.Log($"world: {worldPosition} cell: ({x}, {y})");

            List<Vector3> path = pathfinding.FindWorldPath(spawnCell.x, spawnCell.y, x, y, targetIsFacility);
            Debug.Log($"path: {(path == null ? "null" : path.Count + " nodes")}");

            if (path == null)
            {
                Debug.Log($"No path from {spawnCell} to ({x}, {y})");
                return;
            }

            SpawnTruck(path, destination);

            if (path != null)
            {
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Debug.DrawLine(path[i], path[i + 1], Color.green, 5f);
                }
            }
        }
    }

    private void GridControls()
    { 
        
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 screenPosition = Mouse.current.position.ReadValue();
        Vector3 worldPosition = Camera.main.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, -Camera.main.transform.position.z));
        worldPosition.z = 0f;
        return worldPosition;
    }

    /**
     * @brief instantiates the truck
     * @param path path for the truck to follow
     */
    private void SpawnTruck(List<Vector3> path, Facility destination)
    {
        Truck truck = Instantiate(truckData.prefab, path[0], Quaternion.identity);
        truck.Init(truckData);
        truck.Destination = destination;
        truck.WasteCargo = testCargo;
        truck.SetPath(path);
        truck.OnArrived += HandleTruckArrived;
    }

    /**
     * @brief calls OnArrived event from truck script
     */
    private void HandleTruckArrived(Truck truck)
    {
        truck.OnArrived -= HandleTruckArrived;
        if (truck.Destination == null || truck.WasteCargo == null) return;

        bool correct = truck.Destination.Accepts(truck.WasteCargo.wasteType);
        Debug.Log($"{truck.WasteCargo.wasteName} → {truck.Destination.Data.displayName}: {(correct ? "CORRECT" : "WRONG")}");
        // TODO: return trips? or when modifying score
    }

    private void ApplyBarriers()
    {
        if (barrierTilemap == null) return;
        Grid<PathNode> grid = pathfinding.GetGrid();

        for (int x = 0; x < grid.GetWidth(); x++)
        {
            for (int y = 0; y < grid.GetHeight(); y++)
            {
                if (barrierTilemap.HasTile(new Vector3Int(x, y, 0)))
                {
                    pathfinding.GetNode(x, y).SetIsWalkable(false);
                    presetBarriers.Add(new Vector2Int(x, y));
                }
            }
        }
        //barrierTilemap.GetComponent<TilemapRenderer>().enabled = false;
    }

    private void GameplayUI()
    {
        timeRemaining.text = string.Format("Time Remaining: {0:00}:{1:00}", GameManager.Instance.minutes, GameManager.Instance.seconds);   
    }

    private void OnEnable()
    {
        leftMouseClick.Enable();
        mousePosition.Enable();
        leftMouseClick.performed += OnLeftClick;
    }

    private void OnDisable()
    {
        leftMouseClick.performed -= OnLeftClick;
        leftMouseClick.Disable();
        mousePosition.Disable();
    }
}
