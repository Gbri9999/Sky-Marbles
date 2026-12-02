using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PitLeaderboardUI : MonoBehaviour
{
    public static PitLeaderboardUI Current { get; private set; }
    private RectTransform root;
    private TMP_FontAsset font;
    private PitLeaderboardClient client;
    private PitLeaderboardAssets assets;
    private RectTransform modal;
    public bool HasOpenPanel => modal != null;
    private GameManager manager;
    private TMP_Text meters;
    private Button trophyButton, medalButton;
    private readonly System.Collections.Generic.List<Texture2D> previews = new System.Collections.Generic.List<Texture2D>();
    private PlayMenu homePlayMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        CreateForScene(SceneManager.GetActiveScene());
    }
    private static void OnScene(Scene scene, LoadSceneMode mode) => CreateForScene(scene);
    private static void CreateForScene(Scene scene)
    {
        if (scene.name != "Home" && scene.name != "Main") return;
        if (FindAnyObjectByType<PitLeaderboardUI>() == null) new GameObject("The Pit Leaderboards").AddComponent<PitLeaderboardUI>();
    }
    private void Start()
    {
        Current = this;
        assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        client = gameObject.AddComponent<PitLeaderboardClient>();
        client.assets = assets;
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            if (text.font != null && !text.font.name.Contains("Liberation")) { font = text.font; break; }
        if (font == null) font = TMP_Settings.defaultFontAsset;
        GameObject canvasObject = new GameObject("Pit Leaderboard Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 480);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = canvasObject.GetComponent<RectTransform>();
        if (SceneManager.GetActiveScene().name == "Home")
        {
            homePlayMenu = FindAnyObjectByType<PlayMenu>();
            Button trophy = Button(root, "", new Vector2(0, 0), new Vector2(52, 52), OpenBoard);
            medalButton = Button(root, "", Vector2.zero, new Vector2(52,52), OpenAchievements);
            var medalRect = (RectTransform)medalButton.transform;
            medalRect.anchorMin = medalRect.anchorMax = new Vector2(0,1);
            medalRect.anchoredPosition = new Vector2(40,-98);
            var medal = Rect(medalRect,"Medal",Vector2.zero,new Vector2(36,36)).gameObject.AddComponent<Image>();
            medal.sprite = assets.medal;
            medal.preserveAspect = true;
            medal.raycastTarget = false;
            trophyButton = trophy;
            RectTransform rect = (RectTransform)trophy.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.anchoredPosition = new Vector2(40, -40);
            if (assets != null && assets.trophy != null)
            {
                RectTransform icon = Rect(trophy.transform, "Trophy", Vector2.zero, new Vector2(34, 34));
                Image image = icon.gameObject.AddComponent<Image>(); image.sprite = assets.trophy; image.preserveAspect = true; image.raycastTarget = false;
            }
            else trophy.GetComponentInChildren<TMP_Text>().text = "TOP";
        }
        else
        {
            manager = FindAnyObjectByType<GameManager>();
            meters = Text(root, "0 m", Vector2.zero, new Vector2(240, 40), 25);
            RectTransform rect = meters.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f); rect.anchoredPosition = new Vector2(0, 28);
        }
        StartCoroutine(client.SubmitPending());
    }
    private void Update()
    {
        if (modal != null) FitModal();
        if (meters != null && manager != null) meters.text = manager.PitMeters + " m";
        if (trophyButton != null)
        {
            bool visible = homePlayMenu == null || !homePlayMenu.IsWorldSelectionOpen;
            medalButton.gameObject.SetActive(visible);
            if (trophyButton.gameObject.activeSelf != visible) trophyButton.gameObject.SetActive(visible);
        }
    }
    private void OnDestroy() { ReleasePreviews(); if (Current == this) Current = null; }

    private void OpenAchievements()
    {
        if (modal != null) return;
        modal = Panel("ACHIEVEMENTS");
        Button(modal,"< BACK",new Vector2(-280,-178),new Vector2(150,44),Close);
        var viewport = Rect(modal,"Achievement list",new Vector2(0,-13),new Vector2(690,262));
        viewport.gameObject.AddComponent<RectMask2D>();
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = viewport;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var content = Rect(viewport,"Rewards",Vector2.zero,new Vector2(690,MarbleRewards.AchievementTotal*68));
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f,1);
        scroll.content = content;
        for (int i=0;i<MarbleRewards.Marbles.Length;i++)
        {
            string id = MarbleRewards.Marbles[i];
            var row = Rect(content,id,new Vector2(0,-34-i*68),new Vector2(680,62));
            row.anchorMin = row.anchorMax = new Vector2(.5f,1);
            row.gameObject.AddComponent<Image>().color = new Color(.075f,.13f,.21f);
            var title = Text(row,MarbleRewards.Titles[i],new Vector2(-26,13),new Vector2(585,25),20);
            title.alignment = TextAlignmentOptions.Left;
            title.color = MarbleRewards.Has(id) ? Color.yellow : Color.gray;
            var sub = Text(row,MarbleRewards.Descriptions[i],new Vector2(-26,-13),new Vector2(585,22),15);
            sub.alignment = TextAlignmentOptions.Left;
            sub.color = new Color(1,1,1,.72f);
            var preview = Rect(row,"Loading preview",new Vector2(295,0),new Vector2(64,36)).gameObject.AddComponent<RawImage>();
            var tex = MarbleRewards.Art(id,true);
            previews.Add(tex);
            preview.texture = tex;
            preview.raycastTarget = false;
        }
        var creatorRow = Rect(content,"Creators",new Vector2(0,-34-MarbleRewards.Marbles.Length*68),new Vector2(680,62));
        creatorRow.anchorMin = creatorRow.anchorMax = new Vector2(.5f,1);
        creatorRow.gameObject.AddComponent<Image>().color = new Color(.075f,.13f,.21f);
        var creatorTitle = Text(creatorRow,CreatorDiscovery.Title,new Vector2(-26,13),new Vector2(585,25),18);
        creatorTitle.alignment = TextAlignmentOptions.Left;
        creatorTitle.color = CreatorDiscovery.Complete ? Color.yellow : Color.gray;
        creatorTitle.enableAutoSizing = true; creatorTitle.fontSizeMin = 11; creatorTitle.fontSizeMax = 18;
        var creatorDescription = Text(creatorRow,"Find all the creators in the game. ("+CreatorDiscovery.Count+"/5)",new Vector2(-26,-13),new Vector2(585,22),15);
        creatorDescription.alignment = TextAlignmentOptions.Left; creatorDescription.color = new Color(1,1,1,.72f);
        // Draw the lock with simple UI shapes so it remains legible at mobile sizes.
        Color lockColor = CreatorDiscovery.Complete ? new Color(1f,.82f,.34f) : new Color(.5f,.53f,.58f);
        var lockBody = Rect(creatorRow,"Reward lock",new Vector2(295,13),new Vector2(16,12)).gameObject.AddComponent<Image>();
        lockBody.color = lockColor; lockBody.raycastTarget = false;
        var lockTop = Rect(creatorRow,"Lock shackle",new Vector2(CreatorDiscovery.Complete ? 300 : 295,22),new Vector2(9,4)).gameObject.AddComponent<Image>();
        lockTop.color = lockColor; lockTop.raycastTarget = false;
        var lockSide = Rect(creatorRow,"Lock side",new Vector2(CreatorDiscovery.Complete ? 304 : 290,19),new Vector2(3,7)).gameObject.AddComponent<Image>();
        lockSide.color = lockColor; lockSide.raycastTarget = false;
        var creatorIcon = Rect(creatorRow,"Creator marble reward",new Vector2(295,-12),new Vector2(28,28)).gameObject.AddComponent<Image>();
        creatorIcon.sprite = assets != null ? assets.Marble("Creator") : null; creatorIcon.preserveAspect = true; creatorIcon.raycastTarget = false;
        creatorIcon.color = CreatorDiscovery.Complete ? Color.white : new Color(.45f,.45f,.45f,1f);
    }

    private void ReleasePreviews()
    {
        foreach (var tex in previews) if (tex != null) Destroy(tex);
        previews.Clear();
    }

    private void OpenBoard()
    {
        if (modal != null) return;
        modal = Panel("THE PIT  /  TOP 100");
        Text(modal, "Finish first for a chance to win $20.", new Vector2(76, -178), new Vector2(470, 38), 17);
        TMP_Text status = Text(modal, "Loading...", new Vector2(0, 30), new Vector2(650, 60), 19);
        StartCoroutine(LoadBoard(status));
    }
    private IEnumerator LoadBoard(TMP_Text status)
    {
        RectTransform board = modal;
        bool synced = false;
        yield return client.SubmitPending(ok => synced = ok);
        if (status == null || modal != board) yield break;
        yield return client.Load(scores =>
        {
            if (status == null || modal != board) return;
            if (scores == null) { status.text = client.Error; return; }
            if (scores.Length == 0) { status.text = synced ? "No records yet. Make the first bounce!" : "Record pending. Check your connection and retry."; return; }
            Destroy(status.gameObject);
            RectTransform viewport = Rect(modal, "Score viewport", new Vector2(0, -24), new Vector2(690, 270));
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.viewport = viewport;
            RectTransform content = Rect(viewport, "Scores", Vector2.zero, new Vector2(690, scores.Length * 76));
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1); content.pivot = new Vector2(0.5f, 1);
            scroll.content = content; scroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < scores.Length; i++)
            {
                PitScore score = scores[i];
                RectTransform row = Rect(content, "Rank " + (i + 1), new Vector2(0, -37 - i * 76), new Vector2(674, 68));
                row.anchorMin = row.anchorMax = new Vector2(0.5f, 1);
                Image bg = row.gameObject.AddComponent<Image>(); bg.color = i == 0 ? new Color(0.15f, 0.19f, 0.27f) : i % 2 == 0 ? new Color(0.085f, 0.14f, 0.22f) : new Color(0.065f, 0.11f, 0.19f);
                Button profileButton = row.gameObject.AddComponent<Button>(); profileButton.targetGraphic = bg;
                string username = score.username;
                profileButton.onClick.AddListener(() => OpenPlayerProfile(username));
                Decor(row, "Rank accent", new Vector2(-329, 0), new Vector2(5, 56), i == 0 ? new Color(1f, 0.76f, 0.35f) : new Color(0.35f, 0.72f, 0.84f));
                Text(row, (i + 1).ToString(), new Vector2(-308, 0), new Vector2(44, 44), 20).color = i == 0 ? new Color(1, 0.8f, 0.4f) : Color.white;
                RectTransform marble = Rect(row, "Run marble", new Vector2(-250, 0), new Vector2(46, 46));
                Image image = marble.gameObject.AddComponent<Image>(); image.sprite = assets != null ? assets.Marble(score.marble) : null; image.preserveAspect = true; image.raycastTarget = false;
                UiSpriteAnimation.Attach(image, image.sprite);
                TMP_Text name = Text(row, score.username, new Vector2(-35, 0), new Vector2(345, 46), 23); name.alignment = TextAlignmentOptions.Left;
                TMP_Text distance = Text(row, score.meters + " m", new Vector2(225, 0), new Vector2(160, 46), 22); distance.alignment = TextAlignmentOptions.Right;
                Text(row, ">", new Vector2(318, 0), new Vector2(32, 42), 23).color = new Color(.65f,.87f,.96f);
            }
        });
    }
    private void OpenPlayerProfile(string username)
    {
        Close();
        modal = Panel("PLAYER PROFILE");
        RectTransform card = modal;
        Button(card, "< BACK", new Vector2(-280,-178), new Vector2(150,44), () => { Close(); OpenBoard(); });
        TMP_Text status = Text(card, "LOADING PROFILE...", new Vector2(0,15), new Vector2(620,45), 20);
        StartCoroutine(LoadPlayerProfile(username, card, status));
    }
    private IEnumerator LoadPlayerProfile(string username, RectTransform card, TMP_Text status)
    {
        PitPublicProfile profile = null;
        yield return client.LoadPublicProfile(username, result => profile = result);
        if (card == null || modal != card || status == null) yield break;
        if (profile == null) { status.text = client.Error; yield break; }
        Destroy(status.gameObject);
        RenderPlayerProfile(card, profile);
    }
    private void RenderPlayerProfile(RectTransform card, PitPublicProfile profile)
    {
        var playerName = Text(card, profile.username, new Vector2(0,105), new Vector2(520,35), 23);
        playerName.color = new Color(1f,.68f,.78f); playerName.enableAutoSizing = true; playerName.fontSizeMin = 14; playerName.fontSizeMax = 23;
        Text(card, "HIGH SCORE  " + profile.meters + " M    /    #" + profile.rank, new Vector2(0,70), new Vector2(570,32), 19);
        Text(card, "CHARMS USED:", new Vector2(0,35), new Vector2(300,24), 14).color = new Color(.65f,.87f,.96f);
        bool hasCharms = profile.charms != null && profile.charms.Length == 3;
        for (int i=0; i<3; i++)
        {
            var box = Rect(card, "Charm " + (i+1), new Vector2((i-1)*55,-4), new Vector2(46,46));
            box.gameObject.AddComponent<Image>().color = new Color(.025f,.04f,.09f);
            string id = hasCharms ? profile.charms[i] : null;
            Sprite sprite = assets != null && !string.IsNullOrEmpty(id) ? assets.Charm(id) : null;
            if (sprite != null)
            {
                var icon = Rect(box, "Icon", Vector2.zero, new Vector2(37,37)).gameObject.AddComponent<Image>();
                icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
                if (id == StoreProgress.Hamburger || id == StoreProgress.MoneyBag || id == StoreProgress.Cyclops || id == StoreProgress.Dash || id == StoreProgress.Shadow) UiSpriteAnimation.Attach(icon, sprite);
            }
            else Text(box, !hasCharms ? "?" : id == StoreProgress.DoubleJump ? "x2" : string.IsNullOrEmpty(id) ? "–" : "?", Vector2.zero, new Vector2(40,40), 18);
        }
        if (!hasCharms) Text(card, "NOT RECORDED FOR THIS SCORE", new Vector2(0,-37), new Vector2(440,20), 11).color = new Color(.65f,.87f,.96f);
        int total = profile.achievementTotal;
        bool hasProgress = total > 0 && profile.achievements >= 0 && profile.achievements <= total;
        Text(card, "PERCENTAGE COMPLETED", new Vector2(0,-64), new Vector2(420,24), 15).color = new Color(.65f,.87f,.96f);
        string completion = hasProgress ? Mathf.RoundToInt(100f * profile.achievements / total) + "%   /   " + profile.achievements + " / " + total + " ACHIEVEMENTS" : "PROGRESS NOT AVAILABLE";
        Text(card, completion, new Vector2(0,-91), new Vector2(450,26), 15);
        Decor(card, "Progress track", new Vector2(0,-117), new Vector2(300,14), new Color(.025f,.04f,.09f));
        if (hasProgress && profile.achievements > 0)
        {
            float width = 294f * profile.achievements / total;
            Decor(card, "Progress fill", new Vector2(-147f + width/2f,-117), new Vector2(width,8), new Color(.953f,.659f,.769f));
        }
    }
    private IEnumerator RecordConfetti(RectTransform card)
    {
        var pixels = new RectTransform[24];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = Rect(card, "Confetti", Vector2.zero, new Vector2(4, 6));
            var image = pixels[i].gameObject.AddComponent<Image>();
            image.color = i % 2 == 0 ? Color.yellow : Color.cyan;
            image.raycastTarget = false;
        }
        for (float t = 0; card != null && t < 1.1f; t += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < pixels.Length; i++)
                pixels[i].anchoredPosition = new Vector2((i - 11.5f) * 24 + Mathf.Sin(t * 8 + i) * 8, 138 - (110 + i % 5 * 17) * t * t);
            yield return null;
        }
        foreach (var pixel in pixels) if (pixel != null) Destroy(pixel.gameObject);
    }

    public void Record(int distance, string marble, string[] charms, Action finish)
    {
        PitLeaderboardData.SaveRecord(distance, marble, charms);
        modal = Panel("CONGRATULATIONS!");
        StartCoroutine(RecordConfetti(modal));
        Text(modal, "NEW PERSONAL BEST", new Vector2(0, 112), new Vector2(500, 24), 14).color = new Color(0.65f, 0.87f, 0.96f);
        Text(modal, distance + " m", new Vector2(0, 75), new Vector2(390, 50), 32).color = new Color(1, 0.8f, 0.42f);
        if (assets != null)
        {
            RectTransform portrait = Rect(modal, "Record marble", new Vector2(-220, 85), new Vector2(55, 55));
            Image icon = portrait.gameObject.AddComponent<Image>(); icon.sprite = assets.Marble(marble); icon.preserveAspect = true; icon.raycastTarget = false;
            UiSpriteAnimation.Attach(icon, icon.sprite);
        }
        bool signedIn = EmailAuthentication.CurrentSession != null;
        Text(modal, signedIn ? EmailAuthentication.Username : "SIGN IN TO SAVE YOUR RECORD ONLINE", new Vector2(0, 18), new Vector2(640,40), 19);
        var status = Text(modal, "Your run is saved on this device.", new Vector2(0,-33), new Vector2(640,36), 15);
        Button save = null;
        save = Button(modal, signedIn ? "SAVE RECORD" : "LOG IN", new Vector2(0,-86), new Vector2(330,44), () => {
            if (EmailAuthentication.CurrentSession != null) {save.interactable=false;StartCoroutine(SyncAndFinish(status,save,finish));}
            else OpenLogin(finish);
        });
        if (!signedIn)
        {
            Button(modal, "REGISTER", new Vector2(150,-155), new Vector2(250,44), () => OpenRegistration(finish));
            Button(modal, "LATER", new Vector2(-150,-155), new Vector2(250,44), () => {Close();finish();});
        }
        else Button(modal, "LATER", new Vector2(0,-155), new Vector2(250,44), () => {Close();finish();});
    }
    private GameObject loginCanvas;
    private void OpenLogin(Action finish)
    {
        if(loginCanvas != null)return;
        loginCanvas = new GameObject("Record Login Popup",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        loginCanvas.transform.SetParent(transform,false);
        loginCanvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;loginCanvas.GetComponent<Canvas>().sortingOrder=500;
        var scaler=loginCanvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(960,800);scaler.matchWidthOrHeight=.5f;
        AccountForm.Create(loginCanvas.transform,false,()=> {
            if(loginCanvas!=null)Destroy(loginCanvas);loginCanvas=null;
            StartCoroutine(FinishAccountRecord(finish));
        },()=>{Destroy(loginCanvas);loginCanvas=null;},()=>OpenRegistration(finish),null);
    }
    private void OpenRegistration(Action finish)
    {
        RewardOverlay.RegisterOverGame(()=> {
            if(this==null)return;
            if(loginCanvas!=null)Destroy(loginCanvas);loginCanvas=null;
            StartCoroutine(FinishAccountRecord(finish));
        }, () => { if(this!=null) OpenLogin(finish); });
    }
    private IEnumerator FinishAccountRecord(Action finish)
    {
        bool synced=false;yield return client.SubmitPending(ok=>synced=ok);
        if(modal==null)yield break;
        // Failed delivery stays pending and is retried on the next visit.
        Close();finish();
    }
    private IEnumerator SyncAndFinish(TMP_Text status, Button button, Action finish)
    {
        status.text = "Saving record...";
        bool synced = false;
        yield return client.SubmitPending(ok => synced = ok);
        if (modal == null) yield break;
        if (!synced)
        {
            status.text = client.Error;
            button.interactable = true;
            button.GetComponentInChildren<TMP_Text>().text = "CONTINUE OFFLINE";
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { Close(); finish(); });
            yield break;
        }
        Close(); finish();
    }
    private RectTransform Panel(string title)
    {
        RectTransform overlay = Rect(root, "Leaderboard overlay", Vector2.zero, Vector2.zero);
        Rect safeArea = Screen.safeArea;
        overlay.anchorMin = new Vector2(safeArea.xMin / Mathf.Max(1, Screen.width), safeArea.yMin / Mathf.Max(1, Screen.height));
        overlay.anchorMax = new Vector2(safeArea.xMax / Mathf.Max(1, Screen.width), safeArea.yMax / Mathf.Max(1, Screen.height));
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        Image shade = overlay.gameObject.AddComponent<Image>(); shade.color = new Color(0.008f, 0.014f, 0.035f, 0.97f);
        RectTransform card = Rect(overlay, "Leaderboard card", Vector2.zero, new Vector2(750, 420));
        Canvas.ForceUpdateCanvases();
        card.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(1f,(overlay.rect.width-12f)/750f,(overlay.rect.height-12f)/420f));
        Image bg = card.gameObject.AddComponent<Image>(); bg.color = new Color(0.035f, 0.07f, 0.13f, 1);
        Decor(card, "Top border", new Vector2(0, 204), new Vector2(730, 4), new Color(0.38f, 0.85f, 0.94f));
        Decor(card, "Bottom border", new Vector2(0, -204), new Vector2(730, 4), new Color(0.9f, 0.53f, 0.7f));
        Decor(card, "Left border", new Vector2(-365, 0), new Vector2(4, 404), new Color(0.19f, 0.32f, 0.44f));
        Decor(card, "Right border", new Vector2(365, 0), new Vector2(4, 404), new Color(0.19f, 0.32f, 0.44f));
        Decor(card, "Header panel", new Vector2(0, 160), new Vector2(722, 66), new Color(0.055f, 0.11f, 0.2f));
        TMP_Text heading = Text(card, title, new Vector2(0, 165), new Vector2(600, 40), 27);
        heading.color = new Color(1f, 0.9f, 0.75f);
        Decor(card, "Header accent", new Vector2(0, 127), new Vector2(210, 3), new Color(0.98f, 0.63f, 0.76f));
        if (title.StartsWith("THE PIT")) Button(card, "< BACK", new Vector2(-280, -178), new Vector2(150, 44), Close);
        return card;
    }
    private void FitModal()
    {
        var overlay = (RectTransform)modal.parent;
        Rect area = Screen.safeArea;
        overlay.anchorMin = new Vector2(area.xMin / Mathf.Max(1, Screen.width), area.yMin / Mathf.Max(1, Screen.height));
        overlay.anchorMax = new Vector2(area.xMax / Mathf.Max(1, Screen.width), area.yMax / Mathf.Max(1, Screen.height));
        modal.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(1f, (overlay.rect.width-12f)/750f, (overlay.rect.height-12f)/420f));
    }
    private void Decor(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        RectTransform rect = Rect(parent, name, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }
    private void Close() { ReleasePreviews(); if (modal != null) Destroy(modal.parent.gameObject); modal = null; }
    private RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); RectTransform rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }
    private TMP_Text Text(Transform parent, string value, Vector2 pos, Vector2 size, float fontSize)
    {
        RectTransform rect = Rect(parent, value, pos, size); TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.text = value; text.fontSize = fontSize; text.color = Color.white; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.richText = false; return text;
    }
    private Button Button(Transform parent, string label, Vector2 pos, Vector2 size, Action action)
    {
        RectTransform rect = Rect(parent, label, pos, size); Image image = rect.gameObject.AddComponent<Image>(); image.color = new Color(0.13f, 0.27f, 0.38f);
        Button button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(() => action());
        Text(rect, label, Vector2.zero, size - new Vector2(8, 4), 18); return button;
    }
    private TMP_InputField Input(Transform parent, string placeholder, Vector2 pos, int limit)
    {
        RectTransform rect = Rect(parent, placeholder, pos, new Vector2(560, 42)); Image image = rect.gameObject.AddComponent<Image>(); image.color = new Color(0.075f, 0.14f, 0.23f);
        TMP_InputField input = rect.gameObject.AddComponent<TMP_InputField>();
        TMP_Text text = Text(rect, "", Vector2.zero, new Vector2(530, 38), 18); text.alignment = TextAlignmentOptions.Left;
        TMP_Text hint = Text(rect, placeholder, Vector2.zero, new Vector2(530, 38), 18); hint.alignment = TextAlignmentOptions.Left; hint.color = new Color(0.6f, 0.7f, 0.8f);
        input.textViewport = rect; input.textComponent = (TextMeshProUGUI)text; input.placeholder = hint; input.characterLimit = limit; input.lineType = TMP_InputField.LineType.SingleLine;
        return input;
    }
}
