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
        ) == 1;
    }

    public static bool TryUnlock(WorldData world)
    {
        if (world == null) return false;

        if (IsUnlocked(world)) return true;

        int balance = PlayerPrefs.GetInt(StoreProgress.Coins, 0);

        if (balance < world.Price)
            return false;

        PlayerPrefs.SetInt(StoreProgress.Coins, balance - world.Price);

        PlayerPrefs.SetInt(
            WorldUnlockedPrefix + world.worldNumber, 1
        );

        PlayerPrefs.Save();

        return true;
    }

    public static void ClearUnlocks()
    {
        for (int i = 2; i <= 10; i++)
        {
            PlayerPrefs.DeleteKey(WorldUnlockedPrefix + i);
        }

        PlayerPrefs.Save();
    }
}
