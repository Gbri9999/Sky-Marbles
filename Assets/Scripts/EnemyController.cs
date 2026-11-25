
using System.Collections;
using UnityEngine;

public enum EnemyType
{
    Dandelion,
    SpiderMuffin,
    Lollipops
}

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Enemy")]
    public EnemyType enemyType;

    [Header("References")]
    public Transform player;

    [Header("Dandelion")]
    public float preparationTime = 1f;
    public float launchSpeed = 8f;

    [Header("Spider Muffin")]
    public float pursuitRange = 50f;
    public float verticalSpeed = 3f;
    public float fireRate = 2f;
    public float projectileSpeed = 3f;
    public GameObject projectilePrefab;
    public float fireRateReductionPerDifficulty = 0.2f;
    public float minimumFireRate = 0.5f;

    [Header("Lollipops")]
    public float rotationSpeed = 100f;
    public float spinDuration = 3f;
    public float pauseDuration = 2f;

    private Rigidbody2D body;

    private Vector2 launchDirection;
    private CircleCollider2D lollipopCollider;
    private SpriteRenderer lollipopRenderer;
    private Color originalColor;

    private bool launched;
    private bool stuck;
    private float wallX;
    private float nextShotTime;
    private bool facingRight;
    private float pursuitEndHeight;
    private EnemySpawner spawner;
    private float currentFireRate;
    private bool finished;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        currentFireRate = fireRate;
    }

    private void Start()
    {
        switch (enemyType)
        {
            case EnemyType.Dandelion:
                InitializeDandelion();
                break;

            case EnemyType.SpiderMuffin:
                InitializeSpiderMuffin();
                break;
            case EnemyType.Lollipops:
                InitializeLollipop();
                break;
        }
    }

    private void Update()
    {
        if (enemyType == EnemyType.Dandelion) UpdateDandelion();
        else if (enemyType == EnemyType.SpiderMuffin) UpdateSpiderMuffin();
    }

    // DANDELION

    private void InitializeDandelion()
    {
        FindPlayer();

        if (player == null)
        {
            Debug.LogWarning("Dandelion: No se encontró al jugador.");
            enabled = false;
            return;
        }

        StartCoroutine(DandelionLaunch());
    }

    private void UpdateDandelion()
    {
        if (launched || stuck || player == null) return;

        Vector2 direction = player.position - transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private IEnumerator DandelionLaunch()
    {
        yield return new WaitForSeconds(preparationTime);

        if (stuck || player == null) yield break;

        launchDirection = ((Vector2)player.position - body.position).normalized;

        launched = true;
        body.linearVelocity = launchDirection * launchSpeed;
    }

    // SPIDER MUFFIN

    private void InitializeSpiderMuffin()
    {
        FindPlayer();

        if (player == null)
        {
            Debug.LogWarning("Spider Muffin: No se encontró al jugador.");
            enabled = false;
            return;
        }

        GameObject leftWall = GameObject.FindGameObjectWithTag("Wall1");
        GameObject rightWall = GameObject.FindGameObjectWithTag("Wall2");

        if (leftWall == null || rightWall == null)
        {
            Debug.LogWarning("Spider Muffin: No se encontraron las paredes.");
            enabled = false;
            return;
        }

        Collider2D leftCollider = leftWall.GetComponent<Collider2D>();
        Collider2D rightCollider = rightWall.GetComponent<Collider2D>();
        Collider2D muffinCollider = GetComponent<Collider2D>();

        if (leftCollider == null || rightCollider == null)
        {
            Debug.LogWarning("Spider Muffin: Las paredes necesitan Collider2D.");
            enabled = false;
            return;
        }

        bool onLeftWall = Random.value < 0.5f;

        facingRight = onLeftWall;

        float halfWidth = muffinCollider.bounds.extents.x;

        if (onLeftWall) wallX = leftCollider.bounds.max.x + halfWidth;
        else wallX = rightCollider.bounds.min.x - halfWidth;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;

        body.position = new Vector2(wallX, body.position.y);

        nextShotTime = Time.time + currentFireRate;
        pursuitEndHeight = player.position.y + pursuitRange;
    }

    private void UpdateSpiderMuffin()
    {
        if (player == null) return;

        if (player.position.y >= pursuitEndHeight)
        {
            if (!finished)
            {
                finished = true;

                body.linearVelocity = Vector2.zero;

                if (spawner != null) spawner.RegisterSpiderMuffinFinished();

                Destroy(gameObject);
            }

            return;
        }

        float targetY = player.position.y;

        float newY = Mathf.MoveTowards(body.position.y, targetY, verticalSpeed * Time.deltaTime);

        body.MovePosition(new Vector2(wallX, newY));

        if (Time.time >= nextShotTime)
        {
            ShootWeb();
            nextShotTime = Time.time + currentFireRate;
        }
    }

    private void ShootWeb()
    {
        if (projectilePrefab == null) return;

        Vector2 direction = facingRight ? Vector2.right : Vector2.left;

        Collider2D muffinCollider = GetComponent<Collider2D>();
        Collider2D projectileCollider = projectilePrefab.GetComponent<Collider2D>();

        float projectileWidth = projectileCollider != null ? projectileCollider.bounds.extents.x : 0f;

        float spawnOffset = muffinCollider.bounds.extents.x + projectileWidth + 0.02f;

        Vector3 spawnPosition = transform.position + (Vector3)(direction * spawnOffset);

        GameObject projectile = Instantiate( projectilePrefab, spawnPosition, Quaternion.identity);

        Rigidbody2D projectileBody = projectile.GetComponent<Rigidbody2D>();

        if (projectileBody != null) projectileBody.linearVelocity = direction * projectileSpeed;
    }

    public void SetSpawner(EnemySpawner owner)
    {
        spawner = owner;
    }

    public void ConfigureDifficulty(int levelDifficulty)
    {
        currentFireRate = Mathf.Max(minimumFireRate, fireRate - (levelDifficulty - 1) * fireRateReductionPerDifficulty);
    }

    //LOLLIPOPS

    private void InitializeLollipop()
    {
        lollipopCollider = GetComponent<CircleCollider2D>();
        lollipopRenderer = GetComponent<SpriteRenderer>();

        if (lollipopCollider != null) originalColor = lollipopRenderer.color;

        if (lollipopCollider == null)
        {
            Debug.LogWarning("Lollipop: No tiene CircleCollider2D.");
            enabled = false;
            return;
        }

        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;

        StartCoroutine(LollipopCycle());
    }

    private IEnumerator LollipopCycle()
    {
        lollipopCollider.enabled = false;

        if (lollipopRenderer != null) lollipopRenderer.color = originalColor;

        float initialDelay = Random.Range(0f, spinDuration + pauseDuration);

        yield return new WaitForSeconds(initialDelay);

        while (true)
        {
            lollipopCollider.enabled = true;

            if (lollipopRenderer != null) lollipopRenderer.color = Color.red;

            float elapsed = 0f;

            while (elapsed < spinDuration)
            {
                transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);

                elapsed += Time.deltaTime;
                yield return null;
            }

            lollipopCollider.enabled = false;

            if (lollipopRenderer != null) lollipopRenderer.color = originalColor;

            yield return new WaitForSeconds(pauseDuration);
        }
    }

    // GENERAL

    private void FindPlayer()
    {
        if (player != null) return;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null) player = playerObject.transform;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (enemyType != EnemyType.Dandelion || stuck || !launched) return;

        if (other.CompareTag("Wall1") || other.CompareTag("Wall2")) StickToWall();
    }

    private void StickToWall()
    {
        stuck = true;
        launched = false;

        body.linearVelocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;

        Destroy(gameObject, 5f);
    }
}
