using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Home account shortcut and profile. Positions are in canvas units and the card fits the safe area.
public class HomeAccountProfile : MonoBehaviour
{
    private static readonly Color Ink = new Color(.065f,.105f,.19f), Deep = new Color(.035f,.065f,.13f), Cream = new Color(1,.945f,.839f), Cyan = new Color(.725f,.863f,.89f), Pink = new Color(.953f,.659f,.769f);
    private RectTransform safe, card, shortcutGroup;
    private Image shortcutMarble;
    private string shownMarble;
    private GameObject overlay, form;
    private TMP_Text nameLabel, scoreLabel, profileName, editStatus, charmsStatus, accountStatus;
    private Image[] charmIcons;
    private TMP_Text[] charmPlaceholders;
    private TMP_InputField editName;
    private Button editButton;
    private bool editingName, savingName, signingOut;
    private TMP_FontAsset font;
    private string displayedUser;
    private Rect lastSafeArea;
    private Vector2Int lastScreen;

    private void Start()
    {
        font = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets")?.noticeFont ?? TMP_Settings.defaultFontAsset;
        safe = Rect(transform, "Account Safe Area", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        shortcutGroup = Rect(safe, "Profile Shortcut Group", Vector2.zero, Vector2.zero, new Vector2(8,8), new Vector2(140,128));
        shortcutGroup.pivot = Vector2.zero;
        var shortcut = Rect(shortcutGroup, "Account Shortcut", Vector2.zero, Vector2.zero, new Vector2(70,40), new Vector2(90,76));
        var bg = shortcut.gameObject.AddComponent<Image>(); bg.color = Deep;
        var button = shortcut.gameObject.AddComponent<Button>(); button.targetGraphic = bg; button.onClick.AddListener(Open);
        var accent = Rect(shortcut, "Button Accent", new Vector2(0,0), new Vector2(1,0), new Vector2(0,2), new Vector2(0,4));
        accent.gameObject.AddComponent<Image>().color = Cyan;
        var imageRect = Rect(shortcut, "Selected Marble", new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0,7), new Vector2(46,46));
        shortcutMarble = imageRect.gameObject.AddComponent<Image>(); shortcutMarble.preserveAspect = true; shortcutMarble.raycastTarget = false;
        Text(shortcut, "PROFILE", 10, TextAlignmentOptions.Center, new Vector2(0,-28), new Vector2(82,15)).color = Cyan;
        nameLabel = Text(shortcutGroup, "", 15, TextAlignmentOptions.Center, new Vector2(70,101), new Vector2(138,28));
        nameLabel.rectTransform.anchorMin = nameLabel.rectTransform.anchorMax = Vector2.zero;
        nameLabel.enableAutoSizing = true; nameLabel.fontSizeMin = 9; nameLabel.fontSizeMax = 15;
        RefreshMarble();
        RefreshSafeArea(); RefreshName();
    }
    private void Update()
    {
        if (lastSafeArea != Screen.safeArea || lastScreen.x != Screen.width || lastScreen.y != Screen.height) RefreshSafeArea();
        string current = EmailAuthentication.CurrentSession == null ? "" : EmailAuthentication.Username;
        if (current != displayedUser) RefreshName();
        if (shownMarble != PitLeaderboardData.SelectedMarble()) RefreshMarble();
        if (card != null) FitCard();
    }
    private void RefreshSafeArea()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        lastSafeArea = Screen.safeArea; lastScreen = new Vector2Int(Screen.width, Screen.height);
        safe.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
        safe.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        Canvas.ForceUpdateCanvases();
        shortcutGroup.localScale = Vector3.one * Mathf.Clamp(Mathf.Min(safe.rect.width / 460f, safe.rect.height / 330f), .55f, 1f);
    }
    private void RefreshMarble()
    {
        shownMarble = PitLeaderboardData.SelectedMarble();
        var previous = shortcutMarble.GetComponent<UiSpriteAnimation>();
        if (previous != null) Destroy(previous);
        var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        shortcutMarble.sprite = assets != null ? assets.Marble(shownMarble) : null;
        if (shortcutMarble.sprite != null) UiSpriteAnimation.Attach(shortcutMarble, shortcutMarble.sprite);
    }
    private void RefreshName()
    {
        displayedUser = EmailAuthentication.CurrentSession == null ? "" : EmailAuthentication.Username;
        nameLabel.text = displayedUser;
    }
    private void Open()
    {
        if (EmailAuthentication.CurrentSession == null) ShowForm(false);
        else ShowProfile();
    }
    private void Close()
    {
        if (savingName || signingOut) return;
        if (overlay != null) Destroy(overlay);
        if (form != null) Destroy(form);
        overlay = form = null; card = null; editingName = false;
        RefreshName();
    }
    private void ShowForm(bool registration)
    {
        Close();
        var account = AccountForm.Create(safe, registration, () => { Close(); ShowProfile(); }, Close,
            () => ShowForm(true), () => ShowForm(false));
        form = account.gameObject; form.transform.SetAsLastSibling();
    }
    private void ShowProfile()
    {
        Close();
        var root = Rect(safe, "Profile Overlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        overlay = root.gameObject; root.gameObject.AddComponent<Image>().color = new Color(.015f,.03f,.08f,.9f);
        card = Rect(root, "Profile Card", new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero, new Vector2(560,620));
        card.gameObject.AddComponent<Image>().color = Cyan;
        var inside = Rect(card, "Interior", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6,-6)); inside.gameObject.AddComponent<Image>().color = Ink;
        Text(inside, "YOUR PROFILE", 28, TextAlignmentOptions.Center, new Vector2(0,260), new Vector2(440,44));
        profileName = Text(inside, EmailAuthentication.Username, 22, TextAlignmentOptions.Center, new Vector2(-20,216), new Vector2(350,38));
        profileName.color = Pink; profileName.enableAutoSizing = true; profileName.fontSizeMin = 12; profileName.fontSizeMax = 22;
        var pencil = Rect(inside, "Edit username", new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(193,216), new Vector2(48,42));
        var pencilBg = pencil.gameObject.AddComponent<Image>(); pencilBg.color = Deep;
        editButton = pencil.gameObject.AddComponent<Button>(); editButton.targetGraphic = pencilBg; editButton.onClick.AddListener(ToggleEdit);
        // A small pixel pencil remains legible with the game's pixel font.
        var shaft = Rect(pencil, "Pencil", new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero, new Vector2(5,22));
        shaft.localRotation = Quaternion.Euler(0,0,-45); shaft.gameObject.AddComponent<Image>().color = Pink;
        editStatus = Text(inside, "", 12, TextAlignmentOptions.Center, new Vector2(0,192), new Vector2(470,25));
        editStatus.enableAutoSizing = true; editStatus.fontSizeMin = 8; editStatus.fontSizeMax = 12; editStatus.color = Cyan;
        Text(inside, "GLOBAL COINS   " + PlayerPrefs.GetInt(StoreProgress.Coins, 0), 19, TextAlignmentOptions.Center, new Vector2(0,163), new Vector2(480,36));
        scoreLabel = Text(inside, "LOADING RANKING...", 17, TextAlignmentOptions.Center, new Vector2(0,123), new Vector2(490,36));
        Text(inside, "CHARMS USED:", 13, TextAlignmentOptions.Center, new Vector2(0,89), new Vector2(300,24)).color = Cyan;
        charmIcons = new Image[3]; charmPlaceholders = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            var box = Rect(inside, "Charm " + (i + 1), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2((i-1)*56,52), new Vector2(48,48));
            box.gameObject.AddComponent<Image>().color = Deep;
            var icon = Rect(box, "Icon", new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero, new Vector2(38,38));
            charmIcons[i] = icon.gameObject.AddComponent<Image>(); charmIcons[i].preserveAspect = true; charmIcons[i].raycastTarget = false;
            charmPlaceholders[i] = Text(box, "?", 19, TextAlignmentOptions.Center, Vector2.zero, new Vector2(42,42));
            charmIcons[i].gameObject.SetActive(false);
        }
        charmsStatus = Text(inside, "", 10, TextAlignmentOptions.Center, new Vector2(0,17), new Vector2(370,18));
        charmsStatus.color = Cyan;
        int unlocked = MarbleRewards.AchievementCount;
        int total = MarbleRewards.AchievementTotal;
        float fraction = total > 0 ? (float)unlocked / total : 0f;
        Text(inside, "PERCENTAGE COMPLETED", 18, TextAlignmentOptions.Center, new Vector2(0,-12), new Vector2(460,30)).color = Cyan;
        Text(inside, Mathf.RoundToInt(fraction * 100f) + "%", 28, TextAlignmentOptions.Center, new Vector2(0,-48), new Vector2(200,36)).color = Cream;
        var track = Rect(inside, "Achievement progress", new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0,-81), new Vector2(390,20));
        track.gameObject.AddComponent<Image>().color = Deep;
        var fill = Rect(track, "Completed", new Vector2(0,0), new Vector2(fraction,1), Vector2.zero, Vector2.zero);
        fill.offsetMin = new Vector2(3,3); fill.offsetMax = new Vector2(-3,-3);
        fill.gameObject.AddComponent<Image>().color = Pink;
        if (unlocked == 0) fill.gameObject.SetActive(false);
        Text(inside, unlocked + " / " + total + " ACHIEVEMENTS", 14, TextAlignmentOptions.Center, new Vector2(0,-109), new Vector2(410,24)).color = Cyan;
        accountStatus = Text(inside, "", 12, TextAlignmentOptions.Center, new Vector2(0,-140), new Vector2(470,24));
        accountStatus.color = Cyan; accountStatus.enableAutoSizing = true; accountStatus.fontSizeMin = 8; accountStatus.fontSizeMax = 12;
        MakeButton(inside, "SIGN OUT", new Vector2(0,-175), new Color(.62f,.16f,.20f), () => { if (!savingName && !signingOut) StartCoroutine(SignOut()); });
        MakeButton(inside, "CLOSE", new Vector2(0,-235), new Color(.12f,.36f,.58f), Close);
        root.SetAsLastSibling(); FitCard(); StartCoroutine(LoadRanking());
    }
    private IEnumerator SignOut()
    {
        signingOut=true; accountStatus.text="SAVING ONLINE BEFORE SIGNING OUT...";
        bool success=false;
        yield return AccountCloud.Instance.SignOut(result => success=result);
        signingOut=false;
        if (success) Close();
        else if (accountStatus != null) accountStatus.text=AccountCloud.Instance.Status;
    }
    private void ToggleEdit()
    {
        if (savingName || signingOut) return;
        if (editingName) { StartCoroutine(SaveName()); return; }
        editingName = true; editStatus.text = "ENTER A USERNAME, THEN TAP THE PENCIL TO SAVE";
        profileName.gameObject.SetActive(false);
        var r = Rect(profileName.transform.parent, "Username input", new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-20,216), new Vector2(350,40));
        r.gameObject.AddComponent<Image>().color = Deep;
        editName = r.gameObject.AddComponent<TMP_InputField>();
        var viewport = Rect(r, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14,-4));
        viewport.gameObject.AddComponent<RectMask2D>(); editName.textViewport = viewport;
        var value = Text(viewport, "", 20, TextAlignmentOptions.Center, Vector2.zero, new Vector2(330,36));
        value.richText = false; editName.textComponent = (TextMeshProUGUI)value;
        editName.characterLimit = 14; editName.lineType = TMP_InputField.LineType.SingleLine;
        editName.text = EmailAuthentication.Username; editName.ActivateInputField();
    }
    [System.Serializable] private class RenameRequest { public string username; }
    [System.Serializable] private class RenameResponse { public string username; }
    private IEnumerator SaveName()
    {
        string desired = editName.text.Trim();
        if (desired.Length == 0) { editStatus.text = "ENTER A USERNAME"; yield break; }
        savingName = true; editButton.interactable = false; editStatus.text = "SAVING...";
        bool authenticated = false; yield return EmailAuthentication.EnsureSession(ok => authenticated = ok);
        string json = null, error = "SIGN IN AGAIN";
        if (authenticated) yield return EmailAuthentication.AccountRequest("/account/rename", JsonUtility.ToJson(new RenameRequest { username = desired }), EmailAuthentication.CurrentSession.access_token, (result, message) => { json = result; error = message; });
        if (editStatus != null)
        {
            RenameResponse response = null;
            if (json != null) { try { response = JsonUtility.FromJson<RenameResponse>(json); } catch { } }
            if (response != null && !string.IsNullOrEmpty(response.username))
            {
                EmailAuthentication.SetUsername(response.username); RefreshName(); profileName.text = response.username;
                Destroy(editName.gameObject); editName = null; editingName = false; profileName.gameObject.SetActive(true); editStatus.text = "USERNAME UPDATED";
            }
            else editStatus.text = string.IsNullOrEmpty(error) ? "COULD NOT UPDATE USERNAME" : error;
            editButton.interactable = true;
        }
        savingName = false;
    }
    [System.Serializable] private class Ranking { public int rank; public int meters; public string[] charms; }
    private IEnumerator LoadRanking()
    {
        var client = gameObject.AddComponent<PitLeaderboardClient>(); client.assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        yield return client.SubmitPending();
        bool authenticated = false;
        yield return EmailAuthentication.EnsureSession(ok => authenticated = ok);
        string result = null;
        if (authenticated) yield return EmailAuthentication.AccountRequest("/account/ranking", "{}", EmailAuthentication.CurrentSession.access_token, (json, error) => result = json);
        if (scoreLabel != null)
        {
            Ranking ranking = null;
            if (result != null) { try { ranking = JsonUtility.FromJson<Ranking>(result); } catch { } }
            scoreLabel.text = ranking == null ? "RANKING UNAVAILABLE" : ranking.rank > 0
                ? "HIGH SCORE  " + ranking.meters + " M    •    #" + ranking.rank : "NO ONLINE SCORE YET";
            ShowCharms(ranking != null && ranking.rank > 0 ? ranking.charms : null,
                ranking == null ? "UNAVAILABLE" : ranking.rank == 0 ? "NO RECORD YET" : "NOT RECORDED FOR THIS SCORE");
        }
        Destroy(client);
    }
    private void ShowCharms(string[] charms, string unavailable)
    {
        bool known = charms != null && charms.Length == 3;
        charmsStatus.text = known ? "" : unavailable;
        var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        for (int i = 0; i < 3; i++)
        {
            string id = known ? charms[i] : null;
            var icon = charmIcons[i];
            var previous = icon.GetComponent<UiSpriteAnimation>();
            if (previous != null) { previous.enabled = false; Destroy(previous); }
            icon.sprite = assets != null && !string.IsNullOrEmpty(id) ? assets.Charm(id) : null;
            icon.gameObject.SetActive(icon.sprite != null);
            charmPlaceholders[i].text = !known ? "?" : id == StoreProgress.DoubleJump ? "x2" : string.IsNullOrEmpty(id) ? "–" : icon.sprite == null ? "?" : "";
            if (icon.sprite != null && (id == StoreProgress.Hamburger || id == StoreProgress.MoneyBag || id == StoreProgress.Cyclops || id == StoreProgress.Dash || id == StoreProgress.Shadow))
                UiSpriteAnimation.Attach(icon, icon.sprite);
        }
    }
    private void FitCard()
    {
        var area = ((RectTransform)overlay.transform).rect;
        card.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(1f, (area.width-16)/560f, (area.height-16)/620f));
    }
    private void MakeButton(Transform parent, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction action)
    {
        var r = Rect(parent, label, new Vector2(.5f,.5f), new Vector2(.5f,.5f), pos, new Vector2(250,42));
        var image = r.gameObject.AddComponent<Image>(); image.color = color;
        var button = r.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        Text(r,label,16,TextAlignmentOptions.Center,Vector2.zero,new Vector2(240,40));
    }
    private TMP_Text Text(Transform parent, string value, float size, TextAlignmentOptions alignment, Vector2 pos, Vector2 dimensions)
    {
        var r = Rect(parent, "Label", new Vector2(.5f,.5f), new Vector2(.5f,.5f), pos, dimensions);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>(); t.font=font; t.text=value; t.fontSize=size; t.color=Cream; t.alignment=alignment; t.raycastTarget=false; return t;
    }
    private static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max,Vector2 pos,Vector2 size)
    {
        var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false); r.anchorMin=min; r.anchorMax=max; r.anchoredPosition=pos; r.sizeDelta=size; return r;
    }
}
