using System.Collections.Generic;
using UnityEngine;

public class WasteInventoryUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private WasteItemUI wasteItemPrefab;

    [Header("Truck Reference")]
    [SerializeField] private Truck targetTruck;

    private List<WasteItemUI> spawnedItems = new();

    private ActiveWasteInstance selectedWaste;

    private void Start()
    {
        if(WasteManager.Instance != null)
        {
            WasteManager.Instance.OnWasteListChanged += RefreshInventory;
            RefreshInventory();
        }
    }
    private void OnDestroy()
    {
        if(WasteManager.Instance != null)
        {
            WasteManager.Instance.OnWasteListChanged -= RefreshInventory;
        }
    }
    public void RefreshInventory()
    {
        foreach (WasteItemUI item in spawnedItems)
        {
            Destroy(item.gameObject);
        }

        spawnedItems.Clear();

        foreach (ActiveWasteInstance waste in WasteManager.Instance.wasteList)
        {
            WasteItemUI item = Instantiate(wasteItemPrefab, contentParent);

            item.Setup(waste, SelectWaste);

            spawnedItems.Add(item);
        }
    }

    private void SelectWaste(ActiveWasteInstance waste)
    {
        selectedWaste = waste;

        foreach (WasteItemUI item in spawnedItems)
        {
            item.SetSelected(item.WasteInstance == selectedWaste);
        }

        Debug.Log($"Selected waste ID: {waste.ID}");
    }

    public void LoadSelectedWaste()
    {
        Debug.Log("Attempting to load selected waste onto truck...");
        if (selectedWaste == null)
        {
            Debug.LogWarning("No waste selected!");
            return;
        }

        bool transferred = TruckFleetManager.Instance.TryLoadWast(selectedWaste.ID);

        if (transferred)
        {
            Debug.Log($"Successfully loaded waste ID: {selectedWaste.ID}");
            selectedWaste = null;
        }
    }
}
