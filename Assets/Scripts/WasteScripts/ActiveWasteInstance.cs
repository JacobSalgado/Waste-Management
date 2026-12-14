using UnityEngine;

[System.Serializable]
public class ActiveWasteInstance
{
    private static int nextId = 1;
    public int ID { get; private set; }
    public WasteData wasteData;
    public float timeRemaining;

    public ActiveWasteInstance(WasteData data)
    {
        ID = nextId++;
        
        wasteData = data;
        timeRemaining = data.wasteLifetime;
    }

    public bool TimerCountdown(float deltaTime)
    {
        timeRemaining -= deltaTime;
        return timeRemaining <= 0;
    }
}
