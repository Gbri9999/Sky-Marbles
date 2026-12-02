using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RewardOverlay : MonoBehaviour
{
    private static RewardOverlay instance;
    private readonly Queue<string> notices = new Queue<string>();
    private bool showing, loading;
    private static RewardOverlay Host()
    {
        if (instance != null) return instance;
        var go = new GameObject("Rewards and loading",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800,480);
        scaler.matchWidthOrHeight = .5f;
        return instance = go.AddComponent<RewardOverlay>();
    }
    public static void Load(string scene)
    {
        if (scene == "StoryMode") return;
        var host = Host();
        if (!host.loading) host.StartCoroutine(host.Transition(scene));
    }
    public static void Notify(string id)
    {
        var host = Host();
        host.notices.Enqueue(id);
        if (!host.showing) host.StartCoroutine(host.ShowNotices());
    }
    internal static RectTransform Rect(Transform parent,string name,Vector2 pos,Vector2 size)
    {
        var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }
    private static void Fill(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
    internal static TMP_Text Label(RectTransform parent,string value,Vector2 pos,Vector2 size,float fontSize)
    {
        var label = Rect(parent,value,pos,size).gameObject.AddComponent<TextMeshProUGUI>();
        var existing = parent.GetComponentInParent<Canvas>().GetComponentInChildren<TMP_Text>(true);
        if (existing != null && existing.font != null) label.font = existing.font;
        label.text = value; label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
    private bool DelayNotices => loading || (PitLeaderboardUI.Current != null && PitLeaderboardUI.Current.HasOpenPanel);

    private IEnumerator ShowNotices()
    {
        showing = true;
        var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        while (notices.Count > 0)
        {
            while (DelayNotices) yield return null;
            string id = notices.Dequeue();
            if (PlayerPrefs.GetInt("Settings.Achievements",1) == 0) continue;
            var border = Rect(transform,"Achievement unlocked",Vector2.zero,new Vector2(265,62));
            border.anchorMin = border.anchorMax = new Vector2(Screen.safeArea.xMin / Screen.width,Screen.safeArea.yMax / Screen.height);
            border.pivot = new Vector2(0,1); border.anchoredPosition = new Vector2(8,-8);
            border.gameObject.AddComponent<Image>().color = new Color(.2f,.85f,.95f);
            var card = Rect(border,"Card",Vector2.zero,new Vector2(261,58));
            card.gameObject.AddComponent<Image>().color = new Color(.035f,.09f,.17f);
            var plate = Rect(card,"Portrait well",new Vector2(-102,0),new Vector2(48,48));
            plate.gameObject.AddComponent<Image>().color = new Color(.075f,.18f,.28f);
            var icon = Rect(plate,id,Vector2.zero,Vector2.one*38).gameObject.AddComponent<Image>();
            bool creatorAchievement = id == CreatorDiscovery.AchievementId;
            bool creatorProgress = id.StartsWith("CreatorSeen|");
            icon.sprite = creatorAchievement || creatorProgress ? assets.medal : assets.Marble(id); icon.preserveAspect = true;
            var caption = Label(card,creatorProgress ? "CREATOR FOUND" : "ACHIEVEMENT UNLOCKED",new Vector2(27,12),new Vector2(195,18),12);
            caption.font = assets.noticeFont;
            caption.alignment = TextAlignmentOptions.Left;
            caption.color = new Color(1f,.83f,.36f);
            string name;
            if (creatorAchievement) name = CreatorDiscovery.Title;
            else if (creatorProgress)
            {
                string[] parts = id.Split('|');
                int index;
                name = parts.Length == 3 && int.TryParse(parts[1], out index) && index >= 0 && index < CreatorDiscovery.Ids.Length
                    ? CreatorDiscovery.Ids[index] + " (" + parts[2] + "/5)" : "CREATOR FOUND";
            }
            else
            {
                int index = System.Array.IndexOf(MarbleRewards.Marbles,id);
                name = index >= 0 ? MarbleRewards.Titles[index] : id;
            }
            var title = Label(card,name,new Vector2(27,-9),new Vector2(195,26),20);
            title.font = assets.noticeFont;
            title.alignment = TextAlignmentOptions.Left;
            title.enableAutoSizing = true;
            title.fontSizeMin = 10;
            title.fontSizeMax = 20;

            var group = border.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            yield return AnimateNotice(border,group);
            Destroy(border.gameObject);
        }
        showing = false;
    }
    private IEnumerator AnimateNotice(RectTransform rect, CanvasGroup group)
    {
        const float enter = .32f, hold = 5f, exit = .55f;
        Vector2 rest = rect.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < enter + hold + exit && PlayerPrefs.GetInt("Settings.Achievements",1) == 1)
        {
            if (DelayNotices) { group.alpha = 0f; yield return null; continue; }
            float arrival = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / enter), 3f);
            float departure = Mathf.SmoothStep(0f,1f,(elapsed - enter - hold) / exit);
            rect.anchoredPosition = rest + Vector2.left * (36f * (1f - arrival) + 12f * departure);
            group.alpha = arrival * (1f - departure);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        group.alpha = 0f;
    }

    public static void RegisterOverGame(System.Action finished, System.Action loginRequested = null)
    {
        AccountScene.RegistrationFinished = finished;
        AccountScene.RegistrationLoginRequested = loginRequested;
        var host = Host();
        if (!host.loading) host.StartCoroutine(host.Transition("Register", true));
    }

    private static IEnumerator SaveBeforeScene(System.Action done)
    {
        yield return AccountCloud.Instance.Flush();
        done();
    }

    private IEnumerator Transition(string scene, bool additive = false)
    {
        loading = true;
        var panel = Rect(transform,"Loading screen",Vector2.zero,Vector2.zero);
        Fill(panel); panel.gameObject.AddComponent<Image>().color = new Color(.035f,.065f,.13f);
        string id = MarbleRewards.Selected;
        Texture2D atlas = null;
        RawImage art = null;
        int count = id == "Goldy" ? 45 : id == "Candy" || id == "Galaxy" ? 40 : 44;
        if (id.Length > 0) atlas = MarbleRewards.Art(id,false);
        TMP_Text loadingLabel = null;
        if (atlas != null)
        {
            var r = Rect(panel,id,Vector2.zero,Vector2.zero);
            art = r.gameObject.AddComponent<RawImage>(); art.texture = atlas;
            var fit = r.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 16f/9f; fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            art.uvRect = new Rect(0,5f/6f,1f/8f,1f/6f);
        }
        else
        {
            var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
            var visuals = assets.marbles;
            panel.gameObject.AddComponent<FallingMarblesBackground>().Initialize(System.Array.ConvertAll(visuals,v=>v.firstFrame),199);
            loadingLabel = Label(panel, "LOADING.", Vector2.zero, new Vector2(220, 40), 22);
            loadingLabel.font = assets.noticeFont;
        }
        float start = Time.realtimeSinceStartup;
        yield return null;
        Time.timeScale = 1f;
        bool saved = false;
        if (AccountCloud.Instance != null) AccountCloud.Instance.StartCoroutine(SaveBeforeScene(() => saved = true));
        else saved = true;
        var op = SceneManager.LoadSceneAsync(scene, additive ? LoadSceneMode.Additive : LoadSceneMode.Single);
        op.allowSceneActivation = false;
        while (!op.isDone)
        {
            float elapsed = Time.realtimeSinceStartup-start;
            if (loadingLabel != null) loadingLabel.text = "LOADING" + new string('.', 1 + Mathf.FloorToInt(elapsed / .4f) % 3);
            if (art != null)
            {
                int frame = Mathf.FloorToInt(elapsed/.08f)%count;
                art.uvRect = new Rect(frame%8/8f,(5-frame/8)/6f,1f/8f,1f/6f);
            }
            if (elapsed >= 1.25f && saved) op.allowSceneActivation = true;
            yield return null;
        }
        Destroy(panel.gameObject);
        if (atlas != null) Destroy(atlas);
        loading = false;
    }
}
