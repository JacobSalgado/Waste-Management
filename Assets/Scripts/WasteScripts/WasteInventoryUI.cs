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
            
        }

        Debug.Log($"Selected waste ID: {waste.ID}");
    }

    public void LoadSelectedWaste()
    {
        if (selectedWaste == null || targetTruck == null)
            return;
        bool transferred = WasteManager.Instance.TransferWaste(selectedWaste.ID, targetTruck);
        if(transferred)
        {
            Debug.Log($"Waste ID {selectedWaste.ID} loaded onto truck.");
            selectedWaste = null;
        }
        else
        {
            Debug.LogWarning($"Failed to load waste ID {selectedWaste.ID} onto truck.");
        }
    }
}
