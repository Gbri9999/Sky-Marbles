
using UnityEngine;

public static class LevelProgressSystem
{
    private const string CompletedLevelPrefix = "Level.Completed.";

    public static bool IsUnlocked(LevelData level)
    {
        if (level == null) return false;

        if (level.levelNumber <= 1) return true;

        return PlayerPrefs.GetInt(
            CompletedLevelPrefix + (level.levelNumber - 1), 0
        ) == 1;
    }

    public static void MarkCompleted(LevelData level)
    {
        if (level == null) return;

        PlayerPrefs.SetInt(
            CompletedLevelPrefix + level.levelNumber, 1
        );

        PlayerPrefs.Save();
    }

    public static void ClearProgress()
    {
        for (int i = 1; i <= 50; i++)
        {
            PlayerPrefs.DeleteKey(CompletedLevelPrefix + i);
        }

        PlayerPrefs.Save();
    }
}
