using UnityEngine;

public static class WorldUnlockSystem
{
    private const string WorldUnlockedPrefix = "World.Unlocked.";

    public static bool IsUnlocked(WorldData world)
    {
        if (world == null) return false;

        if (world.worldNumber == 1) return true;

        return PlayerPrefs.GetInt(
            WorldUnlockedPrefix + world.worldNumber, 0
        ) == 1 && CanPurchase(world);
    }

    public static bool CanPurchase(WorldData world)
    {
        return world != null && (world.worldNumber == 1 ||
            (world.previousWorld != null && IsUnlocked(world.previousWorld) && IsCompleted(world.previousWorld)));
    }

    public static bool IsCompleted(WorldData world)
    {
        if (world == null || world.levels == null || world.levels.Length == 0) return false;
        foreach (LevelData level in world.levels)
            if (level == null || !LevelProgressSystem.IsCompleted(level)) return false;
        return true;
    }

    public static bool TryUnlock(WorldData world)
    {
        if (world == null) return false;

        if (IsUnlocked(world)) return true;

        if (!CanPurchase(world)) return false;

        int balance = PlayerPrefs.GetInt(StoreProgress.Coins, 0);

        if (balance < world.Price)
            return false;

        PlayerPrefs.SetInt(StoreProgress.Coins, balance - world.Price);

        PlayerPrefs.SetInt(
            WorldUnlockedPrefix + world.worldNumber, 1
        );

        ProgressBackup.Save();

        return true;
    }

    public static void ClearUnlocks()
    {
        for (int i = 2; i <= 10; i++)
        {
            PlayerPrefs.DeleteKey(WorldUnlockedPrefix + i);
        }

        ProgressBackup.Save();
    }
}
