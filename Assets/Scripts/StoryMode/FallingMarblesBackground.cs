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
        public float drift;
        public float wobble;
    }

    private Marble[] marbles;
    private RectTransform area;
    private System.Random random;

    public void Initialize(Sprite[] sprites, int seed, bool lively = false, bool diagonal = false)
    {
        if (sprites == null || sprites.Length == 0) return;
        area = (RectTransform)transform;
        random = new System.Random(seed);
        marbles = new Marble[lively ? 32 : 24];
        for (int i = 0; i < marbles.Length; i++)
        {
            GameObject go = new GameObject("Background Marble", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            Image image = go.GetComponent<Image>();
            image.sprite = sprites[random.Next(sprites.Length)];
            image.preserveAspect = true;
            image.raycastTarget = false;
            float depth = (float)random.NextDouble();
            image.color = new Color(1f, 1f, 1f, Mathf.Lerp(lively ? 0.08f : 0.18f, lively ? 0.22f : 0.38f, depth));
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
                speed = Mathf.Lerp(diagonal ? 0.012f : 0.025f, diagonal ? 0.03f : 0.09f, depth) * (lively ? Mathf.Lerp(1.8f, 3f, (float)random.NextDouble()) : 1f),
                drift = diagonal ? 0.024f : lively ? Mathf.Lerp(-0.07f, 0.07f, (float)random.NextDouble()) : 0f,
                wobble = (float)random.NextDouble() * 6.28f,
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
            marble.x = Mathf.Repeat(marble.x + (marble.drift + Mathf.Sin(Time.unscaledTime * 1.3f + marble.wobble) * Mathf.Abs(marble.drift) * 0.5f) * deltaTime, 1f);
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
