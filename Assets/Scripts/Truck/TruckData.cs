using UnityEngine;

[CreateAssetMenu(fileName = "TruckData", menuName = "Waste/TruckData")]
public class TruckData : ScriptableObject
{
    public string displayName;
    public float moveSpeed = 20f;   // world units per second
    public float turnSpeed = 540f;
    public int cost;
    public Sprite icon;
    public Truck prefab;
}
