using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// A recovery copy outside the installed game files. PlayerPrefs remains the live save.
public static class ProgressBackup
{
    private const string Marker = "ProgressBackup.Initialized";
    private const int Version = 1;
    private static bool resetting;

    [Serializable] private class Entry { public string key; public string value; public int kind; }
    [Serializable] private class Snapshot { public int version; public List<Entry> entries = new List<Entry>(); }

    private static readonly string[] IntKeys = {
        PlayerController.LessonKey, RunGuide.MenuKey, StoreProgress.NewLockerItem, StoreProgress.Coins, StoreProgress.Pixie, StoreProgress.Backpack, StoreProgress.Breeze,
        StoreProgress.Bouncy, StoreProgress.Bravy, StoreProgress.Volty, StoreProgress.Marinee,
        StoreProgress.Loki, StoreProgress.Goldy, StoreProgress.Candy, StoreProgress.Sky,
        StoreProgress.Galaxy, StoreProgress.DoubleJump, StoreProgress.Magnet, StoreProgress.Aspirator,
        StoreProgress.PatrickTotem, StoreProgress.Cheese, StoreProgress.Cyclops, StoreProgress.Dash,
        StoreProgress.Shadow, StoreProgress.Hamburger, StoreProgress.MoneyBag, "Lore.CompletedScene",
        PitLeaderboardData.BestKey, "Settings.Achievements", "Settings.Milestones"
    };
    private static readonly string[] StringKeys = {
        StoreProgress.SelectedCharacter, StoreProgress.AmuletSlot1, StoreProgress.AmuletSlot2,
        StoreProgress.AmuletSlot3, MarbleRewards.Selection
    };
    private static readonly string[] FloatKeys = { "Settings.MasterVolume", "Settings.SoundEffectsVolume" };
    private static string BackupPath => Path.Combine(Application.persistentDataPath, "progress-backup.json");

    private static IEnumerable<string> ProgressIntKeys()
    {
        foreach (string key in IntKeys) yield return key;
        foreach (string marble in MarbleRewards.Marbles) yield return "Achievement." + marble;
        for (int i = 2; i <= 10; i++) yield return "World.Unlocked." + i;
        for (int i = 1; i <= 50; i++) yield return "Level.Completed." + i;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    private static void Initialize()
    {
        if (!PlayerPrefs.HasKey(Marker))
        {
            // Existing saves take precedence over a recovery copy from an older installation.
            bool existing = false;
            foreach (string key in ProgressIntKeys()) existing |= PlayerPrefs.HasKey(key);
            foreach (string key in StringKeys) existing |= PlayerPrefs.HasKey(key);
            foreach (string key in FloatKeys) existing |= PlayerPrefs.HasKey(key);
            if (!existing) Restore();
        }
        Save();
    }

    public static void Save()
    {
        PlayerPrefs.Save();
        if (resetting) return;
        PlayerPrefs.SetInt(Marker, Version);
        PlayerPrefs.Save();
        try
        {
            var snapshot = new Snapshot { version = Version };
            foreach (string key in ProgressIntKeys())
                if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 0, value = PlayerPrefs.GetInt(key).ToString(System.Globalization.CultureInfo.InvariantCulture) });
            foreach (string key in StringKeys)
                if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 1, value = PlayerPrefs.GetString(key) });
            foreach (string key in FloatKeys)
                if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 2, value = PlayerPrefs.GetFloat(key).ToString("R", System.Globalization.CultureInfo.InvariantCulture) });
            Directory.CreateDirectory(Application.persistentDataPath);
            string temp = BackupPath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(snapshot));
            if (File.Exists(BackupPath)) File.Replace(temp, BackupPath, null);
            else File.Move(temp, BackupPath);
        }
        catch (Exception e) { Debug.LogWarning("Could not write progress backup: " + e.Message); }
    }

    private static void Restore()
    {
        try
        {
            if (!File.Exists(BackupPath)) return;
            Snapshot snapshot = JsonUtility.FromJson<Snapshot>(File.ReadAllText(BackupPath));
            if (snapshot == null || snapshot.version != Version || snapshot.entries == null) return;
            var ints = new HashSet<string>(ProgressIntKeys());
            var strings = new HashSet<string>(StringKeys);
            var floats = new HashSet<string>(FloatKeys);
            foreach (Entry entry in snapshot.entries)
            {
                if (entry == null || entry.key == null) continue;
                if (entry.kind == 0 && ints.Contains(entry.key) && int.TryParse(entry.value, out int number)) PlayerPrefs.SetInt(entry.key, number);
                else if (entry.kind == 1 && strings.Contains(entry.key)) PlayerPrefs.SetString(entry.key, entry.value ?? "");
                else if (entry.kind == 2 && floats.Contains(entry.key) && float.TryParse(entry.value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float numberFloat)) PlayerPrefs.SetFloat(entry.key, numberFloat);
            }
            PlayerPrefs.Save();
        }
        catch (Exception e) { Debug.LogWarning("Could not restore progress backup: " + e.Message); }
    }

    public static void BeginReset() { resetting = true; }
    public static void EndReset() { resetting = false; Save(); }
}
