using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class EmailAuthentication
{
    public const string AccountServer = "https://sky-marbles-pit.skymarbles.workers.dev";
    public const string GoogleCallback = AccountServer + "/account/callback";
    [Serializable] public class Metadata { public string username; }
    [Serializable] public class User { public string id; public string email; public Metadata user_metadata; }
    [Serializable] public class Session { public string access_token; public string refresh_token; public int expires_in; public User user; }
    [Serializable] private class Credentials { public string email; public string password; public string username; public string legacy_token; }
    [Serializable] private class Challenge { public string challenge; public string email; }
    [Serializable] private class Verification { public string challenge; public string code; }
    [Serializable] private class Exchange { public string auth_code; public string code_verifier; }
    [Serializable] private class Refresh { public string refresh_token; }
    [Serializable] private class ErrorBody { public string error; }
    [Serializable] private class Profile { public string username; }
    public static Session CurrentSession { get; private set; }
    public static string Username => CurrentSession?.user?.user_metadata?.username ?? "PLAYER";
    private const string SessionCacheKey = "Account.SessionCache.v1";
    [Serializable] private class CachedSession { public string refresh_token; public User user; }
    private static string verifier, challenge;
    private static double expiresAt;
    private static bool refreshing;
    private static int sessionGeneration;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntime()
    {
        CurrentSession=null; verifier=challenge=null; expiresAt=0; refreshing=false; sessionGeneration++;
        try
        {
            var cached=JsonUtility.FromJson<CachedSession>(PlayerPrefs.GetString(SessionCacheKey, ""));
            if(cached?.user != null && !string.IsNullOrEmpty(cached.user.id) && !string.IsNullOrEmpty(cached.refresh_token))
                CurrentSession=new Session { user=cached.user, refresh_token=cached.refresh_token };
        }
        catch { PlayerPrefs.DeleteKey(SessionCacheKey); }
    }

    public static IEnumerator BeginPassword(string email,string password,string username,bool register,Action<bool,string> done)
    {
        challenge=null;
        if (string.IsNullOrWhiteSpace(email)||string.IsNullOrEmpty(password)) {done(false,"Enter your email and password.");yield break;}
        if(register && password.Length<8) {done(false,"Password must contain at least 8 characters.");yield break;}
        var legacy=PitLeaderboardData.Profile;
        var body=JsonUtility.ToJson(new Credentials {email=email.Trim(),password=password,username=username, legacy_token=register && legacy != null && string.Equals(username, legacy.username, StringComparison.OrdinalIgnoreCase) ? legacy.token : null});
        yield return AccountRequest(register?"/account/register":"/account/login",body,null,(json,error)=> {
            if(json==null) {done(false,error);return;}
            var result=JsonUtility.FromJson<Challenge>(json);
            if(string.IsNullOrEmpty(result?.challenge)) {done(false,"Could not start verification.");return;}
            challenge=result.challenge;done(true,"");
        });
    }
    public static IEnumerator ResendCode(Action<bool,string> done)
    {
        if(string.IsNullOrEmpty(challenge)) {done(false,"Start registration or login again to request a code.");yield break;}
        yield return AccountRequest("/account/resend",JsonUtility.ToJson(new Challenge {challenge=challenge}),null,(json,error)=>done(json!=null,json!=null?"A new code is on its way. Check your email.":error));
    }
    public static IEnumerator VerifyCode(string code,Action<bool,string> done)
    {
        if(string.IsNullOrEmpty(challenge)) {done(false,"Sign in or register again to request a new code.");yield break;}
        yield return AccountRequest("/account/verify",JsonUtility.ToJson(new Verification {challenge=challenge,code=code.Trim()}),null,(json,error)=> {
            if(json==null) {done(false,error);return;}
            Session session=null;try{session=JsonUtility.FromJson<Session>(json);}catch{}
            if(!Valid(session)) {done(false,"Invalid or expired security code.");return;}
            SetSession(session);challenge=null;done(true,"");
        });
    }
    private static bool Valid(Session s) => s?.user!=null && !string.IsNullOrEmpty(s.user.id) && !string.IsNullOrEmpty(s.access_token);
    private static void SetSession(Session s)
    {
        CurrentSession=s; expiresAt=Time.realtimeSinceStartupAsDouble+Mathf.Max(1,s.expires_in)-60;
        SaveCachedSession();
    }
    private static void SaveCachedSession()
    {
        if(CurrentSession?.user == null || string.IsNullOrEmpty(CurrentSession.refresh_token)) return;
        PlayerPrefs.SetString(SessionCacheKey,JsonUtility.ToJson(new CachedSession { user=CurrentSession.user,refresh_token=CurrentSession.refresh_token }));
        PlayerPrefs.Save();
    }
    public static void BeginGoogle()
    {
        byte[] bytes=new byte[32];using(var rng=System.Security.Cryptography.RandomNumberGenerator.Create())rng.GetBytes(bytes);
        verifier=Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
        string hash;using(var sha=System.Security.Cryptography.SHA256.Create())hash=Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier))).TrimEnd('=').Replace('+','-').Replace('/','_');
        Application.OpenURL(SupabaseConfig.ProjectUrl+"/auth/v1/authorize?provider=google&redirect_to="+Uri.EscapeDataString(GoogleCallback)+"&code_challenge="+hash+"&code_challenge_method=s256");
    }
    public static IEnumerator FinishGoogle(string code,Action<bool,string> done)
    {
        if(string.IsNullOrEmpty(verifier)||string.IsNullOrWhiteSpace(code)) {done(false,"Start Google sign-in first, then paste its return code.");yield break;}
        Session candidate=null;
        using(var request=AuthRequest("/auth/v1/token?grant_type=pkce",JsonUtility.ToJson(new Exchange {auth_code=code.Trim(),code_verifier=verifier})))
        {
            yield return request.SendWebRequest();
            if(request.result==UnityWebRequest.Result.Success)try{candidate=JsonUtility.FromJson<Session>(request.downloadHandler.text);}catch{}
        }
        if(!Valid(candidate)) {done(false,"Google sign-in failed or expired. Please start again.");yield break;}
        yield return AccountRequest("/account/google","{}",candidate.access_token,(json,error)=> {
            if(json==null) {done(false,error);return;}
            var profile=JsonUtility.FromJson<Profile>(json); candidate.user.user_metadata=new Metadata {username=profile.username};
            SetSession(candidate);verifier=null;done(true,"");
        });
    }
    public static IEnumerator EnsureSession(Action<bool> done)
    {
        while(refreshing) yield return null;
        if(CurrentSession==null) {done(false);yield break;}
        if(!string.IsNullOrEmpty(CurrentSession.access_token) && Time.realtimeSinceStartupAsDouble<expiresAt) {done(true);yield break;}
        var before=CurrentSession; int ticket=sessionGeneration; refreshing=true;
        Session session=null; long status=0;
        using(var request=AuthRequest("/auth/v1/token?grant_type=refresh_token",JsonUtility.ToJson(new Refresh {refresh_token=before.refresh_token})))
        {
            yield return request.SendWebRequest(); status=request.responseCode;
            if(request.result==UnityWebRequest.Result.Success)try{session=JsonUtility.FromJson<Session>(request.downloadHandler.text);}catch{}
        }
        if(ticket!=sessionGeneration || CurrentSession!=before) {refreshing=false;done(false);yield break;}
        if(!Valid(session) || session.user.id!=before.user.id)
        {
            if(status==400 || status==401) ForgetSession();
            refreshing=false;done(false);yield break;
        }
        // Save rotated refresh tokens immediately, even if the profile request goes offline.
        session.user.user_metadata=before.user.user_metadata; SetSession(session); expiresAt=0;
        bool authorized=false; long profileStatus=0; Profile profile=null;
        using(var request=UnityWebRequest.Get(AccountServer+"/account/profile"))
        {
            request.SetRequestHeader("Authorization","Bearer "+session.access_token);request.timeout=15;
            yield return request.SendWebRequest();profileStatus=request.responseCode;
            if(request.result==UnityWebRequest.Result.Success) try { profile=JsonUtility.FromJson<Profile>(request.downloadHandler.text); authorized=!string.IsNullOrEmpty(profile?.username); } catch {}
        }
        if(ticket!=sessionGeneration || CurrentSession!=session) {refreshing=false;done(false);yield break;}
        if(authorized)
        {
            session.user.user_metadata=new Metadata {username=profile.username};SetSession(session);
        }
        else if(profileStatus==401 || profileStatus==403) ForgetSession();
        refreshing=false;done(authorized);
    }
    public static IEnumerator SignOut()
    {
        var token=CurrentSession?.access_token; ForgetSession();
        if(token!=null) yield return AccountRequest("/account/logout","{}",token,(a,b)=>{});
    }
    public static void SetUsername(string username)
    {
        if (CurrentSession?.user == null) return;
        if (CurrentSession.user.user_metadata == null) CurrentSession.user.user_metadata = new Metadata();
        CurrentSession.user.user_metadata.username = username;
        SaveCachedSession();
    }
    public static void ForgetSession() {sessionGeneration++;CurrentSession=null;verifier=null;challenge=null;expiresAt=0;PlayerPrefs.DeleteKey(SessionCacheKey);PlayerPrefs.Save();}
    public static IEnumerator AccountRequest(string path,string body,string token,Action<string,string> done)
    {
        using(var request=new UnityWebRequest(AccountServer+path,"POST"))
        {
            Setup(request,body);if(token!=null)request.SetRequestHeader("Authorization","Bearer "+token);
            yield return request.SendWebRequest();
            if(request.result==UnityWebRequest.Result.Success) {done(request.downloadHandler.text,"");yield break;}
            string message="Service unavailable. Check your connection and try again.";
            try {var error=JsonUtility.FromJson<ErrorBody>(request.downloadHandler.text);if(!string.IsNullOrEmpty(error.error))message=error.error;}catch{}
            done(null,message);
        }
    }
    private static UnityWebRequest AuthRequest(string path,string body)
    {
        var request=new UnityWebRequest(SupabaseConfig.ProjectUrl+path,"POST");Setup(request,body);request.SetRequestHeader("apikey",SupabaseConfig.PublishableKey);return request;
    }
    private static void Setup(UnityWebRequest request,string body)
    {
        request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");request.timeout=15;
    }
}
