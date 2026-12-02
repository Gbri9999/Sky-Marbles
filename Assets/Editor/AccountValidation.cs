using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Pure snapshot tests: no saved preferences are modified.
[InitializeOnLoad]
public static class AccountValidation
{
    private const string Trigger = "Temp/run-account-validation";
    static AccountValidation() { EditorApplication.update += Poll; }
    private static void Poll()
    {
        if (!File.Exists(Trigger) || EditorApplication.isCompiling || EditorApplication.isPlaying) return;
        File.Delete(Trigger); Run();
    }
    [MenuItem("Tools/Sky Marbles/Validate account snapshots")]
    public static void Run()
    {
        try
        {
            string local = ProgressBackup.Capture();
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var canvas = new GameObject("Account UI Test",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                SceneManager.MoveGameObjectToScene(canvas,preview);
                var form = AccountForm.Create(canvas.transform,true,()=>{},()=>{},()=>{},()=>{});
                var fields = form.GetComponentsInChildren<TMP_InputField>();
                Check(fields.Length==3,"Registration has username, email and password fields");
                bool masked=false; foreach(var field in fields) masked |= field.contentType==TMP_InputField.ContentType.Password;
                Check(masked,"Password is masked");
                Check(form.GetComponentInChildren<RawImage>()?.texture != null,"Google icon is assigned");
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            Check(ProgressBackup.Validate(local), "Existing snapshot must validate");
            string valid = "{\"version\":1,\"entries\":[{\"key\":\"SaveCoins\",\"value\":\"120\",\"kind\":0}]}";
            Check(ProgressBackup.Validate(valid), "Coins accepted");
            Check(!ProgressBackup.Validate(valid.Replace("120", "-1")), "Negative coins rejected");
            Check(!ProgressBackup.Validate(valid.Replace("SaveCoins", "Accounts.Session")), "Credential keys rejected");
            Check(!ProgressBackup.Validate("{\"version\":2,\"entries\":[]}"), "Unsupported schema rejected");
            Check(!ProgressBackup.Validate("{\"version\":1,\"entries\":[{\"key\":\"SaveCoins\",\"value\":\"1\",\"kind\":0},{\"key\":\"SaveCoins\",\"value\":\"2\",\"kind\":0}]}"), "Duplicate keys rejected");
            Check(!ProgressBackup.Validate("{\"version\":1,\"entries\":[{\"key\":\"Settings.MasterVolume\",\"value\":\"NaN\",\"kind\":2}]}"), "NaN rejected");
            Check(!ProgressBackup.Validate("not json"), "Malformed data rejected");
            var one = "{\"version\":1,\"entries\":[{\"key\":\"SaveCoins\",\"value\":\"1\",\"kind\":0},{\"key\":\"Level.Completed.1\",\"value\":\"1\",\"kind\":0}]}";
            var two = "{\"entries\":[{\"value\":\"1\",\"kind\":0,\"key\":\"Level.Completed.1\"},{\"value\":\"1\",\"kind\":0,\"key\":\"SaveCoins\"}],\"version\":1}";
            Check(ProgressBackup.Canonical(one) == ProgressBackup.Canonical(two), "JSON database ordering does not trigger false changes");
            var merged = ProgressBackup.Merge(one,two);
            Check(ProgressBackup.Canonical(merged)==ProgressBackup.Canonical(one), "Merging the same progress is idempotent");
            var richer = one.Replace("\"SaveCoins\",\"value\":\"1\"", "\"SaveCoins\",\"value\":\"120\"");
            Check(ProgressBackup.Merge(one,richer)==ProgressBackup.Canonical(richer), "Higher currency survives merge without being summed");
            Check(ProgressBackup.Merge(one,two)==ProgressBackup.Merge(two,one), "Progress-only merge is commutative");
            var other = "{\"version\":1,\"entries\":[{\"key\":\"Store.Breeze\",\"value\":\"1\",\"kind\":0},{\"key\":\"Level.Completed.2\",\"value\":\"1\",\"kind\":0}]}";
            var union = ProgressBackup.Merge(richer,other);
            Check(union.Contains("Store.Breeze") && union.Contains("Level.Completed.1") && union.Contains("Level.Completed.2") && union.Contains("120"), "Purchases, levels, and currency survive disjoint merges");
            Check(ProgressBackup.Merge(union,union)==union, "Repeated uploads never duplicate rewards");
            var seenOne = "{\"version\":1,\"entries\":[{\"key\":\"Creators.Seen.Combii\",\"value\":\"1\",\"kind\":0}]}";
            var seenOther = "{\"version\":1,\"entries\":[{\"key\":\"Creators.Seen.Toast\",\"value\":\"1\",\"kind\":0}]}";
            Check(ProgressBackup.Validate(seenOne) && ProgressBackup.Validate(seenOther), "Creator sightings are accepted for cloud sync");
            var creators = ProgressBackup.Merge(seenOne,seenOther);
            Check(creators.Contains("Creators.Seen.Combii") && creators.Contains("Creators.Seen.Toast"), "Distinct creator sightings survive merges");
            Check(ProgressBackup.Merge(creators,creators)==creators, "Repeated creator merges are idempotent");
            Check(local == ProgressBackup.Capture(), "Tests preserve live progress");
            File.WriteAllText("Temp/account-validation-result.txt", "PASS: snapshot validation, malformed/unknown/duplicate data, negative coins, non-finite values, canonical ordering, beneficial merge, idempotent currency, live progress unchanged.");
            Debug.Log("Account snapshot validation passed.");
        }
        catch (Exception e) { File.WriteAllText("Temp/account-validation-result.txt", "FAIL: " + e); Debug.LogException(e); }
    }
    private static void Check(bool condition, string reason) { if (!condition) throw new Exception(reason); }
}
