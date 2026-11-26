using UnityEngine;
using System.Collections;

public class VictoryUI : MonoBehaviour
{
    public CanvasGroup victoryPanel;
    public float fadeDuration = 1.5f;

    public void ShowVictory()
    {
        victoryPanel.alpha = 0f;
        victoryPanel.interactable = false;
        victoryPanel.blocksRaycasts = false;
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            victoryPanel.alpha = Mathf.Lerp(
                0f,
                1f,
                elapsedTime / fadeDuration
            );

            yield return null;
        }

        victoryPanel.alpha = 1f;
        victoryPanel.interactable = true;
        victoryPanel.blocksRaycasts = true;
    }
}