using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RunGuide : MonoBehaviour
{
    public const string MenuKey = "Tutorial.Home.v1";
    private PlayerController player;
    private TuffyController tuffy;
    private RectTransform card;
    private TMP_Text message;
    private RectTransform skip;
    private Image portrait;
    private SpriteRenderer face;
    private SceneAudioManager music;
    private bool chasing;
    private float introUntil, nextPulse;

    private static TMP_Text PixelText(RectTransform parent, string words, Vector2 size, int fontSize)
    {
        var text = RewardOverlay.Label(parent, words, Vector2.zero, size, fontSize);
        var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        if (assets != null && assets.noticeFont != null) text.font = assets.noticeFont;
        return text;
    }

    public void Initialize(PlayerController owner, CanvasGroup warning)
    {
        player = owner;
        music = FindAnyObjectByType<SceneAudioManager>();
        tuffy = FindAnyObjectByType<TuffyController>();
        card = RewardOverlay.Rect(warning.GetComponentInParent<Canvas>().transform, "Bounce guide", Vector2.zero, new Vector2(340, 48));
        card.anchorMin = card.anchorMax = new Vector2(.5f, 1f);
        card.pivot = new Vector2(.5f, 1f);
        card.anchoredPosition = new Vector2(0,-52);
        card.gameObject.AddComponent<Image>().color = new Color(.06f,.10f,.19f,.95f);
        card.GetComponent<Image>().raycastTarget = false;
        message = PixelText(card, "", new Vector2(320,44), 14);
        portrait = RewardOverlay.Rect(card, "Tuffy", new Vector2(-140,0), new Vector2(40,40)).gameObject.AddComponent<Image>();
        portrait.preserveAspect = true;
        portrait.raycastTarget = false;
        if (tuffy != null) face = tuffy.GetComponent<SpriteRenderer>();
        portrait.enabled = false;
        var pause = warning.GetComponentInParent<Canvas>().transform.Find("Pause Button") as RectTransform;
        if (!owner.ControlsReady && pause != null)
        {
            skip = RewardOverlay.Rect(pause, "Skip tutorial", new Vector2(0,-6), new Vector2(120,40));
            skip.anchorMin = skip.anchorMax = new Vector2(1,0);
            skip.pivot = new Vector2(1,1);
            skip.gameObject.AddComponent<Image>().color = new Color(.18f,.24f,.36f);
            skip.gameObject.AddComponent<Button>().onClick.AddListener(owner.SkipTutorial);
            PixelText(skip, "SKIP TUTORIAL", skip.sizeDelta, 13);
        }
    }

    private void Update()
    {
        if (skip != null) skip.gameObject.SetActive(player != null && !player.ControlsReady && !player.manager.isGameOver && Time.timeScale > 0f);
        if (player == null || player.manager.isGameOver || Time.timeScale == 0f)
        {
            music?.SetChaseIntensity(0f);
            card.gameObject.SetActive(false);
            return;
        }
        card.gameObject.SetActive(true);
        bool mobile = MobileControls.IsMobile;
        switch (player.Lesson)
        {
            case 1: message.text = mobile ? "Drag the stick to move sideways." : "Move sideways with A / D or the arrows."; return;
            case 2: message.text = mobile ? "Tap JUMP as you land!" : "Press SPACE as you land to jump!"; return;
            case 3: message.text = mobile ? "Swipe down in midair. Land for a power bounce!" : "Press S or DOWN in midair. Land for a power bounce!"; return;
        }
        if (!player.alreadyJumped || tuffy == null) { card.gameObject.SetActive(false); return; }
        if (!chasing)
        {
            chasing = true;
            introUntil = Time.time + 2.8f;
            player.manager.PlayChaseWarning();
            nextPulse = introUntil;
        }
        float gap = player.transform.position.y - tuffy.transform.position.y;
        music?.SetChaseIntensity(1f - Mathf.Clamp01(gap / 11f));
        bool intro = Time.time < introUntil;
        if (!intro && gap > 11f) { card.gameObject.SetActive(false); return; }
        if (face != null) { portrait.sprite = face.sprite; portrait.enabled = true; }
        portrait.rectTransform.anchoredPosition = new Vector2(-140 + (intro ? -18f * Mathf.Clamp01((introUntil - Time.time) / 2.8f) : 0), Mathf.Round(Mathf.Sin(Time.time * 10) * 3));
        message.rectTransform.anchoredPosition = new Vector2(19,0);
        message.text = intro ? "Tuffy is chasing you! Keep climbing!" : "TUFFY IS CLOSE!";
        if (Time.time >= nextPulse)
        {
            player.manager.PlayChaseWarning();
            nextPulse = Time.time + Mathf.Lerp(.85f, 2.8f, Mathf.Clamp01(gap / 11f));
        }
    }

    private static void AddBadge(GameObject button)
    {
        if (button == null) return;
        RectTransform badge = RewardOverlay.Rect(button.transform, "Notification", Vector2.zero, new Vector2(26,26));
        badge.anchorMin = badge.anchorMax = new Vector2(1,.85f);
        var bg = badge.gameObject.AddComponent<Image>();
        bg.color = new Color(.8f,.17f,.32f);
        bg.raycastTarget = false;
        PixelText(badge,"!",new Vector2(26,26),20);
    }

    public static void SetupHome(Canvas canvas)
    {
        if (StoreProgress.CanBuySomething()) AddBadge(GameObject.Find("Shop"));
        if (PlayerPrefs.HasKey(StoreProgress.NewLockerItem)) AddBadge(GameObject.Find("Locker"));
        if (!PlayerPrefs.HasKey(PlayerController.LessonKey)) return;
        string[] pages = {
            "PLAY opens The Pit and Sandbox. Climb for records in The Pit; experiment freely in Sandbox.",
            "SHOP trades coins for marbles and charms. Look for ! when you can afford something.",
            "LOCKER lets you equip a marble, choose charms and change your loading screen.",
            "The trophy opens the global leaderboard. First place gives you a chance to win $20.",
            "The medal shows achievements. Open settings in the upper right to adjust the game."
        };
        int page = PlayerPrefs.GetInt(MenuKey, 0);
        if (page >= pages.Length) return;
        var overlay = RewardOverlay.Rect(canvas.transform, "Home guide", Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlay.gameObject.AddComponent<Image>().color = new Color(0,0,0,.55f);
        var panel = RewardOverlay.Rect(overlay,"Guide",Vector2.zero,new Vector2(390,160));
        panel.gameObject.AddComponent<Image>().color = new Color(.07f,.13f,.23f);
        var copy = PixelText(panel,pages[page],new Vector2(360,85),17);
        copy.rectTransform.anchoredPosition = new Vector2(0,20);
        var button = RewardOverlay.Rect(panel,"Next",new Vector2(0,-49),new Vector2(124,38));
        button.gameObject.AddComponent<Image>().color = new Color(.23f,.36f,.48f);
        var caption = PixelText(button,"NEXT >",new Vector2(120,38),16);
        button.gameObject.AddComponent<Button>().onClick.AddListener(() => {
            PlayerPrefs.SetInt(MenuKey, ++page);
            ProgressBackup.Save();
            if (page == pages.Length) Destroy(overlay.gameObject);
            else { copy.text = pages[page]; caption.text = page == pages.Length - 1 ? "PLAY!" : "NEXT >"; }
        });
    }
}
