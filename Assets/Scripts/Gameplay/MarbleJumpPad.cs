using UnityEngine;

public class MarbleJumpPad : MonoBehaviour
{
    public enum Kind { Candy, Winner, Crayon, Piano }
    public Kind kind;
    [SerializeField] private AudioClip pianoC;

    private void Awake()
    {
        if (kind != Kind.Crayon) return;
        var effector = gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 120f;
        GetComponent<Collider2D>().usedByEffector = true;
    }

    public void BreakCrayon()
    {
        GetComponent<Collider2D>().enabled = false;
        PlatformFracture.Play(gameObject, new System.Random());
        Destroy(gameObject);
    }

    private static readonly int[] Semitones = { 0, 2, 4, 5, 7 };
    public void PlayNote(int index)
    {
        if (pianoC == null) return;
        var source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.pitch = Mathf.Pow(2f, Semitones[index] / 12f);
        source.PlayOneShot(pianoC, GameAudioSettings.SoundEffectsVolume);
    }
}
