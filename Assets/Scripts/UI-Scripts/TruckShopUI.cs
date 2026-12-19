using UnityEngine;
using System.Collections.Generic;

public class TruckShopUI : MonoBehaviour
{
    [SerializeField] private List<TruckData> availableTrucks = new List<TruckData>();
    [SerializeField] private GameObject shopPanel;

    public void OpenShop()
    {
        shopPanel.SetActive(true);
    }

    public void CloseShop()
    {
        shopPanel.SetActive(false);
    }
    public void PurchaseTruck(int truckIndex)
    {
        if (truckIndex < 0 || truckIndex >= availableTrucks.Count)
        {
            Debug.LogWarning("Invalid truck selection.");
            return;
        }

        TruckData truck = availableTrucks[truckIndex];

        if (truck == null)
        {
            Debug.LogWarning("Truck data is missing.");
            return;
        }

        bool purchased = TruckFleetManager.Instance.TryPurchaseTruck(
            truck,
            truck.cost
        );

        if (purchased)
        {
            Debug.Log($"Successfully purchased {truck.name}!");
        }
    }
}