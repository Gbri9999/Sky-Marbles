using System;
using UnityEngine;
using UnityEngine.UI;

public class FallingMarblesBackground : MonoBehaviour
{
    private struct Marble
    {
        public RectTransform rect;
        public Image image;
        public float opacity;
        public float x;
        public float y;
        public float speed;
        public float rotation;
    }

    private Marble[] marbles;
    private RectTransform area;
    private System.Random random;

    public void Initialize(Sprite[] sprites, int seed)
    {
        if (sprites == null || sprites.Length == 0) return;
        area = (RectTransform)transform;
        random = new System.Random(seed);
        marbles = new Marble[24];
        for (int i = 0; i < marbles.Length; i++)
        {
            GameObject go = new GameObject("Background Marble", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            Image image = go.GetComponent<Image>();
            image.sprite = sprites[random.Next(sprites.Length)];
            image.preserveAspect = true;
            image.raycastTarget = false;
            float depth = (float)random.NextDouble();
            image.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.08f, 0.22f, depth));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * Mathf.Lerp(14f, 32f, depth);
            marbles[i] = new Marble
            {
                rect = rect,
                image = image,
                opacity = image.color.a,
                x = (float)random.NextDouble(),
                y = (float)random.NextDouble(),
                speed = Mathf.Lerp(0.025f, 0.09f, depth),
                rotation = Mathf.Lerp(-38f, 38f, (float)random.NextDouble())
            };
        }
        PositionMarbles(0f);
    }

    private void Update() => PositionMarbles(Time.unscaledDeltaTime);

    private void PositionMarbles(float deltaTime)
    {
        if (marbles == null || area == null) return;
        Rect bounds = area.rect;
        for (int i = 0; i < marbles.Length; i++)
        {
            Marble marble = marbles[i];
            marble.y -= marble.speed * deltaTime;
            if (marble.y <= 0f)
            {
                marble.y = 1f;
                marble.x = (float)random.NextDouble();
            }
            float edgeFade = Mathf.Min(Mathf.Clamp01(marble.y / 0.12f),
                Mathf.Clamp01((1f - marble.y) / 0.12f));
            edgeFade = Mathf.SmoothStep(0f, 1f, edgeFade);
            marble.image.color = new Color(1f, 1f, 1f, marble.opacity * edgeFade);
            marble.rect.anchoredPosition = new Vector2((marble.x - 0.5f) * bounds.width,
                (marble.y - 0.5f) * bounds.height);
            marble.rect.Rotate(0f, 0f, marble.rotation * deltaTime);
            marbles[i] = marble;
        }
    }
}
