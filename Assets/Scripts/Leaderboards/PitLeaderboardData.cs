using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text.RegularExpressions;
using UnityEngine;

[Serializable] public class PitScore { public string username; public string marble; public int meters; }
[Serializable] public class PitPublicProfile { public string username; public int meters; public int rank; public int achievements; public int achievementTotal; public string[] charms; }
[Serializable] public class PitScoreList { public PitScore[] scores; }
[Serializable] public class PitProfile { public string username; public string email; public string token; }
[Serializable] public class PitSubmission { public string runId; public string marble; public int meters; public bool charmsRecorded; public string[] charms; }

public static class PitLeaderboardData
{
    private const string ProfileKey = "Pit.Profile";
    private const string PendingKey = "Pit.Pending";
    private const string BestRunKey = "Pit.BestRun";
    public const string BestKey = "Pit.BestMeters";
    public static PitProfile Profile => JsonUtility.FromJson<PitProfile>(PlayerPrefs.GetString(ProfileKey, "{}"));
    public static bool ValidName(string value) => !string.IsNullOrEmpty(value) && value.Length <= 14 &&
        Regex.IsMatch(value, @"^[\p{L}\p{Nd}]+$") && Regex.IsMatch(value, @"\p{L}");
    public static bool ValidEmail(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 254) return false;
        try { return new MailAddress(value).Address == value && value.Contains("."); }
        catch { return false; }
    }
    public static void SaveProfile(PitProfile profile) { PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(profile)); ProgressBackup.Save(); }
    public static PitSubmission Pending => JsonUtility.FromJson<PitSubmission>(PlayerPrefs.GetString(PendingKey, "{}"));
    public static string SelectedMarble()
    {
        string selected = StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey);
        if (!StoreProgress.IsMarble(selected) || !StoreProgress.IsOwned(selected)) return "Bluey";
        return selected.StartsWith("Store.") ? selected.Substring(6) : selected;
    }
    public static bool ValidMarble(string marble) => marble == "Bluey" || marble == "Breeze" ||
        marble == "Bouncy" || marble == "Bravy" || marble == "Volty" || marble == "Marinee" || marble == "Loki" || marble == "Goldy" ||
        marble == "Candy" || marble == "Sky" || marble == "Galaxy" || marble == "Creator";
    public static PitSubmission RepairPendingMarble(PitSubmission pending)
    {
        if (pending != null && !string.IsNullOrEmpty(pending.runId) && !ValidMarble(pending.marble))
        {
            pending.marble = SelectedMarble();
            PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(pending));
            ProgressBackup.Save();
        }
        return pending;
    }
    public static string[] CaptureRunCharms()
    {
        var result = new string[3];
        var valid = new HashSet<string> { StoreProgress.DoubleJump, StoreProgress.Magnet, StoreProgress.Aspirator,
            StoreProgress.PatrickTotem, StoreProgress.Cheese, StoreProgress.Cyclops, StoreProgress.Dash,
            StoreProgress.Shadow, StoreProgress.Hamburger, StoreProgress.MoneyBag, StoreProgress.Pixie };
        var seen = new HashSet<string>();
        for (int i = 0; i < result.Length; i++)
        {
            string id = StoreProgress.Equipment(StoreProgress.SlotKeys[i]);
            result[i] = (i != 2 || StoreProgress.IsOwned(StoreProgress.Backpack)) && valid.Contains(id) && StoreProgress.IsOwned(id) && seen.Add(id) ? id : "";
        }
        return result;
    }
    public static void SaveRecord(int meters, string marble, string[] charms)
    {
        if (meters <= PlayerPrefs.GetInt(BestKey, 0)) return;
        PlayerPrefs.SetInt(BestKey, meters);
        var record = new PitSubmission { runId = Guid.NewGuid().ToString("N"), meters = meters, marble = marble,
            charmsRecorded = charms != null && charms.Length == 3, charms = charms };
        string json = JsonUtility.ToJson(record);
        PlayerPrefs.SetString(PendingKey, json);
        PlayerPrefs.SetString(BestRunKey, json);
        ProgressBackup.Save();
    }
    // Re-submit the existing best after connecting an account, including legacy players
    // whose previous submission was already acknowledged by the leaderboard.
    public static void QueueBestForAccount()
    {
        if (!string.IsNullOrEmpty(Pending.runId)) return;
        int best = PlayerPrefs.GetInt(BestKey, 0);
        if (best <= 0) return;
        PitSubmission record = null;
        try { record = JsonUtility.FromJson<PitSubmission>(PlayerPrefs.GetString(BestRunKey, "{}")); } catch { }
        if (record == null || record.meters != best || !ValidMarble(record.marble))
            record = new PitSubmission { meters = best, marble = SelectedMarble() };
        record.runId = Guid.NewGuid().ToString("N");
        PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(record));
        ProgressBackup.Save();
    }
    public static void ClearPending(string runId)
    {
        if (Pending.runId == runId) { PlayerPrefs.DeleteKey(PendingKey); ProgressBackup.Save(); }
    }
}
