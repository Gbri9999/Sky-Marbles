using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Restyle the scene's existing buttons without replacing their navigation or listeners.
public static class StoryCardVisuals
{
    public static readonly Color Cyan = new Color(0.42f, 0.88f, 0.96f);
    public static readonly Color Gold = new Color(1f, 0.8f, 0.45f);
    public static readonly Color Muted = new Color(0.5f, 0.59f, 0.72f);

    public static TMP_FontAsset PixelFont
    {
        get
        {
            var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
            return assets != null ? assets.noticeFont : null;
        }
    }

    public static void ApplyFont(TMP_Text text)
    {
        if (text != null && PixelFont != null) text.font = PixelFont;
    }

    public static void Apply(Button button, TMP_Text label, Color accent)
    {
        if (button.image != null)
        {
            button.image.raycastTarget = true;
            button.image.sprite = null;
            button.image.color = new Color(0.1f, 0.23f, 0.34f);
        }
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.7f, 0.94f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(0.5f, 0.72f, 0.85f);
        colors.disabledColor = new Color(0.7f, 0.72f, 0.8f, 1f);
        button.colors = colors;
        ApplyFont(label);
        label.color = new Color(0.9f, 0.94f, 1f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 11f;
        label.fontSizeMax = 22f;
        label.raycastTarget = false;
        RectTransform textRect = label.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(8f, 9f);
        textRect.offsetMax = new Vector2(-8f, -9f);
        Transform existing = button.transform.Find("Status Accent");
        Image stripe;
        if (existing == null)
        {
            GameObject go = new GameObject("Status Accent", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(button.transform, false);
            stripe = go.GetComponent<Image>();
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(-22f, 6f);
            rect.anchoredPosition = new Vector2(0f, -5f);
        }
        else stripe = existing.GetComponent<Image>();
        stripe.color = accent;
        stripe.raycastTarget = false;
    }
}
