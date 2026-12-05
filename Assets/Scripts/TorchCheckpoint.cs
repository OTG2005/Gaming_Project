using UnityEngine;

public class TorchCheckpoint : MonoBehaviour
{
    public SpriteRenderer postRenderer;
    public Sprite unlitSprite;
    public Sprite litSprite;
    public bool startLit;
    public AudioSource lightSound;
    public string lightSoundKey;

    bool reached;

    void Start()
    {
        if (postRenderer == null) postRenderer = GetComponent<SpriteRenderer>();
        if (startLit) Activate(false);
        else if (postRenderer != null && unlitSprite != null) postRenderer.sprite = unlitSprite;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (!reached && player != null && !player.IsDead) Activate(true);
    }

    void Activate(bool playSound)
    {
        reached = true;
        RespawnManager manager = FindObjectOfType<RespawnManager>();
        if (manager != null) manager.SetCheckpoint(transform);
        if (postRenderer != null && litSprite != null) postRenderer.sprite = litSprite;

        if (!playSound) return;
        if (lightSound != null) lightSound.Play();
        else if (!string.IsNullOrEmpty(lightSoundKey)) SoundManager.Play(lightSoundKey);
    }
}
