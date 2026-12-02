using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared login/security-code form for the account scenes and the game-over popup.
public class AccountForm : MonoBehaviour
{
    private static readonly Color Ink=new Color(.065f,.105f,.19f), Deep=new Color(.035f,.065f,.13f), Cream=new Color(1,.945f,.839f), Cyan=new Color(.725f,.863f,.89f), Pink=new Color(.953f,.659f,.769f);
    private RectTransform card,body;
    private TMP_FontAsset font;
    private TMP_InputField username,email,password,code;
    private TMP_Text status,title;
    private bool register,busy,google;
    private string stage="credentials",address;
    private Action success,cancel,openRegister,openLogin;
    public static AccountForm Create(Transform parent,bool registration,Action done,Action close,Action registrationLink,Action loginLink)
    {
        var go=new GameObject("Account Form",typeof(RectTransform));go.transform.SetParent(parent,false);
        var form=go.AddComponent<AccountForm>();form.register=registration;form.success=done;form.cancel=close;form.openRegister=registrationLink;form.openLogin=loginLink;form.Build();return form;
    }
    private void Build()
    {
        var assets=Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");font=assets?.noticeFont??TMP_Settings.defaultFontAsset;
        var root=(RectTransform)transform;root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
        root.gameObject.AddComponent<Image>().color=new Color(.02f,.035f,.07f,.94f);
        var border=Rect(root,"Pixel Border",0,new Vector2(650,750));border.gameObject.AddComponent<Image>().color=Cyan;
        card=Rect(border,"Card",0,new Vector2(644,744));card.gameObject.AddComponent<Image>().color=Ink;
        var stripe=Rect(card,"Pink Accent",365,new Vector2(644,4));stripe.gameObject.AddComponent<Image>().color=Pink;
        Label(card,"SKY MARBLES",313,33);
        title=Label(card,"",266,23);title.color=Cyan;
        body=Rect(card,"Form Content",8,new Vector2(600,470));
        status=Label(card,"",-271,14);status.rectTransform.sizeDelta=new Vector2(570,65);
        Button(card,"BACK",-331,()=>{if(!busy)cancel?.Invoke();});
        Show();
    }
    private void Update()
    {
        var area=((RectTransform)transform).rect;
        var border=(RectTransform)card.parent;border.localScale=Vector3.one*Mathf.Min(1,(area.width-16)/650f,(area.height-16)/750f);
        foreach(var button in GetComponentsInChildren<Button>())button.interactable=!busy;
        if(busy && AccountCloud.Instance.Busy)status.text=AccountCloud.Instance.Status;
    }
    private void Show()
    {
        foreach(Transform child in body)DestroyUi(child.gameObject);
        title.text=stage=="security"?"CHECK YOUR EMAIL":stage=="google"?"CONTINUE WITH GOOGLE":stage=="account"?"YOUR ACCOUNT":stage=="sync"?"SYNC YOUR PROGRESS":register?"CREATE YOUR ACCOUNT":"WELCOME BACK";
        status.text="";
        if(stage=="account")
        {
            Label(body,"SIGNED IN AS "+EmailAuthentication.Username,155,21).color=Pink;
            Label(body,ProgressBackup.Summary(ProgressBackup.Capture()),75,18);
            Button(body,"SAVE ONLINE NOW",-10,()=>StartCoroutine(Save()));
            Button(body,"SIGN OUT",-86,()=>StartCoroutine(SignOut()));
            Button(body,"CONTINUE",-168,()=>success?.Invoke());
            status.text=AccountCloud.Instance.Status;return;
        }
        if(stage=="sync")
        {
            Label(body,"YOUR DEVICE PROGRESS IS SAFE",130,20).color=Cyan;
            Label(body,"Connect to combine your local and online progress.",70,16);
            if(EmailAuthentication.CurrentSession != null)
                Button(body,"RETRY SYNC",-10,()=>StartCoroutine(SyncAfterLogin()));
            else
                Button(body,"SIGN IN AGAIN",-10,()=>{stage="credentials";Show();});
            status.text=AccountCloud.Instance.Status;return;
        }
        if(stage=="security"||stage=="google")
        {
            Label(body,stage=="security"?"ENTER YOUR 6-DIGIT CODE":"FINISH SIGN-IN IN YOUR BROWSER",153,20);
            Label(body,stage=="security"?"Enter the code from your email here:\n"+address:"Copy the return code, then paste it below.",95,16);
            code=Field(body,stage=="security"?"Security code":"Google return code",17,false);
            code.characterLimit=stage=="security"?12:2048;
            if(stage=="security")code.contentType=TMP_InputField.ContentType.IntegerNumber;
            Button(body,"VERIFY & CONTINUE",-63,()=>StartCoroutine(Verify()));
            if(stage=="security")Link(body,"<u>Resend code</u>",-119,()=>StartCoroutine(Resend()));
            Link(body,"<u>Back to "+(register?"registration":"login")+"</u>",stage=="security"?-169:-150,()=>{stage="credentials";Show();});
            Label(body,"Never share your verification code.",-218,14).rectTransform.sizeDelta=new Vector2(574,22);return;
        }
        var googleButton=Button(body,register?"REGISTER WITH GOOGLE":"CONTINUE WITH GOOGLE",190,()=> {
            google=true;EmailAuthentication.BeginGoogle();stage="google";Show();
        });
        var visuals=Resources.Load<AccountVisuals>("AccountVisuals");
        if(visuals?.googleIcon!=null)
        {
            var r=Rect(googleButton.transform,"Google Icon",0,new Vector2(29,29));r.anchoredPosition=new Vector2(-191,0);
            var icon=r.gameObject.AddComponent<RawImage>();icon.texture=visuals.googleIcon;icon.uvRect=new Rect(283f/800f,177f/600f,234f/800f,246f/600f);icon.raycastTarget=false;
        }
        Label(body,"OR",133,16).color=Cyan;
        if(register) { username=Field(body,"Username",88,false); username.text=PitLeaderboardData.Profile?.username ?? ""; }
        email=Field(body,"Email address",register?16:64,false);email.contentType=TMP_InputField.ContentType.EmailAddress;
        password=Field(body,register?"Password (at least 8 characters)":"Password",register?-56:-14,true);
        Button(body,register?"CREATE ACCOUNT":"CONTINUE",register?-128:-96,()=>StartCoroutine(Begin()));
        if(register)Link(body,"<u>Already have an account? Log in</u>",-206,()=>openLogin?.Invoke());
        else
        {
            Label(body,"No account? No worries, try to create a",-166,14);
            Link(body,"<u>new account!</u>",-204,()=>openRegister?.Invoke());
        }
    }
    public void ShowAccount(){stage="account";Show();}
    private IEnumerator Begin()
    {
        if(busy)yield break;busy=true;address=email.text.Trim();string secret=password.text;password.text="";
        bool ok=false;status.text=register?"Creating your account...":"Checking your email and password...";
        yield return EmailAuthentication.BeginPassword(address,secret,register?username.text.Trim():null,register,(result,error)=>{ok=result;if(!result)status.text=error;});
        secret=null;busy=false;
        if(ok){google=false;stage="security";Show();}
    }
    private IEnumerator Verify()
    {
        if(busy)yield break;busy=true;status.text="Verifying...";bool ok=false;
        Action<bool,string> done=(result,error)=>{ok=result;if(!result)status.text=error;};
        if(google)yield return EmailAuthentication.FinishGoogle(code.text,done);
        else yield return EmailAuthentication.VerifyCode(code.text,done);
        if(ok)
        {
            code.text="";yield return AccountCloud.Instance.Connect(register);
            if(!AccountCloud.Instance.LastSucceeded)
            {
                busy=false;stage="sync";Show();yield break;
            }
            PitLeaderboardData.QueueBestForAccount();
            var client=gameObject.AddComponent<PitLeaderboardClient>();
            client.assets=Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
            yield return client.SubmitPending();
            busy=false;success?.Invoke();
        }
        else busy=false;
    }
    private IEnumerator SyncAfterLogin()
    {
        if(busy)yield break;
        busy=true;status.text="Combining your progress...";
        yield return AccountCloud.Instance.Flush();
        if(!AccountCloud.Instance.LastSucceeded)
        {
            busy=false;
            if(EmailAuthentication.CurrentSession == null) Show();
            else status.text=AccountCloud.Instance.Status;
            yield break;
        }
        PitLeaderboardData.QueueBestForAccount();
        var client=gameObject.AddComponent<PitLeaderboardClient>();client.assets=Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        yield return client.SubmitPending();
        busy=false;success?.Invoke();
    }
    private IEnumerator SignOut()
    {
        if(busy)yield break;
        busy=true;status.text="Saving online before signing out...";
        bool success=false;yield return AccountCloud.Instance.SignOut(ok=>success=ok);
        busy=false;
        if(success){stage="credentials";Show();}
        else status.text=AccountCloud.Instance.Status;
    }
    private IEnumerator Resend()
    {
        if(busy)yield break;
        busy=true;status.text="Sending a new code...";
        yield return EmailAuthentication.ResendCode((ok,message)=>status.text=message);
        busy=false;
    }
    private IEnumerator Save(){busy=true;yield return AccountCloud.Instance.Flush();busy=false;status.text=AccountCloud.Instance.Status;}
    private static void DestroyUi(GameObject go)
    {
        if(Application.isPlaying) Destroy(go); else DestroyImmediate(go);
    }
    private static RectTransform Rect(Transform parent,string name,float y,Vector2 size)
    {
        var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(0,y);r.sizeDelta=size;return r;
    }
    private TMP_Text Label(Transform parent,string text,float y,float size)
    {
        var t=Rect(parent,text,y,new Vector2(574,58)).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=Cream;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;return t;
    }
    private TMP_InputField Field(Transform parent,string hint,float y,bool hidden)
    {
        var r=Rect(parent,hint,y,new Vector2(558,58));r.gameObject.AddComponent<Image>().color=Deep;
        var input=r.gameObject.AddComponent<TMP_InputField>();var viewport=Rect(r,"Viewport",0,new Vector2(524,52));viewport.gameObject.AddComponent<RectMask2D>();input.textViewport=viewport;
        var text=Label(viewport,"",0,19);text.rectTransform.sizeDelta=new Vector2(518,52);text.alignment=TextAlignmentOptions.MidlineLeft;text.richText=false;input.textComponent=(TextMeshProUGUI)text;
        var placeholder=Label(viewport,hint,0,16);placeholder.rectTransform.sizeDelta=text.rectTransform.sizeDelta;placeholder.alignment=text.alignment;placeholder.color=Cyan;input.placeholder=placeholder;
        input.characterLimit=hidden?1024:254;input.lineType=TMP_InputField.LineType.SingleLine;
        if(hidden)input.contentType=TMP_InputField.ContentType.Password;return input;
    }
    private Button Button(Transform parent,string caption,float y,UnityEngine.Events.UnityAction action)
    {
        var r=Rect(parent,caption,y,new Vector2(558,48));var image=r.gameObject.AddComponent<Image>();image.color=Deep;
        var edge=Rect(r,"Pixel Edge",23,new Vector2(558,2));edge.gameObject.AddComponent<Image>().color=Pink;
        var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(action);Label(r,caption,0,18);return b;
    }
    private void Link(Transform parent,string caption,float y,UnityEngine.Events.UnityAction action)
    {
        var b=Button(parent,caption,y,action);b.GetComponent<Image>().color=Color.clear;
        DestroyUi(b.transform.Find("Pixel Edge").gameObject);b.GetComponentInChildren<TMP_Text>().color=Cyan;b.GetComponentInChildren<TMP_Text>().fontSize=15;
    }
}
