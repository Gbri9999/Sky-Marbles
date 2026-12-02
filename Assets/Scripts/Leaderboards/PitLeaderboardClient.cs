using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class PitLeaderboardClient : MonoBehaviour
{
    public PitLeaderboardAssets assets;
    public string Error { get; private set; }
    [Serializable] private class AccountSubmission { public string runId; public string marble; public int meters; public string legacy_token; public bool charmsRecorded; public string[] charms; }
    [Serializable] private class ProfileRequest { public string username; }
    private bool busy;
    public bool Configured => assets != null && !string.IsNullOrWhiteSpace(assets.serverUrl);
    public IEnumerator SubmitPending(Action<bool> done = null)
    {
        PitSubmission pending = PitLeaderboardData.Pending;
        PitProfile profile = PitLeaderboardData.Profile;
        while (busy) yield return null;
        pending = PitLeaderboardData.RepairPendingMarble(PitLeaderboardData.Pending);
        if (string.IsNullOrEmpty(pending.runId)) { done?.Invoke(true); yield break; }
        if (!Configured || EmailAuthentication.CurrentSession == null)
        {
            Error = "Record saved on this device. Sign in to publish it.";
            done?.Invoke(false);
            yield break;
        }
        busy = true;
        bool authenticated = false;
        yield return EmailAuthentication.EnsureSession(ok => authenticated = ok);
        if (!authenticated) { Error = "Sign in again to publish your record."; busy = false; done?.Invoke(false); yield break; }
        var submission = new AccountSubmission { runId=pending.runId,marble=pending.marble,meters=pending.meters,legacy_token=profile.token,charmsRecorded=pending.charmsRecorded,charms=pending.charms };
        using (UnityWebRequest request = Request("/scores", JsonUtility.ToJson(submission)))
        {
            request.SetRequestHeader("Authorization", "Bearer " + EmailAuthentication.CurrentSession.access_token);
            yield return request.SendWebRequest();
            bool success = request.result == UnityWebRequest.Result.Success;
            if (success)
            {
                PitLeaderboardData.ClearPending(pending.runId);
                if (pending.marble == "Candy" && !MarbleRewards.Has("Candy")) yield return Load(_ => {});
            }
            else
            {
                Error = "Record saved on this device. Online sync will retry later.";
                Debug.LogWarning("The Pit: score sync failed (HTTP " + request.responseCode + "). " + request.error + " Response: " + request.downloadHandler.text);
            }
            busy = false;
            done?.Invoke(success);
        }
    }
    public IEnumerator Load(Action<PitScore[]> done)
    {
        if (!Configured) { Error = "The global leaderboard is not connected yet."; done(null); yield break; }
        using (UnityWebRequest request = UnityWebRequest.Get(assets.serverUrl.TrimEnd('/') + "/scores"))
        {
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) { Error = "Could not load scores. Please try again."; done(null); yield break; }
            var scores = JsonUtility.FromJson<PitScoreList>(request.downloadHandler.text)?.scores;
            var profile = PitLeaderboardData.Profile;
            if (scores != null && EmailAuthentication.CurrentSession != null)
                for (int i = 0; i < Mathf.Min(3,scores.Length); i++)
                    if ((scores[i].username == EmailAuthentication.Username || scores[i].username == profile.username) && scores[i].marble == "Candy") MarbleRewards.Unlock("Candy");
            done(scores);
        }
    }
    public IEnumerator LoadPublicProfile(string username, Action<PitPublicProfile> done)
    {
        if (!Configured) { Error = "Leaderboard unavailable."; done(null); yield break; }
        using (var request = Request("/account/public-profile", JsonUtility.ToJson(new ProfileRequest { username = username })))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) { Error = "Could not load this profile. Please try again."; done(null); yield break; }
            PitPublicProfile profile = null;
            try { profile = JsonUtility.FromJson<PitPublicProfile>(request.downloadHandler.text); } catch { }
            if (profile == null || string.IsNullOrEmpty(profile.username) || profile.rank < 1) Error = "Could not load this profile. Please try again.";
            done(profile != null && !string.IsNullOrEmpty(profile.username) && profile.rank > 0 ? profile : null);
        }
    }
    private UnityWebRequest Request(string path, string json)
    {
        var request = new UnityWebRequest(assets.serverUrl.TrimEnd('/') + path, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 12;
        return request;
    }
}
