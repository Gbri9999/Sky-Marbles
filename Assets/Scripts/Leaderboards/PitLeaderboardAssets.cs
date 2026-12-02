using System;
using UnityEngine;

[CreateAssetMenu(menuName = "SkyMarble/Pit Leaderboard Assets")]
public class PitLeaderboardAssets : ScriptableObject
{
    [Tooltip("Public HTTPS address of the leaderboard server. Never place email secrets here.")]
    public string serverUrl;
    public Sprite trophy;
    public Sprite medal;
    public TMPro.TMP_FontAsset noticeFont;
    public MarbleVisual[] marbles;
    public MarbleVisual[] charms;
    [Serializable] public class MarbleVisual { public string id; public Sprite firstFrame; }
    public Sprite Charm(string id)
    {
        if (charms != null) foreach (var item in charms) if (item.id == id) return item.firstFrame;
        return null;
    }
    public Sprite Marble(string id)
    {
        if (marbles != null) foreach (var item in marbles) if (item.id == id) return item.firstFrame;
        return marbles != null && marbles.Length > 0 ? marbles[0].firstFrame : null;
    }
}
