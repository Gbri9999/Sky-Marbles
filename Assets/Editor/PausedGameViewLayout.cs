#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Unity's paused Game view can resize without running the usual player layout loop.
[InitializeOnLoad]
internal static class PausedGameViewLayout
{
    static PausedGameViewLayout() { EditorApplication.update += RefreshPausedCanvas; }

    private static void RefreshPausedCanvas()
    {
        if (!EditorApplication.isPlaying || !EditorApplication.isPaused) return;
        Canvas.ForceUpdateCanvases();
    }
}
#endif
