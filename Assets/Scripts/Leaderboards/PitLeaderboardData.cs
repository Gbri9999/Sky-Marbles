using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Text.RegularExpressions;
using UnityEngine;

[Serializable] public class PitScore { public string username; public string marble; public int meters; }
[Serializable] public class PitScoreList { public PitScore[] scores; }
[Serializable] public class PitProfile { public string username; public string email; public string token; }
[Serializable] public class PitSubmission { public string runId; public string marble; public int meters; }

public static class PitLeaderboardData
{
    private const string ProfileKey = "Pit.Profile";
    private const string PendingKey = "Pit.Pending";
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
        marble == "Candy" || marble == "Sky" || marble == "Galaxy";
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
    public static void SaveRecord(int meters, string marble)
    {
        if (meters <= PlayerPrefs.GetInt(BestKey, 0)) return;
        PlayerPrefs.SetInt(BestKey, meters);
        PlayerPrefs.SetString(PendingKey, JsonUtility.ToJson(new PitSubmission { runId = Guid.NewGuid().ToString("N"), meters = meters, marble = marble }));
        ProgressBackup.Save();
    }
    public static void ClearPending(string runId)
    {
        if (Pending.runId == runId) { PlayerPrefs.DeleteKey(PendingKey); ProgressBackup.Save(); }
    }
}
