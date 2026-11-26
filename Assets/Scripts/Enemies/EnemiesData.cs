using UnityEngine;

[CreateAssetMenu(fileName = "New Enemy", menuName = "SkyMarble/Enemies Data")]

public class EnemiesData : ScriptableObject
{
    [Header("Identification")]
    public string enemyID;
    public GameObject enemyPrefab;

    [Header("Properties")]
    public int spawnWeight;
    public int minDifficulty;
    public int maxSimultaneous;
    public float minSpawnDistance;
    public float maxSpawnDistance;
}
