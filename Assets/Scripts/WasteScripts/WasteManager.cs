using UnityEngine;
using System;
using System.Collections.Generic;

public class WasteManager : MonoBehaviour
{
    public static WasteManager Instance { get; private set; }

    public event Action OnWasteListChanged;

    [SerializeField] private List<WasteData> possibleWasteTypes = new List<WasteData>();
    public List<ActiveWasteInstance> wasteList = new List<ActiveWasteInstance>();

    [SerializeField] private float baseSpawnInterval = 60f;
    [SerializeField] private float intervalReduction = 10f;
    private float currentSpawnInterval;

    [SerializeField] private float spawnIntervalRemaining;

    private bool wasShiftActive = false;

    public void Start()
    {
        OnWasteListChanged?.Invoke();
    }
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if(GameManager.Instance.IsShiftActive && !wasShiftActive)
        {
            SpawnWaste();
            SpawnWaste();
            CalculateSpawnInterval();
        }
        
        wasShiftActive = GameManager.Instance.IsShiftActive;

        for (int i = wasteList.Count - 1; i >= 0; i--)
        {
            if (wasteList[i].TimerCountdown(Time.deltaTime))
            {
                HandleExpiredWaste(i);
            }
        }

        if(GameManager.Instance.IsShiftActive)
        {
            spawnIntervalRemaining -= Time.deltaTime;

            if (spawnIntervalRemaining <= 0f)
            {
                SpawnWaste();
                SpawnWaste();
                CalculateSpawnInterval();
            }
        }
    }

    public void AddWasteObjectToList(WasteData wasteData)
    {
        wasteList.Add(new ActiveWasteInstance(wasteData));

        OnWasteListChanged?.Invoke();
    }

    public bool TransferWaste(int wasteId, Truck truck)
    {
        if(truck == null || truck.HasCargo)
        {
            Debug.LogWarning("Truck reference is null or full. Cannot transfer waste.");
            return false;
        }

        ActiveWasteInstance wasteToTransfer = wasteList.Find(waste => waste.ID == wasteId);

        if (wasteToTransfer == null)
        {
            Debug.LogWarning($"Waste with ID {wasteId} not found in the inventory.");
            return false;
        }

        if(!truck.TryLoadCargo(wasteToTransfer))
        {
            Debug.LogWarning("Truck could not load the waste. It might be full or not ready.");
            return false;
        }
        
        wasteList.Remove(wasteToTransfer);

        OnWasteListChanged?.Invoke();

        Debug.Log($"Waste with ID {wasteId} transferred to truck.");
        return true;
    }

    private void HandleExpiredWaste(int index)
    {
        ActiveWasteInstance expiredWaste = wasteList[index];
    
        wasteList.RemoveAt(index);
        OnWasteListChanged?.Invoke();
        GameManager.Instance.DecreaseScore(60);
    }

    public void CalculateSpawnInterval()
    {
        int currentShift = GameManager.Instance.currentShift;
        currentSpawnInterval = Mathf.Max(10f, baseSpawnInterval - ((currentShift - 1) * intervalReduction));
        spawnIntervalRemaining = currentSpawnInterval;
    }
    private void SpawnWaste()
    {
        WasteData randomWaste = possibleWasteTypes[UnityEngine.Random.Range(0, possibleWasteTypes.Count)];
        AddWasteObjectToList(randomWaste);
    }
}
