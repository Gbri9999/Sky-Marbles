using UnityEngine;

[CreateAssetMenu(fileName = "New Level", menuName = "SkyMarble/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Identification")]
    public int levelNumber;
    public string levelName;

    [Header("Difficulty")]
    [Min(0)]
    public int difficulty = 0;

    [Header("Event Frequency")]
    [Min(0.1f)]
    public float eventFrequencyMultiplier = 1f;

    [Header("Level Duration")]
    [Min(1f)]
    public float targetHeight = 100f;
}
