using System.Collections.Generic;
using UnityEngine;

public class MagnetPower : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float radius = 3.5f;
    [SerializeField, Min(0.1f)] private float pullSpeed = 22f;

    private readonly List<Collider2D> nearby = new List<Collider2D>();
    private ContactFilter2D coinFilter;
    private const float GalaxyRadius = 9f;
    private bool galaxy;
    private bool equipped;
    private bool aspiratorEquipped;

    private void Awake()
    {
        galaxy = StoreProgress.IsOwned(StoreProgress.Galaxy) &&
            StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey) == StoreProgress.Galaxy;
        equipped = StoreProgress.IsEquipped(StoreProgress.Magnet);
        aspiratorEquipped = StoreProgress.IsEquipped(StoreProgress.Aspirator);
        coinFilter = new ContactFilter2D();
        coinFilter.useTriggers = true;
    }

    private void FixedUpdate()
    {
        if (!equipped && !aspiratorEquipped && !galaxy) return;

        // The map is less than 10 units wide; this band covers it from either wall.
        int count = aspiratorEquipped
            ? Physics2D.OverlapBox(transform.position, new Vector2(100f, galaxy ? GalaxyRadius * 2f : radius * 2.4f), 0f, coinFilter, nearby)
            : Physics2D.OverlapCircle(transform.position, galaxy ? GalaxyRadius : radius, coinFilter, nearby);

        for (int i = 0; i < count; i++)
        {
            Coin coin = nearby[i].GetComponent<Coin>();
            if (coin == null) continue;

            float distance = Vector2.Distance(coin.transform.position, transform.position);
            float speed = galaxy ? pullSpeed * Mathf.Lerp(1.05f, 0.35f, distance / GalaxyRadius) : pullSpeed;
            coin.transform.position = Vector2.MoveTowards(
                coin.transform.position,
                transform.position,
                speed * Time.fixedDeltaTime
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
