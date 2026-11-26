using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class GameManager
{
    private GameObject laser;
    private Sprite laserSprite;
    private Sprite laserGlowSprite;
    private GameObject frostEffect;
    private Texture2D frostTexture;
    private Material frostMaterial;
    private readonly List<GameObject> gripObjects = new List<GameObject>();

        private IEnumerator Earthquake()
    {
        PlayGameplaySound(earthquakeSound);
        cameraMovement.Shake(2f, 0.25f);
        bool brokePlatform = false;
        float elapsed = 0f;
        float nextImpulse = 0f;
        while (elapsed < 2f && !isGameOver)
        {
            if (!brokePlatform && playerController.TryGetSupportingPlatform(out GameObject platform) &&
                platform.GetComponent<CyclopsCompanion>() == null)
            {
                PlatformFracture.Play(platform, eventRandom);
                platform.SetActive(false);
                Destroy(platform);
                brokePlatform = true;
            }

            if (elapsed >= nextImpulse)
            {
                float push = Mathf.Lerp(-1.5f, 1.5f, (float)eventRandom.NextDouble());
                playerBody.AddForce(Vector2.right * push, ForceMode2D.Impulse);
                nextImpulse += 0.2f;
            }

            yield return new WaitForFixedUpdate();
            elapsed += Time.fixedDeltaTime;
        }
    }

    private IEnumerator Mirror()
    {
        yield return Flip(true);
        yield return new WaitForSeconds(2.3f);
        yield return Flip(false);
    }

    private IEnumerator Flip(bool mirrored)
    {
        float elapsed = 0f;
        while (elapsed < 0.35f)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / 0.35f);
            cameraMovement.SetMirrorScale((mirrored ? 1f : -1f) * Mathf.Cos(progress * Mathf.PI));
            playerController.controlsMirrored = mirrored ? progress >= 0.5f : progress < 0.5f;
            yield return null;
        }
        cameraMovement.SetMirror(mirrored);
        playerController.controlsMirrored = mirrored;
    }

    private void PrepareLaserSprites()
    {
        if (laserSprite != null) return;
        Texture2D white = Texture2D.whiteTexture;
        laserSprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[32 * 32];
        for (int i = 0; i < pixels.Length; i++)
        {
            float fade = 1f - Mathf.Abs((i % 32 - 15.5f) / 15.5f);
            pixels[i] = new Color32(255, 255, 255, (byte)(255f * fade * fade));
        }
        texture.SetPixels32(pixels);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.Apply(false, true);
        laserGlowSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
    }

    private IEnumerator Lasers()
    {
        PrepareLaserSprites();
        float lastPlayerX = player.position.x;
        float side = Mathf.Abs(lastPlayerX) > 2.2f ? -Mathf.Sign(lastPlayerX) :
            (eventRandom.NextDouble() < 0.5 ? -1f : 1f);

        laser = new GameObject("Lasers");
        laser.transform.SetParent(cameraMovement.transform, false);
        laser.transform.localPosition = new Vector3(0f, 0f, 10f);
        SpriteRenderer[] beams = new SpriteRenderer[2];
        SpriteRenderer[] glows = new SpriteRenderer[2];
        Transform[] sparks = new Transform[2];

        for (int i = 0; i < 2; i++)
        {
            GameObject ray = new GameObject("Laser");
            ray.transform.SetParent(laser.transform, false);
            float distance = i == 0
                ? Mathf.Lerp(0.9f, 1.4f, (float)eventRandom.NextDouble())
                : Mathf.Lerp(1.9f, 2.6f, (float)eventRandom.NextDouble());
            ray.transform.localPosition = new Vector3(Mathf.Clamp(lastPlayerX + side * distance, -4.3f, 4.3f), 0f, 0f);
            ray.transform.localScale = new Vector3(0.16f, 12f, 1f);

            beams[i] = ray.AddComponent<SpriteRenderer>();
            beams[i].sprite = laserSprite;
            beams[i].color = new Color(1f, 0.06f, 0.05f, 0.8f);
            beams[i].sortingOrder = 21;

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(ray.transform, false);
            glow.transform.localScale = new Vector3(7f, 1f, 1f);
            SpriteRenderer halo = glow.AddComponent<SpriteRenderer>();
            halo.sprite = laserGlowSprite;
            halo.color = new Color(1f, 0.05f, 0.04f, 0.6f);
            halo.sortingOrder = 20;
            glows[i] = halo;

            GameObject core = new GameObject("Core");
            core.transform.SetParent(ray.transform, false);
            core.transform.localScale = new Vector3(0.3f, 1f, 1f);
            SpriteRenderer center = core.AddComponent<SpriteRenderer>();
            center.sprite = laserSprite;
            center.color = new Color(0.8f, 1f, 1f);
            center.sortingOrder = 22;
            center.enabled = false;

            GameObject spark = new GameObject("Spark");
            spark.transform.SetParent(ray.transform, false);
            spark.transform.localScale = new Vector3(3f, 0.03f, 1f);
            SpriteRenderer flash = spark.AddComponent<SpriteRenderer>();
            flash.sprite = laserGlowSprite;
            flash.color = new Color(0.8f, 1f, 1f, 0.9f);
            flash.sortingOrder = 23;
            flash.enabled = false;
            sparks[i] = spark.transform;

            BoxCollider2D hitbox = ray.AddComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.enabled = false;
        }
        float elapsed = 0f;
        while (elapsed < 1.2f)
        {
            elapsed += Time.deltaTime;
            float flash = Mathf.PingPong(elapsed * 5f, 1f) > 0.5f ? 1f : 0.18f;
            for (int i = 0; i < beams.Length; i++)
            {
                beams[i].color = new Color(1f, 0.06f, 0.05f, 0.8f * flash);
                glows[i].color = new Color(1f, 0.05f, 0.04f, 0.6f * flash);
            }
            yield return null;
        }

        if (isGameOver) yield break;
        for (int i = 0; i < beams.Length; i++)
        {
            Transform ray = beams[i].transform;
            ray.localScale = new Vector3(0.22f, 12f, 1f);
            beams[i].color = new Color(0.05f, 0.85f, 1f, 0.9f);
            glows[i].color = new Color(0.1f, 0.7f, 1f, 0.75f);
            ray.GetChild(1).GetComponent<SpriteRenderer>().enabled = true;
            sparks[i].GetComponent<SpriteRenderer>().enabled = true;
            ray.GetComponent<BoxCollider2D>().enabled = true;
        }
        elapsed = 0f;
        while (elapsed < 2.2f)
        {
            elapsed += Time.deltaTime;
            for (int i = 0; i < beams.Length; i++)
            {
                glows[i].transform.localScale = new Vector3(5f + 0.7f * Mathf.Sin(elapsed * 14f + i), 1f, 1f);
                sparks[i].localPosition = new Vector3(0f, Mathf.Repeat(elapsed * 0.9f + i * 0.5f, 1f) - 0.5f, 0f);
            }
            yield return null;
        }
        Destroy(laser);
        laser = null;
    }

    public bool IsLaser(Collider2D other) => laser != null && other.transform.parent == laser.transform;

    private IEnumerator Frost()
    {
        frostEffect = new GameObject("Frost Particles");
        frostEffect.transform.SetParent(cameraMovement.transform, false);
        frostEffect.transform.localPosition = new Vector3(0f, 0f, 10f);

        ParticleSystem particles = frostEffect.AddComponent<ParticleSystem>();

        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        if (frostTexture == null)
        {
            const int size = 15;
            frostTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int dx = Mathf.Abs(x - 7);
                int dy = Mathf.Abs(y - 7);
                bool core = (dx <= 1 && dy <= 5) || (dy <= 1 && dx <= 5);
                bool branches = (dx == dy && dx >= 2 && dx <= 5) ||
                    (dx == 2 && dy == 5) || (dy == 2 && dx == 5);
                if (core || branches)
                    pixels[y * size + x] = core ? new Color32(235, 250, 255, 255) : new Color32(156, 220, 255, 255);
            }
            frostTexture.SetPixels32(pixels);
            frostTexture.filterMode = FilterMode.Point;
            frostTexture.wrapMode = TextureWrapMode.Clamp;
            frostTexture.Apply();
        }
        if (frostMaterial == null)
        {
            frostMaterial = new Material(Shader.Find("Sprites/Default"));
            frostMaterial.mainTexture = frostTexture;
        }
        renderer.sharedMaterial = frostMaterial;

        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.stopAction = ParticleSystemStopAction.None;
        main.loop = true;
        main.duration = 5f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = 4f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        main.startSize3D = false;
        main.maxParticles = 350;

        main.startColor = Color.white;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 48f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(18f, 1f, 0.1f);
        shape.position = new Vector3(0f, 6f, 0f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;

        AnimationCurve horizontalCurve = new AnimationCurve(
            new Keyframe(0f, -0.35f),
            new Keyframe(1f, 0.35f)
        );

        AnimationCurve verticalCurve = new AnimationCurve(
            new Keyframe(0f, -6f),
            new Keyframe(1f, -5f)
        );

        AnimationCurve depthCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(1f, 0f)
        );

        velocity.x = new ParticleSystem.MinMaxCurve(1f, horizontalCurve);
        velocity.y = new ParticleSystem.MinMaxCurve(1f, verticalCurve);
        velocity.z = new ParticleSystem.MinMaxCurve(1f, depthCurve);
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;

        Gradient fadeGradient = new Gradient();
        fadeGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.55f, 0.85f, 1f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.9f, 0f),
                new GradientAlphaKey(0.8f, 0.75f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = new ParticleSystem.MinMaxGradient(fadeGradient);

        ParticleSystemRenderer particleRenderer = particles.GetComponent<ParticleSystemRenderer>();

        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.sharedMaterial = frostMaterial;
        particleRenderer.sortingLayerName = "Default";
        particleRenderer.sortingOrder = 100;

        particles.Play(true);
        playerController.ApplyFrostSlowdown(0.6f);
        yield return new WaitForSeconds(6f);
        ClearFrost();
    }

    private void ClearFrost()
    {
        if (playerController != null) playerController.ClearFrostSlowdown();
        if (frostEffect != null) Destroy(frostEffect);
        frostEffect = null;
    }

    private IEnumerator Grip(EventData eventData)
    {
        if (eventData == null || eventData.eventPrefab == null)
        {
            yield break;
        }

        GameObject leftWall = GameObject.FindGameObjectWithTag("Wall1");
        GameObject rightWall = GameObject.FindGameObjectWithTag("Wall2");

        if (leftWall == null || rightWall == null)
        {
            yield break;
        }

        Collider2D leftCollider = leftWall.GetComponent<Collider2D>();
        Collider2D rightCollider = rightWall.GetComponent<Collider2D>();

        if (leftCollider == null || rightCollider == null)
        {
            yield break;
        }

        Camera cam = Camera.main;

        if (cam == null)
        {
            yield break;
        }

        ClearGrip();

        float leftEdge = leftCollider.bounds.max.x;
        float rightEdge = rightCollider.bounds.min.x;

        if (rightEdge <= leftEdge)
        {
            yield break;
        }

        float laneWidth = (rightEdge - leftEdge) / 3f;

        float playerZ = player != null ? player.position.z : 0f;
        float cameraDepth = Mathf.Abs(cam.transform.position.z - playerZ);
        float bottomY = cam.ViewportToWorldPoint(new Vector3(0.5f, 0f, cameraDepth)).y;
        int firstSafeLane = eventRandom.Next(3);
        int secondSafeLane = (firstSafeLane + 1 + eventRandom.Next(2)) % 3;
        yield return SpawnGripWave(eventData, leftEdge, laneWidth, playerZ, cam, cameraDepth, firstSafeLane);
        yield return new WaitForSeconds(1f);
        yield return SpawnGripWave(eventData, leftEdge, laneWidth, playerZ, cam, cameraDepth, secondSafeLane);

        while (gripObjects.Exists(obj => obj != null && obj.transform.position.y > bottomY - 1f))
        {
            yield return null;
        }

        ClearGrip();
    }

    private IEnumerator SpawnGripWave(EventData eventData, float leftEdge, float laneWidth, float playerZ, Camera cam, float cameraDepth, int safeLane)
    {
        List<GameObject> wave = new List<GameObject>();

        for (int lane = 0; lane < 3; lane++)
        {
            if (lane == safeLane) continue;
        
            float x = leftEdge + laneWidth * (lane + 0.5f);

            GameObject grip = Instantiate(eventData.eventPrefab, new Vector3(x, 0f, playerZ), Quaternion.identity);
            SpriteRenderer sprite = grip.GetComponent<SpriteRenderer>();
            BoxCollider2D box = grip.GetComponent<BoxCollider2D>();

            if (box == null) box = grip.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            if (sprite != null && sprite.sprite != null)
            {
                Bounds spriteBounds = sprite.sprite.bounds;
                box.size = new Vector2(spriteBounds.size.x * 0.65f, spriteBounds.size.y * 0.75f);
                box.offset = new Vector2(spriteBounds.center.x, -spriteBounds.center.y);
            }
            box.enabled = false;

            Rigidbody2D body = grip.GetComponent<Rigidbody2D>();

            if (body == null) body = grip.AddComponent<Rigidbody2D>();

            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0.75f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            gripObjects.Add(grip);
            wave.Add(grip);
        }

        float elapsed = 0f;
        while (elapsed < 1f && !isGameOver && cam != null)
        {
            float top = cam.ViewportToWorldPoint(new Vector3(0.5f, 1f, cameraDepth)).y;
            foreach (GameObject grip in wave)
            {
                if (grip == null) continue;
                SpriteRenderer sprite = grip.GetComponent<SpriteRenderer>();
                float height = sprite != null ? sprite.bounds.size.y : 0f;
                float centerOffset = sprite != null ? sprite.bounds.center.y - grip.transform.position.y : 0f;
                Vector3 position = grip.transform.position;
                float entrance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / 0.3f));
                position.y = top + height * Mathf.Lerp(0.55f, 0.25f, entrance) - centerOffset;
                grip.transform.position = position;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        foreach (GameObject grip in wave)
        {
            if (grip == null) continue;
            grip.GetComponent<BoxCollider2D>().enabled = true;
            grip.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Dynamic;
        }
    }

    private void ClearGrip()
    {
        foreach (GameObject grip in gripObjects)
        {
            if (grip != null) Destroy(grip);
        }

        gripObjects.Clear();
    }

}
