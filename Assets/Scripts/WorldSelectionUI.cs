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
    private WorldData selectedWorld;
    
    public void SelectedWorld(WorldData world)
    {
        selectedWorld = world;
        previewImage.sprite = world.previewImage;
        worldName.text = world.worldName;
        worldDescription.text = world.description;
        worldPrice.text = world.Price == 0 ? "FREE" : world.Price + " COINS";

        bool unlocked = WorldUnlockSystem.IsUnlocked(world);

        enterButton.interactable = true;
        enterButton.image.sprite = unlocked ? unlockedButtonSprite : lockedButtonSprite;
        enterButtonLabel.text = unlocked ? "ENTER WORLD" : "UNLOCK";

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

            enterButton.image.sprite = unlockedButtonSprite;
            enterButtonLabel.text = "ENTER WORLD";
            worldPrice.text = "UNLOCKED";
            return;
        }

        levelsTitle.text = selectedWorld.worldName;
        levelSelectionUI.SetWorld(selectedWorld);
        worldDataPanel.SetActive(false);
        playMenu.OpenPanel(levelsPanel);
    }
}
