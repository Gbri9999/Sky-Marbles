using System;
using System.Collections;
using UnityEngine;

public class AccountCloud : MonoBehaviour
{
    [Serializable] public class Row { public long revision; public string updated_at; public Snapshot snapshot; }
    [Serializable] public class Snapshot { public int version; public Entry[] entries; }
    [Serializable] public class Entry { public string key; public string value; public int kind; }
    [Serializable] private class Rows { public Row[] rows; }
    public static AccountCloud Instance { get; private set; }
    public string Status { get; private set; } = "SIGN IN TO SAVE ONLINE";
    public bool Busy { get; private set; }
    public bool Ready => owner != null;
    public bool LastSucceeded { get; private set; }
    public bool SigningOut { get; private set; }
    private string owner, baseline;
    private long revision;
    private float nextSync;
    private int generation;
    private bool revisionConflict;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if(Instance!=null)return;
        var go=new GameObject("Account Cloud");DontDestroyOnLoad(go);Instance=go.AddComponent<AccountCloud>();
    }
    private void Update()
    {
        if(Time.unscaledTime<nextSync||Busy||SigningOut||EmailAuthentication.CurrentSession==null)return;
        nextSync=Time.unscaledTime+60;
        StartCoroutine(Flush());
    }
    // Do not disconnect until this account's current local progress is safely uploaded.
    public IEnumerator SignOut(Action<bool> done = null)
    {
        if (SigningOut) { done?.Invoke(false); yield break; }
        string expectedOwner = EmailAuthentication.CurrentSession?.user?.id;
        if (string.IsNullOrEmpty(expectedOwner)) { Status="SIGN IN AGAIN. DEVICE PROGRESS IS SAFE."; done?.Invoke(false); yield break; }
        SigningOut=true;
        yield return Flush();
        if (!LastSucceeded && revisionConflict && EmailAuthentication.CurrentSession?.user?.id == expectedOwner)
            yield return Connect(false);
        if (!LastSucceeded || EmailAuthentication.CurrentSession?.user?.id != expectedOwner)
        {
            SigningOut=false; done?.Invoke(false); yield break;
        }
        generation++; owner=null; baseline=null;
        yield return EmailAuthentication.SignOut();
        Status="SIGNED OUT. DEVICE PROGRESS KEPT.";
        SigningOut=false; done?.Invoke(true);
    }
    public static void SaveLiveProgress()
    {
        foreach(var save in FindObjectsByType<SaveSystem>(FindObjectsInactive.Exclude)) save.SaveData();
        ProgressBackup.Save();
    }
    // First login and subsequent logins preserve the strongest progress on both sides.
    public IEnumerator Connect(bool uploadLocal)
    {
        while(Busy)yield return null;
        Busy=true;LastSucceeded=false;owner=null;baseline=null;Status="CONNECTING YOUR SAVE...";
        SaveLiveProgress(); int ticket=generation;Row[] rows=null;
        yield return Rpc("read","{\"p_creators\":true,\"p_creator_marble\":true}",r=>rows=r);
        if(ticket!=generation){Busy=false;yield break;}
        if(rows==null){Busy=false;yield break;}
        string cloud=null;revision=0;
        if(rows.Length>0)
        {
            cloud=JsonUtility.ToJson(rows[0].snapshot);revision=rows[0].revision;
            if(!ProgressBackup.Validate(cloud)){Status="CLOUD SAVE UNAVAILABLE. DEVICE PROGRESS IS SAFE.";Busy=false;yield break;}
        }
        try
        {
            if(cloud!=null)
            {
                string device = ProgressBackup.Capture();
                bool creatorsWereComplete = CreatorDiscovery.Complete;
                ProgressBackup.Archive(cloud);
                ProgressBackup.ApplyCloud(ProgressBackup.Merge(device,cloud));
                if (!creatorsWereComplete && CreatorDiscovery.Complete && PlayerPrefs.GetInt("Settings.Achievements",1)==1)
                    RewardOverlay.Notify(CreatorDiscovery.AchievementId);
                foreach(var save in FindObjectsByType<SaveSystem>(FindObjectsInactive.Exclude)) save.LoadData();
                baseline=ProgressBackup.Canonical(cloud);
            }
            else ProgressBackup.Archive(ProgressBackup.Capture());
            owner=EmailAuthentication.CurrentSession?.user.id;
        }
        catch{Status="COULD NOT PRESERVE RECOVERY COPY. DEVICE SAVE KEPT.";Busy=false;yield break;}
        Busy=false;nextSync=Time.unscaledTime+60;
        if(owner==null)yield break;
        yield return Upload();
    }
    public IEnumerator Flush()
    {
        SaveLiveProgress();while(Busy)yield return null;
        LastSucceeded=false; revisionConflict=false;
        if(Ready && owner == EmailAuthentication.CurrentSession?.user?.id)yield return Upload();
        else if(EmailAuthentication.CurrentSession!=null)yield return Connect(false);
        else Status="SIGN IN TO SAVE ONLINE";
    }
    public IEnumerator Upload()
    {
        if(Busy||owner==null||EmailAuthentication.CurrentSession?.user.id!=owner) { LastSucceeded=false; yield break; }
        LastSucceeded=false; revisionConflict=false;
        SaveLiveProgress();
        string snapshot;
        try{snapshot=ProgressBackup.Canonical(ProgressBackup.Capture());}
        catch{Status="DEVICE SAVE NEEDS REVIEW. ONLINE SAVE PAUSED.";yield break;}
        if(snapshot==baseline){LastSucceeded=true;Status="SAVED TO CLOUD";yield break;}
        Busy=true;LastSucceeded=false;Status="SAVING ONLINE...";int ticket=generation;Row[] rows=null;
        yield return Rpc("write","{\"p_expected_revision\":"+revision+",\"p_creators\":true,\"p_creator_marble\":true,\"p_snapshot\":"+snapshot+"}",r=>rows=r);
        if(ticket==generation && rows!=null)
        {
            if(rows.Length==0)
            {
                try{ProgressBackup.Archive(snapshot);}catch{}
                owner=null;revisionConflict=true;Status="CLOUD CHANGED. YOUR DEVICE COPY IS SAFE; SAVES WILL COMBINE ON RETRY.";
            }
            else{revision=rows[0].revision;baseline=snapshot;Status="SAVED TO CLOUD";LastSucceeded=true;}
        }
        Busy=false;
    }
    private IEnumerator Rpc(string method,string body,Action<Row[]> done)
    {
        bool authenticated=false;yield return EmailAuthentication.EnsureSession(ok=>authenticated=ok);
        if(!authenticated){Status="SIGN IN AGAIN. DEVICE PROGRESS IS SAFE.";done(null);yield break;}
        yield return EmailAuthentication.AccountRequest("/account/cloud/"+method,body,EmailAuthentication.CurrentSession.access_token,(json,error)=> {
            if(json==null){Status=error;done(null);return;}
            Row[] rows=null;try{rows=JsonUtility.FromJson<Rows>("{\"rows\":"+json+"}").rows;}catch{Status="INVALID CLOUD RESPONSE. DEVICE SAVE KEPT.";}
            done(rows);
        });
    }
}
