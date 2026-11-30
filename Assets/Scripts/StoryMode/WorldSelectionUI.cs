using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorldSelectionUI : MonoBehaviour
{
    [SerializeField] private Image previewImage;
    [SerializeField] private TMP_Text worldName;
    [SerializeField] private TMP_Text worldDescription;
    [SerializeField] private TMP_Text worldPrice;
    [SerializeField] private TMP_Text enterButtonLabel;
    [SerializeField] private Button enterButton;
    [SerializeField] private GameObject worldDataPanel;

    [SerializeField] private CanvasGroup levelsPanel;
    [SerializeField] private TMP_Text levelsTitle;
    [SerializeField] private PlayMenu playMenu;
    [SerializeField] private LevelSelectionUI levelSelectionUI;

    [Header("World Button Visuals")]
    [SerializeField] private Sprite lockedButtonSprite;
    [SerializeField] private Sprite unlockedButtonSprite;
    [SerializeField] private Sprite[] backgroundMarbles;
    private WorldData selectedWorld;
    
    private void Awake()
    {
        Canvas canvas = worldDataPanel != null ? worldDataPanel.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        RectTransform canvasRect = canvas.transform as RectTransform;
        RectTransform worlds = canvas.transform.Find("Menu Titles/World Selection") as RectTransform;
        if (worlds != null) Stretch(worlds, canvasRect);
        Stretch(worldDataPanel.transform as RectTransform, canvasRect);
        Stretch(levelsPanel.transform as RectTransform, canvasRect);
        MakeDark(worldDataPanel.GetComponent<Image>());
        MakeDark(levelsPanel.GetComponent<Image>());
        Transform levelCards = levelsPanel.transform.Find("Level Buttons");
        if (levelCards != null)
        {
            Image image = levelCards.GetComponent<Image>();
            if (image != null) { image.color = Color.clear; image.raycastTarget = false; }
        }
        Transform levelBackground = levelsPanel.transform.Find("Selection Card");
        if (levelBackground != null) levelBackground.gameObject.SetActive(false);
        Transform worldCards = worlds != null ? worlds.Find("World Buttons") : null;
        AddMarbleBackground(canvas.transform.Find("Menu Titles") as RectTransform, 199, false);
        AddMarbleBackground(worldCards as RectTransform, 311, true);
        AddMarbleBackground(levelCards as RectTransform, 729, true);
        ConfigureBackButton(worldDataPanel.transform);
        ConfigureBackButton(levelsPanel.transform);
        if (worlds != null) ConfigureBackButton(worlds);
        foreach (TMP_Text text in worldDataPanel.GetComponentsInChildren<TMP_Text>(true)) StoryCardVisuals.ApplyFont(text);
        foreach (TMP_Text text in levelsPanel.GetComponentsInChildren<TMP_Text>(true)) StoryCardVisuals.ApplyFont(text);
        if (worlds != null)
            foreach (TMP_Text text in worlds.GetComponentsInChildren<TMP_Text>(true)) StoryCardVisuals.ApplyFont(text);
    }

    private void AddMarbleBackground(RectTransform parent, int seed, bool lively)
    {
        if (parent == null || backgroundMarbles == null || backgroundMarbles.Length == 0) return;
        GameObject layer = new GameObject("Falling Marbles", typeof(RectTransform));
        RectTransform rect = layer.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        if (!lively)
        {
            Stretch(rect, (RectTransform)parent.parent);
            rect.SetSiblingIndex(parent.GetSiblingIndex());
        }
        else rect.SetAsFirstSibling();
        layer.AddComponent<FallingMarblesBackground>().Initialize(backgroundMarbles, seed, lively);
    }

    private static void MakeDark(Image image)
    {
        if (image == null) return;
        image.sprite = null;
        image.color = new Color(0.025f, 0.045f, 0.085f, 1f);
    }

    private static void ConfigureBackButton(Transform panel)
    {
        Transform close = panel.Find("Close");
        if (close == null) return;
        RectTransform rect = close as RectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(18f, -18f);
        rect.sizeDelta = new Vector2(120f, 58f);
        Button button = close.GetComponent<Button>();
        if (button != null && button.image != null)
        {
            button.image.sprite = null;
            button.image.color = new Color(0.12f, 0.23f, 0.34f, 1f);
            button.image.raycastTarget = true;
        }
        TMP_Text label = close.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "<  BACK";
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
            label.raycastTarget = false;
            RectTransform textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        }
        foreach (Graphic graphic in close.GetComponentsInChildren<Graphic>(true))
            if (graphic.gameObject != close.gameObject) graphic.raycastTarget = false;
        close.SetAsLastSibling();
    }

    private static void Stretch(RectTransform panel, RectTransform parent)
    {
        if (panel == null || parent == null) return;
        panel.SetParent(parent, false);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
    }

    public void SelectedWorld(WorldData world)
    {
        if (world == null) return;
        selectedWorld = world;
        if (WorldUnlockSystem.IsUnlocked(world))
        {
            OpenLevels();
            return;
        }
        previewImage.sprite = world.previewImage != null ? world.previewImage : world.platformSprite;
        previewImage.preserveAspect = true;
        worldName.text = world.worldName;
        bool unlocked = WorldUnlockSystem.IsUnlocked(world);
        bool eligible = WorldUnlockSystem.CanPurchase(world);
        int completed = 0;
        if (world.levels != null)
            foreach (LevelData level in world.levels)
                if (LevelProgressSystem.IsCompleted(level)) completed++;
        int total = world.levels != null ? world.levels.Length : 0;
        string requirement = !unlocked && !eligible
            ? "\n\nComplete the previous world to unlock this purchase."
            : "";
        worldDescription.text = world.description + $"\n\n{completed} / {total} LEVELS COMPLETED" + requirement;
        int balance = PlayerPrefs.GetInt(StoreProgress.Coins, 0);
        worldPrice.text = unlocked ? "OWNED" : $"{world.Price} COINS  /  BALANCE {balance}";
        enterButton.interactable = unlocked || (eligible && balance >= world.Price);
        Sprite sprite = unlocked ? unlockedButtonSprite : lockedButtonSprite;
        if (sprite != null) enterButton.image.sprite = sprite;
        enterButtonLabel.text = unlocked ? "ENTER WORLD" : !eligible ? "COMPLETE PREVIOUS WORLD" :
            balance < world.Price ? "NEED MORE COINS" : "BUY WORLD";

        worldDataPanel.SetActive(true);

        CanvasGroup panelGroup = worldDataPanel.GetComponent<CanvasGroup>();

        panelGroup.alpha = 1f;
        panelGroup.interactable = true;
        panelGroup.blocksRaycasts = true;

        worldDataPanel.transform.SetAsLastSibling();
    }
    public void EnterWorld()
    {
        if (selectedWorld == null) return;

        if (!WorldUnlockSystem.IsUnlocked(selectedWorld))
        {
            if (!WorldUnlockSystem.TryUnlock(selectedWorld))
            {
                enterButtonLabel.text = "NOT ENOUGH COINS";
                return;
            }

            SelectedWorld(selectedWorld);
            return;
        }

        OpenLevels();
    }

    private void OpenLevels()
    {
        levelsTitle.text = selectedWorld.worldName;
        levelSelectionUI.SetWorld(selectedWorld);
        worldDataPanel.SetActive(false);
        playMenu.OpenPanel(levelsPanel);
    }
}
