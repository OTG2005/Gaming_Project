using UnityEngine;

/// <summary>Hidden pickup: heals Erik and counts as found. Needs a Collider2D (Is Trigger).
/// Plays the "silver_rune_pickup" sound (Assets/Resources/Audio) through the SoundManager.</summary>
[RequireComponent(typeof(Collider2D))]
public class SilverRune : MonoBehaviour
{
    public int healAmount = 20;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;
    [Tooltip("Sound file name in Assets/Resources/Audio, played when Erik picks the rune up")]
    public string pickupSoundName = "silver_rune_pickup";
    public AudioSource pickupSound;        // optional: plays this instead (put it on another object - this one gets turned off)

    public static int foundThisLevel;      // read this for the end-of-level score
    Vector3 start;

    void Reset() { GetComponent<Collider2D>().isTrigger = true; }
    void Start() { start = transform.position; }

    void Update()
    {
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp == null) return;
        hp.Heal(healAmount);
        foundThisLevel++;
        if (pickupSound != null) pickupSound.Play();
        else if (!string.IsNullOrEmpty(pickupSoundName)) SoundManager.Play(pickupSoundName);
        gameObject.SetActive(false);
    }
}
