using System;
using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WorldCarousel : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private readonly List<RectTransform> cards = new List<RectTransform>();
    private int index;
    private float drag;
    private TMP_Text counter;
    private Button previous;
    private Button next;
    private Coroutine transition;
    private static readonly Vector2 CardCenter = new Vector2(0f, -8f);

    private void Awake()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            RectTransform child = transform.GetChild(i) as RectTransform;
            if (child != null && child.GetComponent<Button>() != null && child.name.StartsWith("World ")) cards.Add(child);
        }
        cards.Sort((a, b) => Number(a.name).CompareTo(Number(b.name)));
        Image backdrop = GetComponent<Image>();
        if (backdrop != null) { backdrop.color = new Color(0.025f, 0.055f, 0.12f, 1f); backdrop.sprite = null; }
        Image screen = transform.parent.GetComponent<Image>();
        if (screen != null) { screen.color = new Color(0.025f, 0.055f, 0.12f, 1f); screen.sprite = null; }
        Transform oldPanel = transform.parent.Find("Selection Card");
        if (oldPanel != null) oldPanel.gameObject.SetActive(false);
        foreach (RectTransform card in cards)
        {
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = new Vector2(0f, -8f);
            card.sizeDelta = new Vector2(420f, 200f);
            foreach (Graphic graphic in card.GetComponentsInChildren<Graphic>(true))
                if (graphic.gameObject != card.gameObject) graphic.raycastTarget = false;
            if (card.GetComponent<WorldCarouselDrag>() == null) card.gameObject.AddComponent<WorldCarouselDrag>().owner = this;
        }
        TMP_Text sample = GetComponentInChildren<TMP_Text>(true);
        previous = CreateArrow("Previous world", "<", -285f, -1, sample);
        next = CreateArrow("Next world", ">", 285f, 1, sample);
        GameObject label = new GameObject("World position", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0, -138);
        rect.sizeDelta = new Vector2(400, 28);
        counter = label.GetComponent<TMP_Text>();
        StoryCardVisuals.ApplyFont(counter);
        counter.alignment = TextAlignmentOptions.Center;
        counter.fontSize = 13;
        counter.enableAutoSizing = true;
        counter.fontSizeMin = 10;
        counter.fontSizeMax = 13;
        counter.color = new Color(0.7f, 0.87f, 0.96f);
        counter.raycastTarget = false;
        Show();
    }

    private static int Number(string name) { int.TryParse(name.Substring(6), out int value); return value; }
    private void OnEnable() { if (cards.Count > 0) Show(); }
    private Button CreateArrow(string name, string symbol, float x, int direction, TMP_Text sample)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(transform, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -8f);
        rect.sizeDelta = new Vector2(72f, 90f);
        go.GetComponent<Image>().color = new Color(0.12f, 0.32f, 0.48f);
        Button button = go.GetComponent<Button>();
        button.onClick.AddListener(() => Move(direction));
        GameObject text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        text.transform.SetParent(go.transform, false);
        RectTransform tr = text.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        TMP_Text tmp = text.GetComponent<TMP_Text>();
        StoryCardVisuals.ApplyFont(tmp);
        tmp.text = symbol; tmp.fontSize = 35; tmp.alignment = TextAlignmentOptions.Center; tmp.raycastTarget = false;
        return button;
    }
    public void Move(int direction)
    {
        if (cards.Count < 2 || transition != null) return;
        int oldIndex = index;
        index = (index + direction + cards.Count) % cards.Count;
        transition = StartCoroutine(AnimatePage(cards[oldIndex], cards[index], direction));
        UpdateCounter();
    }

    private IEnumerator AnimatePage(RectTransform oldCard, RectTransform newCard, int direction)
    {
        newCard.gameObject.SetActive(true);
        Button oldButton = oldCard.GetComponent<Button>();
        Button newButton = newCard.GetComponent<Button>();
        bool oldInteractable = oldButton.interactable;
        bool newInteractable = newButton.interactable;
        oldButton.interactable = false;
        newButton.interactable = false;
        float elapsed = 0f;
        const float duration = 0.3f;
        const float distance = 500f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            oldCard.anchoredPosition = CardCenter + Vector2.left * direction * distance * eased;
            newCard.anchoredPosition = CardCenter + Vector2.right * direction * distance * (1f - eased);
            oldCard.localScale = Vector3.one * Mathf.Lerp(1f, 0.86f, eased);
            newCard.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, eased);
            yield return null;
        }
        oldButton.interactable = oldInteractable;
        newButton.interactable = newInteractable;
        oldCard.gameObject.SetActive(false);
        oldCard.anchoredPosition = newCard.anchoredPosition = CardCenter;
        oldCard.localScale = newCard.localScale = Vector3.one;
        transition = null;
    }

    private void Show()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].gameObject.SetActive(i == index);
            cards[i].anchoredPosition = CardCenter;
            cards[i].localScale = Vector3.one;
        }
        UpdateCounter();
    }

    private void UpdateCounter()
    {
        if (counter != null) counter.text = $"{index + 1:00}  /  {cards.Count:00}     -     SWIPE OR USE ARROWS";
        if (previous != null) previous.interactable = cards.Count > 1;
        if (next != null) next.interactable = cards.Count > 1;
    }
    public void OnBeginDrag(PointerEventData e) { drag = 0; }
    public void OnDrag(PointerEventData e) { drag += e.delta.x; }
    public void OnEndDrag(PointerEventData e) { if (Mathf.Abs(drag) > 35f) Move(drag < 0 ? 1 : -1); }
}
