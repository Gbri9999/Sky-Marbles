using UnityEngine;

public class WebProjectile : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Wall1") ||
            other.CompareTag("Wall2") ||
            other.CompareTag("Player"))
        {
            Destroy(gameObject);
        }
    }
}
