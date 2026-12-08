using UnityEngine;

public class FallingBeam : MonoBehaviour
{
    public int damage = 25;
    public float detectWidth = 10f;
    public float detectHeight = 8f;
    public float warnTime = 0.8f;
    public float fallGravity = 3f;
    public float resetDelay = 6f;
    public string creakSound = "dummy_hit_wood";
    public string crashSound = "dummy_hit_wood";

    Rigidbody2D body;
    PlayerHealth player;
    Vector3 startPosition;
    bool dropped;

    void Start()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.freezeRotation = true;
        startPosition = transform.position;
        player = FindObjectOfType<PlayerHealth>();

        Collider2D beamCollider = GetComponent<Collider2D>();
        RespawnManager respawn = FindObjectOfType<RespawnManager>();
        if (respawn == null) return;
        foreach (Collider2D companion in respawn.companions)
        {
            if (companion != null) Physics2D.IgnoreCollision(beamCollider, companion);
        }
    }

    void Update()
    {
        if (IsInvoking(nameof(Drop)))
        {
            transform.position = startPosition + Vector3.right * Mathf.Sin(Time.time * 80f) * 0.05f;
            return;
        }
        if (dropped || player == null || player.IsDead) return;

        Vector3 distance = startPosition - player.transform.position;
        if (Mathf.Abs(distance.x) < detectWidth / 2f && distance.y > 0f && distance.y < detectHeight)
        {
            SoundManager.Play(creakSound);
            Invoke(nameof(Drop), warnTime);
        }
    }

    void Drop()
    {
        dropped = true;
        transform.position = startPosition;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = fallGravity;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (body.bodyType != RigidbodyType2D.Dynamic) return;
        PlayerHealth health = collision.collider.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damage, transform.position);
        }
        else if (collision.gameObject.layer == LayerMask.NameToLayer("Ground"))
        {
            body.velocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
            SoundManager.Play(crashSound);
            Invoke(nameof(ResetBeam), resetDelay);
        }
    }

    void ResetBeam()
    {
        transform.position = startPosition;
        dropped = false;
    }
}
