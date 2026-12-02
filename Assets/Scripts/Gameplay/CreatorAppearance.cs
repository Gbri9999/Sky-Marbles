using UnityEngine;

// Visual-only creator encounter. The discovery is credited only when the game camera sees it.
public class CreatorAppearance : MonoBehaviour
{
    private int creatorIndex;
    private Transform platform;
    private Collider2D platformCollider;
    private Camera gameCamera;
    private GameManager manager;
    private SpriteRenderer portrait;
    private Sprite[] sammyFrames;
    private float verticalOffset;
    private bool recorded;

    public static void Create(int index, GameObject platformObject, Camera camera, GameManager gameManager,
        Sprite[] sprites, RuntimeAnimatorController combii, RuntimeAnimatorController isbh, Texture2D sammySheet)
    {
        if (platformObject == null || camera == null || index < 0 || index >= CreatorDiscovery.Ids.Length) return;
        var instance = new GameObject("Creator " + CreatorDiscovery.Ids[index]).AddComponent<CreatorAppearance>();
        instance.creatorIndex = index; instance.platform = platformObject.transform;
        instance.platformCollider = platformObject.GetComponent<Collider2D>(); instance.gameCamera = camera; instance.manager = gameManager;
        instance.portrait = instance.gameObject.AddComponent<SpriteRenderer>();
        // Toast is drawn behind the platform edge so the legs look seated on it.
        instance.portrait.sortingOrder = index == 1 ? -1 : 6;
        if (index == 4 && sammySheet != null && sammySheet.width == 576 && sammySheet.height == 768)
        {
            instance.sammyFrames = new Sprite[12];
            for (int i=0; i<instance.sammyFrames.Length; i++)
                instance.sammyFrames[i] = Sprite.Create(sammySheet, new Rect((i%3)*192, (3-i/3)*192, 192, 192), new Vector2(.5f,.5f), 192f);
            instance.portrait.sprite = instance.sammyFrames[0];
        }
        else if (sprites != null && index < sprites.Length) instance.portrait.sprite = sprites[index];
        if (instance.portrait.sprite == null)
        {
            Debug.LogWarning("Missing visual for creator " + CreatorDiscovery.Ids[index]);
            Destroy(instance.gameObject); return;
        }
        float spriteHeight = Mathf.Max(.01f, instance.portrait.sprite.bounds.size.y);
        float scale = 1.25f / spriteHeight;
        instance.transform.localScale = Vector3.one * scale;
        instance.verticalOffset = -instance.portrait.sprite.bounds.min.y * scale;
        if (index == 1) instance.verticalOffset -= .16f; // Toast rests on the platform.
        if (index == 3) instance.verticalOffset = .95f; // Room to rotate above the platform.
        if (index == 4) instance.verticalOffset += .35f; // Sammy floats above the platform.
        RuntimeAnimatorController animation = index == 0 ? combii : index == 2 ? isbh : null;
        if (animation != null) instance.gameObject.AddComponent<Animator>().runtimeAnimatorController = animation;
        instance.UpdatePosition();
    }
    private void Update()
    {
        if (platform == null) { Destroy(gameObject); return; }
        UpdatePosition();
        if (creatorIndex == 3) transform.Rotate(0f, 0f, 18f * Time.deltaTime);
        if (sammyFrames != null) portrait.sprite = sammyFrames[Mathf.FloorToInt(Time.time / .17f) % sammyFrames.Length];
        if (!recorded && Time.timeScale > 0f && manager != null && !manager.isGameOver && IsOnScreen())
        {
            recorded = true;
            CreatorDiscovery.MarkSeen(creatorIndex);
        }
    }
    private void UpdatePosition()
    {
        float top = platformCollider != null ? platformCollider.bounds.max.y : platform.position.y;
        float bob = creatorIndex == 4 ? .12f * Mathf.Sin(Time.time * 2f) : 0f;
        transform.position = new Vector3(platform.position.x, top + verticalOffset + bob, platform.position.z);
    }
    private bool IsOnScreen()
    {
        if (gameCamera == null || !gameCamera.isActiveAndEnabled || portrait == null || !portrait.enabled ||
            (gameCamera.cullingMask & (1 << gameObject.layer)) == 0) return false;
        // Ignore the transparent outer margins of the artwork; the character itself must enter view.
        Bounds bounds = portrait.bounds;
        bounds.size = new Vector3(bounds.size.x * .5f, bounds.size.y * .5f, bounds.size.z);
        Vector3 min = gameCamera.WorldToViewportPoint(bounds.min);
        Vector3 max = gameCamera.WorldToViewportPoint(bounds.max);
        return min.z > 0f && max.z > 0f && max.x > 0f && min.x < 1f && max.y > 0f && min.y < 1f;
    }
    private void OnDestroy()
    {
        if (sammyFrames != null) foreach (var frame in sammyFrames) if (frame != null)
        {
            if (Application.isPlaying) Destroy(frame); else DestroyImmediate(frame);
        }
    }
}
