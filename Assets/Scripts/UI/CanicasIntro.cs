using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.EventSystems;

// First scene: the studio logo fades in with its sound, holds, and fades to Lore.
public class CanicasIntro : MonoBehaviour
{
    [SerializeField] private Sprite logo;
    [SerializeField] private AudioClip introSound;
    [SerializeField, Min(0.01f)] private float fadeInSeconds = .65f;
    [SerializeField, Min(0f)] private float holdSeconds = 2f;
    [SerializeField, Min(0.01f)] private float fadeOutSeconds = .65f;

    private RectTransform safeArea, logoRect;
    private Image logoImage;
    private AudioSource audioSource;
    private bool started;
    private Rect lastSafeArea;
    private int lastWidth, lastHeight;

    private void Awake()
    {
        Time.timeScale = 1f;
        var canvasObject = new GameObject("Canicas Intro Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 480); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var canvasRect = (RectTransform)canvas.transform;
        var background = Rect("Black Background", canvasRect);
        Stretch(background); background.gameObject.AddComponent<Image>().color = Color.black;
        safeArea = Rect("Safe Area", canvasRect);
        logoRect = Rect("Canicas Logo", safeArea);
        logoRect.anchorMin = logoRect.anchorMax = logoRect.pivot = new Vector2(.5f, .5f);
        logoImage = logoRect.gameObject.AddComponent<Image>(); logoImage.sprite = logo;
        logoImage.preserveAspect = true; logoImage.raycastTarget = false; SetAlpha(0f);
        audioSource = gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; audioSource.clip = introSound;
        gameObject.AddComponent<AudioListener>();
        UpdateLayout();
    }
    private IEnumerator Start()
    {
        if (introSound != null && introSound.loadState == AudioDataLoadState.Unloaded) introSound.LoadAudioData();
        float deadline = Time.realtimeSinceStartup + 5f;
        while (introSound != null && introSound.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < deadline) yield return null;
#if UNITY_WEBGL && !UNITY_EDITOR
        // Browsers require a user gesture before they allow audio playback.
        CreateWebStartButton();
#else
        BeginIntro();
#endif
    }
    private void Update()
    {
        if (lastWidth != Screen.width || lastHeight != Screen.height || lastSafeArea != Screen.safeArea) UpdateLayout();
    }
    private void UpdateLayout()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        lastWidth = Screen.width; lastHeight = Screen.height; lastSafeArea = Screen.safeArea;
        safeArea.anchorMin = new Vector2(lastSafeArea.xMin / Screen.width, lastSafeArea.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(lastSafeArea.xMax / Screen.width, lastSafeArea.yMax / Screen.height);
        safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        Canvas.ForceUpdateCanvases();
        float side = Mathf.Max(1f, Mathf.Min(safeArea.rect.width, safeArea.rect.height) * .92f);
        logoRect.sizeDelta = new Vector2(side, side);
    }
    private void BeginIntro()
    {
        if (started) return;
        started = true;
        if (introSound != null && introSound.loadState == AudioDataLoadState.Loaded)
        {
            audioSource.volume = GameAudioSettings.SoundEffectsVolume;
            audioSource.Play();
        }
        StartCoroutine(PlayIntro());
    }
    private IEnumerator PlayIntro()
    {
        yield return Fade(0f, 1f, fadeInSeconds);
        yield return new WaitForSecondsRealtime(holdSeconds);
        yield return Fade(1f, 0f, fadeOutSeconds);
        SceneManager.LoadScene("Lore");
    }
    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(.01f, duration)));
            SetAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }
        SetAlpha(to);
    }
    private void SetAlpha(float alpha)
    {
        var color = logoImage.color; color.a = alpha; logoImage.color = color;
    }
    private static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); return rect;
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    private void CreateWebStartButton()
    {
        var canvas = safeArea.GetComponentInParent<Canvas>();
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif
        }
        var hit = Rect("Tap To Start", safeArea); Stretch(hit);
        var image = hit.gameObject.AddComponent<Image>(); image.color = new Color(0f, 0f, 0f, .001f);
        var button = hit.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var labelRect = Rect("Label", hit);
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(.5f,.5f);
        labelRect.sizeDelta = new Vector2(360, 60);
        var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        var assets = Resources.Load<PitLeaderboardAssets>("PitLeaderboardAssets");
        label.font = assets != null && assets.noticeFont != null ? assets.noticeFont : TMP_Settings.defaultFontAsset;
        label.text = "TAP TO START"; label.color = new Color(1f,.945f,.839f); label.fontSize = 20;
        label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        button.onClick.AddListener(() => { Destroy(hit.gameObject); BeginIntro(); });
    }
#endif
}
