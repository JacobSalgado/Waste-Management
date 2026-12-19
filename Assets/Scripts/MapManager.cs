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

public class MapManager : MonoBehaviour
{
    private Pathfinding pathfinding;

    [Header("Grid")]
    [SerializeField] private UnityEngine.Grid tilemapGrid;
    [SerializeField] private int gridWidth = 10;
    [SerializeField] private int gridHeight = 10;

    //[Header("Visuals")]
    //[SerializeField] private PathfindingVisual pathfindingVisual;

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
    [SerializeField] private TextMeshProUGUI currentScore;
    [SerializeField] private TextMeshProUGUI currencyAmount;
    [SerializeField] private TextMeshProUGUI trucksReady;
    [SerializeField] private GameObject statsPanel;

    [SerializeField] private GameObject gridSpace; // contains all the visual tiles of the map
    private readonly HashSet<Vector2Int> presetBarriers = new HashSet<Vector2Int>();

    private readonly List<Facility> facilities = new List<Facility>();
    private readonly Dictionary<Vector2Int, Facility> facilitiesByCell = new Dictionary<Vector2Int, Facility>();

    private bool gameStarted;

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
        if (gameStarted) return;
        gameStarted = true;

        Debug.Log("begin game function called!");
        gridSpace.SetActive(true);
        CreateTileMapGrid();
        ApplyBarriers(); // sets what is and what isn't walkable on the tile
        PlaceFacilities(); // sets down locations of facilities. can be edited in inspector. need to create facility object and give it proper details
        //leftMouseClick.Enable();
        TruckFleetManager.Instance.SpawnStartingTrucks(); // spawns available trucks
        GameManager.Instance.StartShift(); // startshift last so the timer doesn't start early and so the map is ready before the shift can start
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

        // Block every cell covered by a 3D model placed under the Barriers tilemap
        foreach (Transform child in barrierTilemap.transform)
        {
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

            // Shrink slightly so a model touching a cell edge doesn't block the neighbor
            float inset = grid.GetCellSize() * 0.1f;
            grid.GetXY(bounds.min + new Vector3(inset, inset, 0f), out int minX, out int minY);
            grid.GetXY(bounds.max - new Vector3(inset, inset, 0f), out int maxX, out int maxY);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (!grid.IsValidGridPosition(cell)) continue;
                    pathfinding.GetNode(x, y).SetIsWalkable(false);
                    presetBarriers.Add(cell);
                }
            }
        }

        Debug.Log($"Barriers applied: {presetBarriers.Count} cells");
        //barrierTilemap.GetComponent<TilemapRenderer>().enabled = false;
    }

    private void GameplayUI()
    {
        timeRemaining.text = string.Format("{0:00}:{1:00}", GameManager.Instance.minutes, GameManager.Instance.seconds);
        currencyAmount.text = string.Format("${0:n0}", GameManager.Instance.PlayerMoney);
        currentScore.text = string.Format("Score: " + GameManager.Instance.CurrentScore);

        TruckFleetManager fleet = TruckFleetManager.Instance;
        trucksReady.text = string.Format("Trucks Ready: {0}/{1}", fleet.ReadyTruckCount(), fleet.TruckCount());
    }

    public bool TryGetFacility(Vector2Int cell, out Facility facility)
    {
        return facilitiesByCell.TryGetValue(cell, out facility);
    }

    public Facility FindFacilityFor(WasteType type)
    {
        foreach (Facility facility in facilities)
            if (facility.Accepts(type)) return facility;
        return null;
    }

    public void OpenStats()
    {
        statsPanel.SetActive(true);
    }

    public void CloseStats()
    {
        statsPanel.SetActive(false);
    }
}
