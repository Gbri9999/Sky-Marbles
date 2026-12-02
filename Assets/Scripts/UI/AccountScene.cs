using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public class AccountScene : MonoBehaviour
{
    public static Action RegistrationFinished, RegistrationLoginRequested;
    private AccountForm form;
    private bool registration;
    private void Awake()
    {
        registration=gameObject.scene.name=="Register";
        if(SceneManager.sceneCount==1)
        {
            Time.timeScale=1;
            var camera=new GameObject("Account Camera",typeof(Camera)).GetComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.035f,.065f,.13f);camera.cullingMask=0;
        }
        var canvas=new GameObject("Account Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);
        canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=600;
        var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(960,800);scaler.matchWidthOrHeight=.5f;
        var rain=new GameObject("Diagonal Marbles",typeof(RectTransform));rain.transform.SetParent(canvas.transform,false);
        var area=(RectTransform)rain.transform;area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;area.offsetMin=area.offsetMax=Vector2.zero;
        var assets=Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        form=AccountForm.Create(canvas.transform,registration,Complete,Back,()=>RewardOverlay.Load("Register"),NavigateLogin);
        // Keep the moving pixel art behind the central card and above its dark sky.
        if(assets?.marbles!=null)rain.AddComponent<FallingMarblesBackground>().Initialize(assets.marbles.Select(v=>v.firstFrame).Where(v=>v!=null).ToArray(),723,false,true);
        rain.transform.SetParent(form.transform,false);rain.transform.SetAsFirstSibling(); // Behind the card, above the shade.
        if(FindAnyObjectByType<EventSystem>()==null)
        {
            var events=new GameObject("EventSystem",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }
        if(EmailAuthentication.CurrentSession!=null && !registration)form.ShowAccount();
    }
    private void Complete()
    {
        if(registration && RegistrationFinished!=null)
        {
            var done=RegistrationFinished;RegistrationFinished=null;RegistrationLoginRequested=null;SceneManager.UnloadSceneAsync(gameObject.scene);done();
        }
        else if(registration)RewardOverlay.Load("Home");
        else RewardOverlay.Load("Home");
    }
    private void NavigateLogin()
    {
        if (registration && RegistrationFinished != null)
        {
            var login = RegistrationLoginRequested; RegistrationFinished = null; RegistrationLoginRequested = null;
            SceneManager.UnloadSceneAsync(gameObject.scene); login?.Invoke();
        }
        else RewardOverlay.Load("Account");
    }
    private void Back()
    {
        if(registration && RegistrationFinished!=null){RegistrationFinished=null;RegistrationLoginRequested=null;SceneManager.UnloadSceneAsync(gameObject.scene);}
        else RewardOverlay.Load("Home");
    }
}
