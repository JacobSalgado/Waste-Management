using UnityEngine;

[System.Serializable]
public enum WasteType
{
    Organic,
    Recyclable,
    Hazardous,
    Electronic,
    Bulky,
    Other
}

[CreateAssetMenu(fileName = "New Waste", menuName = "Scriptable Objects/Waste Template")]
public class WasteData : ScriptableObject
{

    public string wasteID;
    public string wasteName;
    public Sprite wasteIcon;
    public WasteType wasteType;
    public float wasteLifetime;
    [TextArea] public string fact;

}


