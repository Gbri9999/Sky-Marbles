using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelButton : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text levelName;

    [Header("Scene")]
    [SerializeField] private SceneController sceneController;

    private WorldData selectedWorld;
    private LevelData selectedLevel;

    private Color unlockedColor = new Color(16f / 255f, 32f / 255f, 57f / 255f, 1f);

    public void Setup(WorldData world, LevelData level)
    {
        selectedWorld = world;
        selectedLevel = level;

        if (level == null)
        {
            button.interactable = false;
            button.image.color = Color.gray;
            levelName.text = "???";
            return;
        }

        bool unlocked = LevelProgressSystem.IsUnlocked(level);

        button.interactable = true;
        button.image.color = unlocked ? unlockedColor : Color.gray;
        levelName.text = unlocked ? level.levelName : "BLOCKED";
    }

    public void SelectLevel()
    {
        if (selectedWorld == null || selectedLevel == null) return;

        if (!LevelProgressSystem.IsUnlocked(selectedLevel)) return;

        StoryModeSelection.selectedWorld = selectedWorld;
        StoryModeSelection.selectedLevel = selectedLevel;

        sceneController.ChangeScene("StoryMode");
    }
}
