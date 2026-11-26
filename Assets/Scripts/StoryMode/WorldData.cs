
using UnityEngine;

[CreateAssetMenu(fileName = "New World", menuName = "SkyMarble/World Data")]
public class WorldData : ScriptableObject
{
    [Header("Identification")]
    public int worldNumber;

    [TextArea(2, 4)]
    public string worldName;

    [TextArea(3, 6)]
    public string description;

    [Header("Visuals")]
    public Sprite previewImage;

    [Header("World Assets")]
    public Sprite wall1Sprite;
    public Sprite wall2Sprite;
    public Sprite floorSprite;
    public Sprite platformSprite;

    [Header("Progression")]
    public WorldData previousWorld;

    [Header("Levels")]
    public LevelData[] levels = new LevelData[5];

    [Header("Events")]
    public EventData[] availableEvents;

    [Header("Enemies")]
    public EnemiesData[] availableEnemies;

    public int Price
    {
        get
        {
            if (worldNumber <= 1) return 0;

            return 10 * (1 << (worldNumber - 1));
        }
    }
}
