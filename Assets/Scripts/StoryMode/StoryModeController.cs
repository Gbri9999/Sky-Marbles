using UnityEngine;

public class StoryModeController : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField] private GameManager gameManager;

    [Header("Scene Transition")]
    [SerializeField] private SceneController sceneController;

    private WorldData selectedWorld;
    private LevelData selectedLevel;

    private void Awake()
    {
        selectedWorld = StoryModeSelection.selectedWorld;
        selectedLevel = StoryModeSelection.selectedLevel;

        if (selectedWorld == null || selectedLevel == null)
        {
            Debug.LogError("StoryMode: No se ha seleccionado un mundo o nivel.");
            return;
        }

        if (!LevelProgressSystem.CanEnter(selectedWorld, selectedLevel))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
            return;
        }

        if (gameManager == null)
        {
            Debug.LogError("StoryMode: No hay un GameManager asignado.");
            return;
        }

        gameManager.ConfigureStoryMode(selectedWorld, selectedLevel);

        Debug.Log("Configuración de Story Mode completada.");
    }

    public void NextLevel()
    {
        if (selectedWorld == null || selectedLevel == null)
            return;

        int currentIndex = System.Array.IndexOf(
            selectedWorld.levels,
            selectedLevel
        );

        if (currentIndex == -1)
        {
            Debug.LogError("No se encontró el nivel actual dentro del mundo.");
            return;
        }

        if (!LevelProgressSystem.IsCompleted(selectedLevel)) return;

        int nextIndex = currentIndex + 1;

        if (nextIndex >= selectedWorld.levels.Length || selectedWorld.levels[nextIndex] == null)
        {
            sceneController.ChangeScene("Home");
            return;
        }

        StoryModeSelection.selectedLevel = selectedWorld.levels[nextIndex];

        sceneController.ChangeScene("StoryMode");
    }
}