using UnityEngine;
using UnityEngine.UI;

public class WorldButton : MonoBehaviour
{
    [SerializeField] private WorldSelectionUI selectionUI;
    [SerializeField] private WorldData worldData;
    [SerializeField] private Button button;

    private void Awake()
    {
        if (button != null && selectionUI != null && worldData != null)
            button.onClick.AddListener(OpenWorld);
    }

    private void OpenWorld() => selectionUI.SelectedWorld(worldData);

    private void OnEnable()
    {
        if (button == null) return;
        if (worldData == null)
        {
            button.interactable = false;
            TMPro.TMP_Text placeholder = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (placeholder != null)
            {
                StoryCardVisuals.Apply(button, placeholder, StoryCardVisuals.Muted);
                placeholder.text = "<size=60%>COMING\nSOON</size>";
            }
            return;
        }
        bool owned = WorldUnlockSystem.IsUnlocked(worldData);
        bool eligible = WorldUnlockSystem.CanPurchase(worldData);
        TMPro.TMP_Text label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (label != null)
        {
            Color accent = owned ? StoryCardVisuals.Cyan : eligible ? StoryCardVisuals.Gold : StoryCardVisuals.Muted;
            StoryCardVisuals.Apply(button, label, accent);
            label.fontSizeMin = 16f;
            label.fontSizeMax = 35f;
            string tint = ColorUtility.ToHtmlStringRGB(accent);
            string state = owned ? "EXPLORE" : eligible ? $"{worldData.Price} COINS" : "LOCKED";
            label.text = $"<size=50%>WORLD {worldData.worldNumber:00}</size>\n<size=100%>{worldData.worldName}</size>\n<size=45%><color=#{tint}>{state}</color></size>";
        }

    }

}
