using UnityEngine;

public class GoldyAtmosphere : MonoBehaviour
{
    private PlayerController player;
    private Camera view;
    private float nextSquare;
    private bool galaxy;
    private ParticleSystem sparkles;
    private Material particleMaterial;
    private Sprite auraSprite;
    private Texture2D auraTexture;
    private SpriteRenderer aura;
    private GameObject playerSparkleRoot;
    private float startingHeight;
    private float auraHeight;
    private float auraHeightVelocity;

    public void Initialize(PlayerController owner)
    {
        player = owner;
        galaxy = StoreProgress.Equipment(StoreProgress.SelectedCharacter, StoreProgress.Bluey) == StoreProgress.Galaxy;
        startingHeight = player.transform.position.y;
        view = Camera.main;
        if (view == null) return;
        if (galaxy)
        {
            nextSquare = Time.time + Random.Range(2f, 4f);
            return;
        }
        GameObject root = new GameObject("Goldy white sparkles");
        root.transform.SetParent(view.transform, false);
        root.transform.localPosition = new Vector3(0f, 0f, Mathf.Abs(view.transform.position.z - player.transform.position.z));
        sparkles = root.AddComponent<ParticleSystem>();
        var main = sparkles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.075f);
        main.startColor = new Color(1f, 1f, 1f, 0.65f);
        main.maxParticles = 90;
        var emission = sparkles.emission; emission.rateOverTime = 18;
        var shape = sparkles.shape; shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(view.orthographicSize * view.aspect * 2f, view.orthographicSize * 2f, 0.01f);
        var fade = sparkles.colorOverLifetime; fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.2f), new GradientAlphaKey(0.6f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        particleMaterial = new Material(Shader.Find("Sprites/Default"));
        var renderer = sparkles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial; renderer.sortingOrder = -2;
        sparkles.Play();
        CreatePlayerGlow();
        nextSquare = Time.time + Random.Range(2f, 4f);
    }

    private void CreatePlayerGlow()
    {
        const int size = 32;
        auraTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - 15.5f) / 15.5f;
            float dy = (y - 15.5f) / 15.5f;
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 1.6f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
        }
        auraTexture.SetPixels32(pixels); auraTexture.filterMode = FilterMode.Bilinear;
        auraTexture.wrapMode = TextureWrapMode.Clamp; auraTexture.Apply();
        auraSprite = Sprite.Create(auraTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        GameObject halo = new GameObject("Goldy pink aura");
        halo.transform.SetParent(player.transform, false);
        halo.transform.localScale = Vector3.one * 2.2f;
        aura = halo.AddComponent<SpriteRenderer>(); aura.sprite = auraSprite; aura.sortingOrder = -1;
        aura.color = new Color(1f, 0.6f, 0.85f, 0.35f);

        playerSparkleRoot = new GameObject("Goldy pink sparkles");
        playerSparkleRoot.transform.SetParent(player.transform, false);
        ParticleSystem particles = playerSparkleRoot.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor = new Color(1f, 0.6f, 0.85f, 0.8f);
        main.maxParticles = 40;
        var emission = particles.emission; emission.rateOverTime = 12f;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.35f;
        var fade = particles.colorOverLifetime; fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var particleRenderer = particles.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = particleMaterial; particleRenderer.sortingOrder = 3;
        particles.Play();
    }

    private void Update()
    {
        if (aura != null && player != null)
        {
            float height = Mathf.Max(0f, player.transform.position.y - startingHeight);
            auraHeight = Mathf.SmoothDamp(auraHeight, height, ref auraHeightVelocity, 0.8f);
            float progress = Mathf.Clamp01(auraHeight / 1000f);
            Color pink = new Color(1f, 0.48f, 0.78f);
            Color lavender = new Color(0.72f, 0.58f, 1f);
            Color cyan = new Color(0.45f, 0.87f, 1f);
            Color color = progress < 0.5f
                ? Color.Lerp(pink, lavender, Mathf.SmoothStep(0f, 1f, progress * 2f))
                : Color.Lerp(lavender, cyan, Mathf.SmoothStep(0f, 1f, (progress - 0.5f) * 2f));
            float pulse = 0.5f - 0.5f * Mathf.Cos(Time.time * 2f);
            color.a = Mathf.Lerp(0.025f, Mathf.Lerp(0.42f, 0.88f, progress), pulse);
            aura.color = color;
            aura.transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 2.8f, progress);
        }
        if (view == null || player == null || player.manager == null || player.manager.isGameOver || !player.alreadyJumped) return;
        if (Time.time < nextSquare) return;
        nextSquare = Time.time + Random.Range(3f, 5f) * (galaxy ? 0.65f : 1f);
        GameObject square = new GameObject(galaxy ? "Galaxy star" : "Goldy glowing bounce square");
        square.AddComponent<GoldyBounceSquare>().Initialize(player, view, galaxy);
    }

    private void OnDestroy()
    {
        if (sparkles != null) Destroy(sparkles.gameObject);
        if (playerSparkleRoot != null) Destroy(playerSparkleRoot);
        if (aura != null) Destroy(aura.gameObject);
        if (auraSprite != null) Destroy(auraSprite);
        if (auraTexture != null) Destroy(auraTexture);
        if (particleMaterial != null) Destroy(particleMaterial);
    }
}

