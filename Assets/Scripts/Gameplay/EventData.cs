using UnityEngine;

[CreateAssetMenu(fileName = "New Event", menuName = "SkyMarble/Event Data")]
public class EventData: ScriptableObject
{
    [Header("Identification")]
    public string eventID;
    public string eventName;

    [TextArea(2, 4)]
    public string description;

    [Header("Event Resources")]
    public GameObject eventPrefab;
}
