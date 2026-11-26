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
        levelName.enableAutoSizing = true;
        levelName.fontSizeMin = 12f;
        levelName.fontSizeMax = 24f;
        selectedWorld = world;
        selectedLevel = level;

        if (level == null)
        {
            button.interactable = false;
            StoryCardVisuals.Apply(button, levelName, StoryCardVisuals.Muted);
            levelName.text = "<size=70%>COMING SOON</size>";
            return;
        }

        bool unlocked = LevelProgressSystem.CanEnter(world, level);

        button.interactable = unlocked;
        bool completed = LevelProgressSystem.IsCompleted(level);
        Color accent = completed ? StoryCardVisuals.Gold : unlocked ? StoryCardVisuals.Cyan : StoryCardVisuals.Muted;
        StoryCardVisuals.Apply(button, levelName, accent);
        string state = completed ? "COMPLETED" : unlocked ? "PLAY" : "LOCKED";
        string tint = ColorUtility.ToHtmlStringRGB(accent);
        levelName.text = $"<size=65%>LEVEL</size>\n{level.levelName}\n<size=55%><color=#{tint}>{state}</color></size>";

    }

    public void SelectLevel()
    {
        if (selectedWorld == null || selectedLevel == null) return;

        if (!LevelProgressSystem.CanEnter(selectedWorld, selectedLevel)) return;

        StoryModeSelection.selectedWorld = selectedWorld;
        StoryModeSelection.selectedLevel = selectedLevel;

        sceneController.ChangeScene("StoryMode");
    }
}
