using UnityEngine;

public static class GameSaveSystem
{
    private const string LoreCompletedSceneKey = "Lore.CompletedScene";

    public static bool LoreCompleted => PlayerPrefs.HasKey(LoreCompletedSceneKey);

    public static void MarkLoreCompleted(int sceneIndex)
    {
        PlayerPrefs.SetInt(LoreCompletedSceneKey, sceneIndex);
        ProgressBackup.Save();
    }

    public static void ClearSaveData()
    {
        ProgressBackup.BeginReset();
        PlayerPrefs.DeleteKey(PlayerController.LessonKey);
        PlayerPrefs.DeleteKey(RunGuide.MenuKey);
        PlayerPrefs.DeleteKey(StoreProgress.Pixie);
        PlayerPrefs.DeleteKey(StoreProgress.Backpack);
        PlayerPrefs.DeleteKey(StoreProgress.AmuletSlot3);
        MarbleRewards.Clear();
        PlayerPrefs.DeleteKey(StoreProgress.Coins);
        PlayerPrefs.DeleteKey(StoreProgress.NewLockerItem);
        PlayerPrefs.DeleteKey(StoreProgress.Breeze);
        PlayerPrefs.DeleteKey(StoreProgress.Bouncy);
        PlayerPrefs.DeleteKey(StoreProgress.Bravy);
        PlayerPrefs.DeleteKey(StoreProgress.Volty);
        PlayerPrefs.DeleteKey(StoreProgress.Marinee);
        PlayerPrefs.DeleteKey(StoreProgress.Loki);
        PlayerPrefs.DeleteKey(StoreProgress.Goldy);
        PlayerPrefs.DeleteKey(StoreProgress.Candy);
        PlayerPrefs.DeleteKey(StoreProgress.Creator);
        PlayerPrefs.DeleteKey(StoreProgress.Sky);
        PlayerPrefs.DeleteKey(StoreProgress.Galaxy);
        PlayerPrefs.DeleteKey(StoreProgress.DoubleJump);
        PlayerPrefs.DeleteKey(StoreProgress.Magnet);
        PlayerPrefs.DeleteKey(StoreProgress.Aspirator);
        PlayerPrefs.DeleteKey(StoreProgress.PatrickTotem);
        PlayerPrefs.DeleteKey(StoreProgress.Cheese);
        PlayerPrefs.DeleteKey(StoreProgress.Cyclops);
        PlayerPrefs.DeleteKey(StoreProgress.Dash);
        PlayerPrefs.DeleteKey(StoreProgress.Shadow);
        PlayerPrefs.DeleteKey(StoreProgress.Hamburger);
        PlayerPrefs.DeleteKey(StoreProgress.MoneyBag);
        PlayerPrefs.DeleteKey(StoreProgress.SelectedCharacter);
        PlayerPrefs.DeleteKey(StoreProgress.AmuletSlot1);
        PlayerPrefs.DeleteKey(StoreProgress.AmuletSlot2);
        PlayerPrefs.DeleteKey(LoreCompletedSceneKey);
        WorldUnlockSystem.ClearUnlocks();
        LevelProgressSystem.ClearProgress();
        ProgressBackup.EndReset();
    }
}
