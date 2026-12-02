using UnityEngine;

public static class MarbleRewards
{
    public static readonly string[] Marbles = { "Bluey","Breeze","Bouncy","Bravy","Volty","Marinee","Loki","Goldy","Candy","Sky","Galaxy" };
    public static readonly string[] Titles = { "Blue victory","Green Lantern","Boing boing","Brave soul","Hundred-yard Dash","Under the Sea","Lier Lier","Shine Birght","Kit Kat","Enel","Interstelar" };
    public static readonly string[] Descriptions = {
        "Reach more than 200 meters using Bluey.", "Reach a local high score with Breeze.",
        "Reach 1500 meters using Bouncy.", "Reach 2000 meters using Bravy.",
        "Reach a High Score using Volty.", "Jump over 5 puffer fish in a row.",
        "Reach a High Score using Loki.", "Get 200 coins in one run using Goldy.",
        "Reach top 3 at the global Leaderboard using Candy.", "Die with lasers using Sky.",
        "Reach 5000 meters using Galaxy." };
    public static int AchievementTotal => Marbles.Length + 1;
    public static int AchievementCount
    {
        get { int count=CreatorDiscovery.Complete ? 1 : 0; foreach (string marble in Marbles) if (Has(marble)) count++; return count; }
    }
    public const string Selection = "LoadingScreen.Marble";
    public static bool Has(string marble) => PlayerPrefs.GetInt("Achievement." + marble) == 1;
    public static string Selected {
        get { string id = PlayerPrefs.GetString(Selection); return System.Array.IndexOf(Marbles,id) >= 0 && Has(id) ? id : ""; }
    }
    public static void Unlock(string marble)
    {
        if (SandboxSession.Active || Has(marble)) return;
        PlayerPrefs.SetInt("Achievement." + marble, 1);
        ProgressBackup.Save();
        if (PlayerPrefs.GetInt("Settings.Achievements",1) == 1) RewardOverlay.Notify(marble);
    }
    public static void Clear()
    {
        foreach (string id in Marbles) PlayerPrefs.DeleteKey("Achievement." + id);
        CreatorDiscovery.Clear();
        PlayerPrefs.DeleteKey(Selection);
    }

    public static Texture2D Art(string id, bool preview)
    {
        var data = Resources.Load<TextAsset>("LoadingArt/" + id + (preview ? "Preview" : ""));
        if (data == null) return null;
        var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
        texture.filterMode = FilterMode.Point;
        texture.LoadImage(data.bytes,true);
        return texture;
    }
}
