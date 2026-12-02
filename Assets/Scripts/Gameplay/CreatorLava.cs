using System.Collections;
using UnityEngine;

// Short-lived visual effects; lava particles never affect the player or Tuffy.
public class CreatorLava : MonoBehaviour
{
    private const float BurnDuration = 0.85f;

    public static void Burn(GameObject platform)
    {
        if (platform == null || platform.GetComponent<CreatorLava>() != null) return;
        var burn = platform.AddComponent<CreatorLava>();
        burn.StartCoroutine(burn.BurnPlatform());
    }

    private IEnumerator BurnPlatform()
    {
        var renderers = GetComponentsInChildren<SpriteRenderer>();
        var original = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) original[i] = renderers[i].color;
        var collider = GetComponent<Collider2D>();
        Vector3 center = collider != null ? collider.bounds.center : transform.position;
        float width = collider != null ? collider.bounds.size.x : 1f;
        Emit(center, Mathf.Clamp(width, .3f, 4f), 20, false);
        float elapsed = 0f;
        while (elapsed < BurnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / BurnDuration);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null)
                {
                    Color c = Color.Lerp(original[i], new Color(.95f, .16f, .025f, original[i].a), Mathf.Min(1f, t * 2f));
                    c.a = original[i].a * (1f - Mathf.Max(0f, (t - .45f) / .55f));
                    renderers[i].color = c;
                }
            yield return null;
        }
        Destroy(gameObject);
    }

    public static void Drops(Vector3 position) => Emit(position + Vector3.down * .35f, .5f, 14, true);

    private static void Emit(Vector3 position, float width, int count, bool falling)
    {
        var effect = new GameObject(falling ? "Creator lava droplets" : "Burning platform embers");
        effect.transform.position = position;
        var particles = effect.AddComponent<ParticleSystem>();
        // Newly added particle systems may already be playing in Play Mode.
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false; main.loop = false; main.duration = .12f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(.06f, .16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f,.18f,.01f), new Color(1f,.75f,.05f));
        main.gravityModifier = falling ? 1.4f : -.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission; emission.rateOverTime = 0f;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(width, .1f, .1f);
        effect.transform.rotation = Quaternion.Euler(falling ? 180f : 0f, 0f, 0f);
        var renderer = effect.GetComponent<ParticleSystemRenderer>(); renderer.sortingOrder = 8;
        particles.Play(); particles.Emit(count);
        Destroy(effect, 1.5f);
    }
}
