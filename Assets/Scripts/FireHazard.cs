using UnityEngine;

public class FireHazard : MonoBehaviour
{
    public int damage = 10;
    public bool pulsing;
    public float onTime = 2f;
    public float offTime = 1.5f;
    public float warnTime = 0.6f;
    public float startDelay;
    public SpriteRenderer flameSprite;

    Collider2D fireCollider;
    float timer;

    void Start()
    {
        fireCollider = GetComponent<Collider2D>();
        if (flameSprite == null) flameSprite = GetComponent<SpriteRenderer>();
        timer = -startDelay;
        if (pulsing) ShowFlame();
    }

    void Update()
    {
        if (!pulsing) return;
        timer += Time.deltaTime;
        ShowFlame();
    }

    void ShowFlame()
    {
        float cycle = onTime + offTime;
        float phase = cycle > 0f ? timer % cycle : 0f;
        bool burning = timer >= 0f && phase < onTime;
        bool warning = timer < 0f ? timer >= -warnTime : phase >= cycle - warnTime;

        fireCollider.enabled = burning;
        if (flameSprite == null) return;
        Color color = flameSprite.color;
        color.a = burning ? 1f : 0f;
        if (!burning && warning) color.a = 0.35f;
        flameSprite.color = color;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (fireCollider.enabled && player != null) player.TakeDamage(damage, transform.position);
    }
}
