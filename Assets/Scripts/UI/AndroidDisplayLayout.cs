using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

// Keep the same 16:9 composition and touch coordinates on Android screens.
public sealed class AndroidDisplayLayout : MonoBehaviour
{
#if (UNITY_ANDROID || UNITY_WEBGL) && !UNITY_EDITOR
    private const float TargetAspect = 16f / 9f;
    private const int UiSortingOffset = 1000;
    private Camera sceneCamera;
    private Camera uiCamera;
    private readonly List<CanvasEntry> canvases = new List<CanvasEntry>();
    private int lastWidth;
    private int lastHeight;
    private Rect lastSafeArea;
    private float nextCanvasScan;

    private struct CanvasEntry
    {
        public Canvas canvas;
        public CanvasScaler scaler;
        public Vector2 referenceResolution;
        public float match;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
#if UNITY_ANDROID
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
#endif
        GameObject root = new GameObject("Android Display Layout");
        DontDestroyOnLoad(root);
        root.AddComponent<AndroidDisplayLayout>();
    }

    private void Awake()
    {
        GameObject background = new GameObject("Display Letterbox Camera");
        background.transform.SetParent(transform, false);
        Camera camera = background.AddComponent<Camera>();
        camera.depth = -100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 0;

        GameObject uiCameraObject = new GameObject("Display UI Camera");
        uiCameraObject.transform.SetParent(transform, false);
        // Keep the UI camera away from the game world while its canvases sit
        // one unit in front of it. Its projection must never inherit Mirror.
        uiCameraObject.transform.position = new Vector3(0f, 0f, -10000f);
        uiCamera = uiCameraObject.AddComponent<Camera>();
        uiCamera.clearFlags = CameraClearFlags.Depth;
        uiCamera.orthographic = true;
        uiCamera.nearClipPlane = 0.1f;
        uiCamera.farClipPlane = 2f;
        // A separate URP base camera clears the preceding camera's color buffer,
        // even when its clear flags are set to Depth. Composite UI as an overlay.
        uiCamera.GetUniversalAdditionalCameraData().renderType = CameraRenderType.Overlay;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneCamera = Camera.main;
        canvases.Clear();
        uiCamera.enabled = sceneCamera != null;
        if (sceneCamera == null) return;
        uiCamera.depth = sceneCamera.depth + 1f;
        var cameraStack = sceneCamera.GetUniversalAdditionalCameraData().cameraStack;
        if (!cameraStack.Contains(uiCamera)) cameraStack.Add(uiCamera);

        RegisterCanvases(scene);
        ApplyLayout();
    }

    private bool RegisterCanvases(Scene scene)
    {
        bool added = false;
        foreach (Canvas canvas in FindObjectsByType<Canvas>())
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
                canvas.gameObject.scene != scene) continue;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            canvases.Add(new CanvasEntry
            {
                canvas = canvas,
                scaler = scaler,
                referenceResolution = scaler.referenceResolution,
                match = scaler.matchWidthOrHeight
            });
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            // Camera-space canvases share sorting with sprites and tilemaps.
            // Preserve the overlay canvases' relative order above the game world.
            canvas.sortingOrder += UiSortingOffset;
            canvas.worldCamera = uiCamera;
            canvas.planeDistance = 1f;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            added = true;
        }
        return added;
    }

    private void Update()
    {
        if (sceneCamera == null) return;
        bool added = false;
        if (Time.unscaledTime >= nextCanvasScan)
        {
            nextCanvasScan = Time.unscaledTime + 0.25f;
            added = RegisterCanvases(SceneManager.GetActiveScene());
        }
        if (added || Screen.width != lastWidth || Screen.height != lastHeight || Screen.safeArea != lastSafeArea)
            ApplyLayout();
    }

    private void ApplyLayout()
    {
        if (sceneCamera == null || Screen.width <= 0 || Screen.height <= 0) return;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
        lastSafeArea = Screen.safeArea;
        Rect safe = lastSafeArea;
        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, lastWidth, lastHeight);

        float width = Mathf.Min(safe.width, safe.height * TargetAspect);
        float height = Mathf.Min(safe.height, safe.width / TargetAspect);
        float x = safe.x + (safe.width - width) * 0.5f;
        float y = safe.y + (safe.height - height) * 0.5f;
        sceneCamera.rect = new Rect(x / lastWidth, y / lastHeight, width / lastWidth, height / lastHeight);
        uiCamera.rect = sceneCamera.rect;

        foreach (CanvasEntry entry in canvases)
        {
            if (entry.canvas == null || entry.scaler == null) continue;
            // Match CanvasScaler's logarithmic width/height interpolation using the viewport.
            float widthScale = width / entry.referenceResolution.x;
            float heightScale = height / entry.referenceResolution.y;
            entry.scaler.scaleFactor = Mathf.Pow(widthScale, 1f - entry.match) * Mathf.Pow(heightScale, entry.match);
        }
    }
#endif
}
