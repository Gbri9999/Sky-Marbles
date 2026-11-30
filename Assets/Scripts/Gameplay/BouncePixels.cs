using UnityEngine;

// Animate a visual child so the collider keeps its original size.
public class BouncePixels : MonoBehaviour
{
    private SpriteRenderer source, visual;
    private readonly SpriteRenderer[] sparks = new SpriteRenderer[8];
    private Sprite pixel;
    private float elapsed = 1f;
    private bool powerful;

    private void Awake()
    {
        source = GetComponent<SpriteRenderer>();
        if (source == null) { enabled = false; return; }
        visual = Child("Marble visual");
        visual.sharedMaterial = source.sharedMaterial;
        source.forceRenderingOff = true;
        pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), new Vector2(.5f,.5f),1);
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = Child("Bounce pixel");
            sparks[i].sprite = pixel;
            sparks[i].enabled = false;
        }
    }

    private SpriteRenderer Child(string label)
    {
        var child = new GameObject(label).AddComponent<SpriteRenderer>();
        child.transform.SetParent(transform,false);
        child.sortingLayerID = source.sortingLayerID;
        child.sortingOrder = source.sortingOrder;
        return child;
    }

    private Vector3 contact;
    public void Bounce(bool power, Vector3 point)
    {
        elapsed = 0f;
        powerful = power;
        contact = point;
    }

    private void LateUpdate()
    {
        visual.sprite = source.sprite;
        visual.color = source.color;
        visual.enabled = source.enabled;
        visual.flipX = source.flipX;
        visual.flipY = source.flipY;
        elapsed += Time.deltaTime;
        float squash = Mathf.Clamp01(1f - elapsed / .16f) * (powerful ? .28f : .15f);
        visual.transform.localScale = new Vector3(1f + squash,1f - squash,1f);
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i];
            spark.enabled = elapsed < .24f && (powerful || i % 2 == 0);
            if (!spark.enabled) continue;
            float angle = Mathf.PI * (i + .5f) / sparks.Length;
            spark.transform.position = contact + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle),0) * elapsed * (powerful ? 7 : 4);
            spark.transform.localScale = Vector3.one * (.07f / Mathf.Max(.01f,transform.lossyScale.x));
            spark.color = powerful ? Color.yellow : Color.white;
        }
    }

    private void OnDestroy()
    {
        if (pixel != null) Destroy(pixel);
        if (source != null) source.forceRenderingOff = false;
    }
}
