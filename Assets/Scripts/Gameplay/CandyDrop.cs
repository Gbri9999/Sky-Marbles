using UnityEngine;

public class CandyDrop : MonoBehaviour
{
    public static void Scatter(Vector3 position, Sprite[] sprites)
    {
        if (sprites == null || sprites.Length < 3) return;
        int start = Random.Range(0, sprites.Length);
        for (int i = 0; i < 3; i++)
        {
            var drop = new GameObject("Candy");
            drop.transform.position = position + Vector3.down * 0.4f;
            var renderer = drop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[(start + i) % sprites.Length];
            renderer.sortingOrder = 4;
            drop.transform.localScale = Vector3.one * (0.4f / renderer.sprite.bounds.size.y);
            var hit = drop.AddComponent<CircleCollider2D>();
            hit.radius = renderer.sprite.bounds.extents.y;
            hit.isTrigger = true;
            var body = drop.AddComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2((i - 1) * 3f, -2f);
            drop.AddComponent<CandyDrop>();
            Destroy(drop, 1f);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var tuffy = other.GetComponentInParent<TuffyController>();
        if (!enabled || tuffy == null) return;
        enabled = false;
        tuffy.Slow(0.93f);
        Destroy(gameObject);
    }
}
