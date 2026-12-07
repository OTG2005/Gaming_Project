using UnityEngine;

/// FREYA TALKS when Erik walks into this area.
/// - "Line" is the TEXT shown in Freya's speech bubble (through your FreyaCallout).
/// - "Voice Sound" is the NAME of an audio file in Assets/Resources/Audio (e.g. freya_get_him_out).
/// SET UP: Create Empty -> BoxCollider2D (Is Trigger ON, size about 1 x 6) -> this script.
[RequireComponent(typeof(Collider2D))]
public class FreyaSpeakTrigger : MonoBehaviour
{
    [TextArea] public string line = "Get him out of there!";
    public string voiceSound = "freya_get_him_out";
    [Range(0f, 1f)] public float volume = 1f;
    public bool onlyOnce = true;
    bool done;

    void Reset() { GetComponent<Collider2D>().isTrigger = true; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done && onlyOnce) return;
        if (other.GetComponentInParent<PlayerHealth>() == null) return;   // only Erik
        done = true;
        FreyaSays.Line(line);
        if (!string.IsNullOrEmpty(voiceSound)) SoundManager.Play(voiceSound, volume);
    }
}
