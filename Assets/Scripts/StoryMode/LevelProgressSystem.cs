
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

    public static bool IsCompleted(LevelData level) => level != null &&
        PlayerPrefs.GetInt(CompletedLevelPrefix + level.levelNumber, 0) == 1;

    public static bool CanEnter(WorldData world, LevelData level)
    {
        if (!WorldUnlockSystem.IsUnlocked(world) || world.levels == null || level == null) return false;
        int index = System.Array.IndexOf(world.levels, level);
        if (index < 0) return false;
        for (int i = 0; i < index; i++)
            if (!IsCompleted(world.levels[i])) return false;
        return true;
    }

    public static void MarkCompleted(LevelData level)
    {
        if (level == null) return;

        PlayerPrefs.SetInt(
            CompletedLevelPrefix + level.levelNumber, 1
        );

        ProgressBackup.Save();
    }

    public static void ClearProgress()
    {
        for (int i = 1; i <= 50; i++)
        {
            PlayerPrefs.DeleteKey(CompletedLevelPrefix + i);
        }

        ProgressBackup.Save();
    }
}
