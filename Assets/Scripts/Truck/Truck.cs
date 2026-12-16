using System.Collections.Generic;
using System;
using UnityEngine;


/// <summary>
/// Allows the truck to follow a list of world-space waypoints
/// </summary>
/// 

public enum TruckState
{ 
    IDLE,
    MOVING,
    RETURNING
}

public class Truck : MonoBehaviour
{
    [SerializeField] private TruckData data;
    [SerializeField] private GameObject selectionIndicator; // highlight child object

    [Header("Movement")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float turnSpeed;

    [SerializeField] private ActiveWasteInstance wasteCargo;

    private Vector2Int originCell;

    // FOR FUTURE SCRIPTS (currency amount, pickup logic, spawner) can listen for this
    public event Action<Truck> ReachedTarget;

    public Vector2Int OriginCell
    {
        get; private set;
    }
    public Vector2Int TargetCell
    {
        get; private set;
    }
    public Facility Destination
    {
        get; set;
    }

    public ActiveWasteInstance WasteCargo
    {
        get { return wasteCargo; }
    }

    public bool HasCargo => wasteCargo != null;

    private List<Vector3> waypoints;
    private int currentIndex;

    public TruckData Data
    {
        get { return data; }
    }

    public TruckState State
    {
        get; private set;
    }

    public void Init(TruckData data, Vector2Int originCell)
    {
        this.data = data;
        moveSpeed = data.moveSpeed;
        turnSpeed = data.turnSpeed;

        OriginCell = originCell;
        TargetCell = originCell;

        State = TruckState.IDLE;
        wasteCargo = null;

        SetSelected(false);
    }

    /**
     * @brief sends the truck somewhere. Can be called while truck is moving
     */
    public bool GoTo(Vector2Int cell, Facility destination)
    {
        Vector2Int start = GetRouteStartCell();
        List<Vector3> path = Pathfinding.Instance.FindWorldPath(
            start.x, start.y, cell.x, cell.y, destination != null);

        if (path == null) return false;

        waypoints = path;
        currentIndex = 0;
        TargetCell = cell;
        Destination = destination;
        if (cell == OriginCell && destination == null)
            State = TruckState.RETURNING;
        else
            State = TruckState.MOVING;

        return true;
    }

    /**
     * @brief used for highlight indicator to show which truck is selected
     */
    public void SetSelected(bool selected)
    {
        if (selectionIndicator != null)
            selectionIndicator.SetActive(selected);
    }

    private Vector2Int GetRouteStartCell()
    {
        Vector3 from;
        if (waypoints != null) 
            from = waypoints[currentIndex]; // if the truck is moving, plan from the waypoint it's driving toward
        else
            from = transform.position; // else plan from where it's currently positioned

        Pathfinding.Instance.GetGrid().GetXY(from, out int x, out int y);
        return new Vector2Int(x, y);
    }

    /**
     * @brief call this after the truck instantiates
     */
    public void SetPath(List<Vector3> path)
    {
        waypoints = path;
        transform.position = waypoints[0];          // snap  onto starting node
        currentIndex = 1;                           // already standing on waypoint 0

        Vector3 firstDirection;
        if (path.Count > 1)
            firstDirection = path[1] - path[0];
        else
            firstDirection = Vector3.up;

        transform.rotation = GridSpace.FacingRotation(firstDirection);
    }

    private void Awake()
    {
        if (data == null)
            Debug.LogError($"{name} has no TruckData assigned", this);

        State = TruckState.IDLE;
    }

    private void Update()
    {
        if (waypoints == null) return;

        Vector3 target = waypoints[currentIndex];
        Vector3 toTarget = target - transform.position;

        // turn smoothly toward the next waypoint, staying upright on the grid
        if (toTarget.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = GridSpace.FacingRotation(toTarget);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, turnSpeed * Time.deltaTime);

        }

        // MoveTowards never overshoots, and Time.deltaTime makes speed frame-rate independent.
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);

        if (transform.position == target)
        {
            currentIndex++;
            if (currentIndex >= waypoints.Count)
            {
                waypoints = null;
                State = TruckState.IDLE;
                ReachedTarget?.Invoke(this);
            }
        }
    }

    public float getMoveSpeed()
    {
        return moveSpeed;
    }

    public float getTurnSpeed()
    {
        return turnSpeed;
    }

    private void setMoveSpeed(float newMoveSpeed)
    {
        moveSpeed = newMoveSpeed;
    }

    private void setTurnSpeed(float newTurnSpeed)
    {
        turnSpeed = newTurnSpeed;
    }

    // for upgrades later
    public void upgradeSpeed(float multiplier)
    {
        moveSpeed *= multiplier;
    }

    public bool TryLoadCargo(ActiveWasteInstance waste)
    {
        if (waste == null || HasCargo)
            return false;
        if(State != TruckState.IDLE || TargetCell != OriginCell)
            return false;
        wasteCargo = waste;

        Debug.Log($"Truck loaded with waste ID: {waste.ID}");

        return true;
    }
    public ActiveWasteInstance UnloadCargo()
    {
        if (!HasCargo)
        {
            Debug.LogWarning("Truck has no cargo to unload.");
            return null;
        }

        ActiveWasteInstance waste = wasteCargo;

        wasteCargo = null;
        Debug.Log($"Truck unloaded waste ID: {waste.ID}");
        return waste;
    }
}
