using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class PitLeaderboardClient : MonoBehaviour
{
    public PitLeaderboardAssets assets;
    public string Error { get; private set; }
    private bool busy;
    public bool Configured => assets != null && !string.IsNullOrWhiteSpace(assets.serverUrl);
    public IEnumerator Register(string username, string email, Action<bool> done)
    {
        PitProfile profile = PitLeaderboardData.Profile;
        if (!string.IsNullOrEmpty(profile.token)) { done(true); yield break; }
        if (!Configured) { Error = "Online registration is not available yet."; done(false); yield break; }
        string payload = JsonUtility.ToJson(new PitProfile { username = username, email = email });
        using (UnityWebRequest request = Request("/players", payload))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) { Error = "Registration failed. Check your connection or try another name."; done(false); yield break; }
            PitProfile registered = JsonUtility.FromJson<PitProfile>(request.downloadHandler.text);
            if (registered == null || string.IsNullOrEmpty(registered.token)) { Error = "Invalid server response."; done(false); yield break; }
            registered.email = email;
            PitLeaderboardData.SaveProfile(registered);
            done(true);
        }
    }
    public IEnumerator SubmitPending(Action<bool> done = null)
    {
        PitSubmission pending = PitLeaderboardData.Pending;
        PitProfile profile = PitLeaderboardData.Profile;
        while (busy) yield return null;
        pending = PitLeaderboardData.RepairPendingMarble(PitLeaderboardData.Pending);
        if (string.IsNullOrEmpty(pending.runId)) { done?.Invoke(true); yield break; }
        if (!Configured || string.IsNullOrEmpty(profile.token))
        {
            Error = "Record saved on this device. Register or reconnect to sync.";
            done?.Invoke(false);
            yield break;
        }
        busy = true;
        using (UnityWebRequest request = Request("/scores", JsonUtility.ToJson(pending)))
        {
            request.SetRequestHeader("Authorization", "Bearer " + profile.token);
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
            if (scores != null && !string.IsNullOrEmpty(profile.token))
                for (int i = 0; i < Mathf.Min(3,scores.Length); i++)
                    if (scores[i].username == profile.username && scores[i].marble == "Candy") MarbleRewards.Unlock("Candy");
            done(scores);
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
