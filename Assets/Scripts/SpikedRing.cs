using UnityEngine;

public class SpikedRing : MonoBehaviour, IDamageable
{
    public int damage = 15;
    public float spinSpeed = 720f;
    public float lifetime = 4f;
    public LayerMask groundLayer;
    public string hitSound = "sfx_trap_snap";

    Rigidbody2D body;
    Collider2D ringCollider;
    Vector2 velocity;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        ringCollider = GetComponent<Collider2D>();
    }

    public void Launch(Vector2 direction, float speed)
    {
        velocity = direction.normalized * speed;
        Destroy(gameObject, lifetime);
    }

    void FixedUpdate()
    {
        body.MovePosition(body.position + velocity * Time.fixedDeltaTime);
        body.MoveRotation(body.rotation + spinSpeed * Time.fixedDeltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!ringCollider.enabled) return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        bool hitGround = !other.isTrigger && (groundLayer.value & (1 << other.gameObject.layer)) != 0;
        if (player == null && !hitGround) return;

        if (player != null)
        {
            player.TakeDamage(damage, transform.position);
            SoundManager.Play(hitSound);
        }
        BreakRing();
    }

    public void TakeDamage(int amount, Vector2 from)
    {
        BreakRing();
    }

    void BreakRing()
    {
        ringCollider.enabled = false;
        Destroy(gameObject);
    }
}
