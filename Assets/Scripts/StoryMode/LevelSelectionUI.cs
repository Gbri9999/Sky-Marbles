using UnityEngine;
using TMPro;

public class LevelSelectionUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text worldTitle;
    [SerializeField] private LevelButton[] levelButtons;

    private WorldData selectedWorld;

    public void SetWorld(WorldData world)
    {
        if (!WorldUnlockSystem.IsUnlocked(world)) return;
        selectedWorld = world;

        worldTitle.text = world.worldName;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (i < world.levels.Length)
            {
                levelButtons[i].Setup(world, world.levels[i]);
            }
            else
            {
                levelButtons[i].Setup(world, null);
            }
        }
    }
}