public class GoldyBounceSquare : MonoBehaviour
{
    private PlayerController player;
    private Camera view;
    private Rigidbody2D body;
    private SpriteRenderer square;
    private SpriteRenderer glow;
    private Sprite generatedSprite;
    private Texture2D starTexture;
    private Vector2 viewportPosition;
    private Vector2 worldVelocity;
    private float age;
    private float duration;
    private bool consumed;

    public void Initialize(PlayerController owner, Camera camera, bool galaxy)
    {
        player = owner;
        view = camera;
        duration = Random.Range(5f, 8f);
        viewportPosition = new Vector2(Random.Range(0.18f, 0.82f), Random.Range(0.35f, 0.85f));
        worldVelocity = new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.4f, 0.4f));
        float size = Random.Range(0.35f, 0.75f);
        if (galaxy)
        {
            string[] pixels = { "....#....", "...###...", "...###...", ".#######.", "#########", ".#######.", "...###...", "...###...", "....#...." };
            starTexture = new Texture2D(9, 9, TextureFormat.RGBA32, false);
            starTexture.filterMode = FilterMode.Point;
            starTexture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 9; y++)
                for (int x = 0; x < 9; x++)
                    starTexture.SetPixel(x, y, pixels[y][x] == '.' ? Color.clear :
                        Mathf.Abs(x - 4) + Mathf.Abs(y - 4) <= 2 ? Color.white : new Color(1f, 0.78f, 0.25f));
            starTexture.Apply();
            generatedSprite = Sprite.Create(starTexture, new Rect(0, 0, 9, 9), Vector2.one * 0.5f, 9f);
        }
        else generatedSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        square = gameObject.AddComponent<SpriteRenderer>(); square.sprite = generatedSprite; square.sortingOrder = 5;
        transform.localScale = Vector3.one * size;
        GameObject halo = new GameObject("Glow"); halo.transform.SetParent(transform, false); halo.transform.localScale = Vector3.one * 1.7f;
        glow = halo.AddComponent<SpriteRenderer>(); glow.sprite = generatedSprite; glow.sortingOrder = 4;
        BoxCollider2D collider = gameObject.AddComponent<BoxCollider2D>(); collider.isTrigger = true;
        body = gameObject.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.position = Position();
    }
    private Vector2 Position()
    {
        float depth = Mathf.Abs(view.transform.position.z - player.transform.position.z);
        Vector3 point = view.ViewportToWorldPoint(new Vector3(viewportPosition.x, viewportPosition.y, depth));
        return new Vector2(point.x, point.y);
    }
    private void FixedUpdate()
    {
        if (player == null || view == null || player.manager == null || player.manager.isGameOver) { Destroy(gameObject); return; }
        age += Time.fixedDeltaTime;
        body.MovePosition(body.position + worldVelocity * Time.fixedDeltaTime);
        float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(age / 0.7f, (duration - age) / 0.7f));
        square.color = new Color(1f, 1f, 1f, fade * 0.9f);
        glow.color = new Color(0.85f, 0.95f, 1f, fade * 0.18f);
        if (age >= duration) Destroy(gameObject);
    }
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed || player == null || other.gameObject != player.gameObject || player.manager.isGameOver) return;
        consumed = true;
        if (starTexture != null)
        {
            player.BoostUp(75f);
            Destroy(gameObject);
            return;
        }
        Rigidbody2D target = player.GetComponent<Rigidbody2D>();
        target.linearVelocity = new Vector2(target.linearVelocity.x, 0f);
        target.AddForce(Vector2.up * player.LokiJumpImpulse, ForceMode2D.Impulse);
        Destroy(gameObject);
    }
    private void OnDestroy() { if (generatedSprite != null) Destroy(generatedSprite); if (starTexture != null) Destroy(starTexture); }
}
