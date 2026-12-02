using UnityEngine;

// Each creator is tracked separately so repeated encounters never increase the count.
public static class CreatorDiscovery
{
    public const string AchievementId = "Creators";
    public const string Title = "OH THEY'RE FAMOUS BROO!!!";
    public static readonly string[] Ids = { "Combii", "Toast", "Isbh", "Lastafaidor", "Sammy" };
    public static string Key(int index) => "Creators.Seen." + Ids[index];
    public static bool HasSeen(int index) => index >= 0 && index < Ids.Length && PlayerPrefs.GetInt(Key(index), 0) == 1;
    public static int Count
    {
        get { int count=0; for (int i=0;i<Ids.Length;i++) if (HasSeen(i)) count++; return count; }
    }
    public static bool Complete => Count == Ids.Length;
    public static void MarkSeen(int index)
    {
        if (SandboxSession.Active || index < 0 || index >= Ids.Length || HasSeen(index)) return;
        PlayerPrefs.SetInt(Key(index), 1);
        ProgressBackup.Save();
        if (PlayerPrefs.GetInt("Settings.Achievements",1) == 1)
            RewardOverlay.Notify(Complete ? AchievementId : "CreatorSeen|" + index + "|" + Count);
    }
    public static void Clear()
    {
        for (int i=0;i<Ids.Length;i++) PlayerPrefs.DeleteKey(Key(i));
    }
}
