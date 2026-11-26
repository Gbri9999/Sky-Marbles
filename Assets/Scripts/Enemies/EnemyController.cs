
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
    [Min(0f)] public float warningSpinSpeed = 540f;
    [Min(0.05f)] public float spinBrakeDuration = 0.65f;
    [Min(0.05f)] public float launchAccelerationTime = 0.4f;

    [Header("Spider Muffin")]
    public float pursuitRange = 50f;
    public float verticalSpeed = 3f;
    public float fireRate = 2f;
    public float projectileSpeed = 3f;
    public GameObject projectilePrefab;
    public float fireRateReductionPerDifficulty = 0.2f;
    public float minimumFireRate = 0.5f;
    [Min(0.1f)] public float shotWarningDuration = 0.7f;
    [Min(0.1f)] public float predictionHorizon = 1.5f;
    [Min(0f)] public float maxPredictionOffset = 8f;
    [Min(0.01f)] public float predictionSmoothing = 0.18f;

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
    private bool preparingShot;
    private float shotWarningEnd;
    private SpriteRenderer spiderRenderer;
    private Color spiderColor;
    private Rigidbody2D spiderTargetBody;
    private Camera spiderCamera;
    private float spiderHalfHeight;
    private float predictedTargetY;
    private float predictionVelocity;
    private float lastPlayerHeight;
    private float climbTrend;
    private float attackTimer;
    private bool braking;
    private float brakeStartAngle;
    private float brakeEndAngle;
    private float brakeTime;
    private Vector2 attackTarget;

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

    private void FixedUpdate()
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

        body.gravityScale = 0f;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void UpdateDandelion()
    {
        if (stuck || player == null) return;
        float step = Time.fixedDeltaTime;
        if (launched)
        {
            attackTimer += step;
            float speed = Mathf.SmoothStep(0f, launchSpeed,
                attackTimer / Mathf.Max(0.05f, launchAccelerationTime));
            body.linearVelocity = launchDirection * speed;
            return;
        }

        attackTimer += step;
        if (!braking && attackTimer < preparationTime)
        {
            body.MoveRotation(body.rotation + warningSpinSpeed * step);
            return;
        }

        if (!braking)
        {
            braking = true;
            attackTimer = 0f;
            // Lock the target during the brake so the warning gives time to dodge.
            attackTarget = player.position;
            Vector2 direction = attackTarget - body.position;
            brakeStartAngle = body.rotation;
            float aim = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            float turn = Mathf.Repeat(aim - brakeStartAngle, 360f);
            // Keep turning forward while easing to the final attack angle.
            float spinSpeed = Mathf.Max(1f, warningSpinSpeed);
            while (turn < spinSpeed * Mathf.Max(0.05f, spinBrakeDuration) * 0.5f) turn += 360f;
            brakeEndAngle = brakeStartAngle + turn;
            brakeTime = 2f * turn / spinSpeed;
        }

        float t = Mathf.Clamp01(attackTimer / brakeTime);
        float angle = Mathf.Lerp(brakeStartAngle, brakeEndAngle, t * (2f - t));
        body.MoveRotation(angle);
        if (t >= 1f)
        {
            launchDirection = (attackTarget - body.position).normalized;
            launched = true;
            attackTimer = 0f;
        }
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

        spiderCamera = Camera.main;
        spiderHalfHeight = muffinCollider.bounds.extents.y;
        body.position = new Vector2(wallX, ClampSpiderToView(body.position.y));

        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        spiderRenderer = GetComponent<SpriteRenderer>();
        if (spiderRenderer != null) spiderColor = spiderRenderer.color;
        spiderTargetBody = player.GetComponent<Rigidbody2D>();
        lastPlayerHeight = spiderTargetBody != null ? spiderTargetBody.position.y : player.position.y;
        predictedTargetY = Mathf.Max(body.position.y, lastPlayerHeight);
        nextShotTime = Time.time + currentFireRate;
        pursuitEndHeight = player.position.y + pursuitRange;
    }

    private void UpdateSpiderMuffin()
    {
        if (player == null) return;

        float playerY = spiderTargetBody != null ? spiderTargetBody.position.y : player.position.y;
        float observedSpeed = (playerY - lastPlayerHeight) / Mathf.Max(0.001f, Time.fixedDeltaTime);
        lastPlayerHeight = playerY;
        // A rolling trend reflects progress across several jumps, rather than treating
        // a brief descent or the top of one bounce as a long uninterrupted fall.
        float trendBlend = 1f - Mathf.Exp(-Time.fixedDeltaTime / 1.5f);
        climbTrend = Mathf.Lerp(climbTrend, observedSpeed, trendBlend);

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

        if (preparingShot)
        {
            body.linearVelocity = Vector2.zero;
            if (spiderRenderer != null)
                spiderRenderer.color = Color.Lerp(spiderColor, new Color(1f, 0.45f, 0.55f),
                    0.5f + 0.5f * Mathf.Sin(Time.time * 22f));
            if (Time.time >= shotWarningEnd)
            {
                ShootWeb();
                preparingShot = false;
                if (spiderRenderer != null) spiderRenderer.color = spiderColor;
                nextShotTime = Time.time + currentFireRate;
            }
            return;
        }

        if (Time.time >= nextShotTime)
        {
            preparingShot = true;
            shotWarningEnd = Time.time + shotWarningDuration;
            body.linearVelocity = Vector2.zero;
            return;
        }

        // Estimate the player's height when the next horizontal shot reaches them.
        // Recalculate every physics step so jumps and changes of direction revise the prediction.
        float velocityY = spiderTargetBody != null ? spiderTargetBody.linearVelocity.y : 0f;
        float gravityY = spiderTargetBody != null ? Physics2D.gravity.y * spiderTargetBody.gravityScale : 0f;
        float timeUntilWarning = Mathf.Max(0f, nextShotTime - Time.time);
        float travelTime = Mathf.Abs(player.position.x - wallX) / Mathf.Max(0.1f, projectileSpeed);
        float leadTime = Mathf.Min(predictionHorizon, timeUntilWarning + shotWarningDuration + travelTime);
        float ballisticOffset = velocityY * leadTime + 0.5f * gravityY * leadTime * leadTime;
        float upwardTrend = Mathf.Max(0f, climbTrend) * leadTime;
        float offset = Mathf.Clamp(Mathf.Max(ballisticOffset, upwardTrend), 0f, maxPredictionOffset);
        // Keep the predicted interception within the visible camera area.
        float targetY = ClampSpiderToView(playerY + offset);
        predictedTargetY = Mathf.SmoothDamp(predictedTargetY, targetY, ref predictionVelocity,
            Mathf.Max(0.01f, predictionSmoothing), Mathf.Infinity, Time.fixedDeltaTime);
        float newY = Mathf.MoveTowards(body.position.y, ClampSpiderToView(predictedTargetY), verticalSpeed * Time.fixedDeltaTime);
        body.MovePosition(new Vector2(wallX, newY));
    }

    private float ClampSpiderToView(float height)
    {
        if (spiderCamera == null) return height;
        float depth = Mathf.Abs(spiderCamera.transform.position.z - transform.position.z);
        float bottom = spiderCamera.ViewportToWorldPoint(new Vector3(0.5f, 0f, depth)).y + spiderHalfHeight;
        float top = spiderCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth)).y - spiderHalfHeight;
        return top >= bottom ? Mathf.Clamp(height, bottom, top) : (bottom + top) * 0.5f;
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
