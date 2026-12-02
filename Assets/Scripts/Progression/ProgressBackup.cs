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
        StoreProgress.Loki, StoreProgress.Goldy, StoreProgress.Candy, StoreProgress.Creator, StoreProgress.Sky,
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
        for (int i = 0; i < CreatorDiscovery.Ids.Length; i++) yield return CreatorDiscovery.Key(i);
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
            Directory.CreateDirectory(Application.persistentDataPath);
            string temp = BackupPath + ".tmp";
            File.WriteAllText(temp, Capture());
            if (File.Exists(BackupPath)) File.Replace(temp, BackupPath, null);
            else File.Move(temp, BackupPath);
        }
        catch (Exception e) { Debug.LogWarning("Could not write progress backup: " + e.Message); }
    }

    // Capture the same allowlisted progress as the local backup for future cloud sync.
    // Credentials and the separate leaderboard identity are deliberately excluded.
    public static string Capture()
    {
        var snapshot = new Snapshot { version = Version };
        foreach (string key in ProgressIntKeys())
            if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 0, value = PlayerPrefs.GetInt(key).ToString(System.Globalization.CultureInfo.InvariantCulture) });
        foreach (string key in StringKeys)
            if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 1, value = PlayerPrefs.GetString(key) });
        foreach (string key in FloatKeys)
            if (PlayerPrefs.HasKey(key)) snapshot.entries.Add(new Entry { key = key, kind = 2, value = PlayerPrefs.GetFloat(key).ToString("R", System.Globalization.CultureInfo.InvariantCulture) });
        return JsonUtility.ToJson(snapshot);
    }

    public static bool Validate(string json)
    {
        try
        {
            var snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot == null || snapshot.version != Version || snapshot.entries == null || snapshot.entries.Count > 256) return false;
            var ints = new HashSet<string>(ProgressIntKeys());
            var strings = new HashSet<string>(StringKeys);
            var floats = new HashSet<string>(FloatKeys);
            var seen = new HashSet<string>();
            foreach (var entry in snapshot.entries)
            {
                if (entry == null || entry.key == null || !seen.Add(entry.key)) return false;
                if (entry.kind == 0 && ints.Contains(entry.key) && int.TryParse(entry.value, out int n) && n >= 0) continue;
                if (entry.kind == 1 && strings.Contains(entry.key) && entry.value != null && entry.value.Length <= 256) continue;
                if (entry.kind == 2 && floats.Contains(entry.key) && float.TryParse(entry.value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) && !float.IsNaN(f) && !float.IsInfinity(f) && f >= 0 && f <= 1) continue;
                return false;
            }
            return true;
        }
        catch { return false; }
    }

    public static string Canonical(string json)
    {
        if (!Validate(json)) throw new ArgumentException("Invalid progress snapshot");
        var snapshot = JsonUtility.FromJson<Snapshot>(json);
        snapshot.entries.Sort((a,b) => string.CompareOrdinal(a.key,b.key));
        return JsonUtility.ToJson(snapshot);
    }

    // Monotonic merge: union unlocks/completions, max currency and records.
    // Existing device preferences/equipment win; missing preferences come from cloud.
    public static string Merge(string device, string cloud)
    {
        if (!Validate(device) || !Validate(cloud)) throw new ArgumentException("Invalid save snapshot");
        var merged = new Dictionary<string, Entry>();
        foreach (var entry in JsonUtility.FromJson<Snapshot>(cloud).entries) merged.Add(entry.key, entry);
        foreach (var entry in JsonUtility.FromJson<Snapshot>(device).entries)
        {
            if (entry.kind == 0 && !entry.key.StartsWith("Settings.") && merged.TryGetValue(entry.key, out var previous))
                merged[entry.key] = new Entry {key=entry.key,kind=0,value=Math.Max(int.Parse(entry.value),int.Parse(previous.value)).ToString(System.Globalization.CultureInfo.InvariantCulture)};
            else if (entry.kind != 1 || !string.IsNullOrEmpty(entry.value) || !merged.ContainsKey(entry.key)) merged[entry.key] = entry;
        }
        var result = new Snapshot {version=Version,entries=new List<Entry>(merged.Values)};
        return Canonical(JsonUtility.ToJson(result));
    }

    public static string Summary(string json)
    {
        if (!Validate(json)) return "SAVE UNAVAILABLE";
        int coins = 0, levels = 0, best = 0, items = 0;
        foreach (var e in JsonUtility.FromJson<Snapshot>(json).entries)
        {
            if (e.key == StoreProgress.Coins) int.TryParse(e.value, out coins);
            if (e.key == PitLeaderboardData.BestKey) int.TryParse(e.value, out best);
            if (e.key.StartsWith("Level.Completed.") && e.value == "1") levels++;
            if (e.kind == 0 && e.key.StartsWith("Store.") && e.value == "1") items++;
        }
        return coins + " COINS  /  " + levels + " LEVELS\n" + items + " ITEMS  /  " + best + " BEST METERS";
    }

    // Durable recovery records survive selection of a different save and data resets.
    public static void Archive(string json)
    {
        if (!Validate(json)) throw new ArgumentException("Invalid recovery snapshot");
        // Bound storage on WebGL, where PlayerPrefs has a small storage quota.
        int next = PlayerPrefs.GetInt("Accounts.Recovery.Next", 0);
        int slot = ((next % 8) + 8) % 8;
        PlayerPrefs.SetString("Accounts.Recovery." + slot, json);
        PlayerPrefs.SetInt("Accounts.Recovery.Next", (slot + 1) % 8);
        PlayerPrefs.Save();
    }

    public static void ApplyCloud(string json)
    {
        if (!Validate(json)) throw new ArgumentException("Invalid cloud snapshot");
        string old = Capture();
        Archive(old); // Failure to preserve the previous save aborts the replacement.
        try { ReplaceEntries(json); Save(); }
        catch { ReplaceEntries(old); Save(); throw; }
    }

    private static void ReplaceEntries(string json)
    {
        foreach (string key in ProgressIntKeys()) PlayerPrefs.DeleteKey(key);
        foreach (string key in StringKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in FloatKeys) PlayerPrefs.DeleteKey(key);
        foreach (var entry in JsonUtility.FromJson<Snapshot>(json).entries)
        {
            if (entry.kind == 0) PlayerPrefs.SetInt(entry.key, int.Parse(entry.value, System.Globalization.CultureInfo.InvariantCulture));
            else if (entry.kind == 1) PlayerPrefs.SetString(entry.key, entry.value);
            else PlayerPrefs.SetFloat(entry.key, float.Parse(entry.value, System.Globalization.CultureInfo.InvariantCulture));
        }
        PlayerPrefs.Save();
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
