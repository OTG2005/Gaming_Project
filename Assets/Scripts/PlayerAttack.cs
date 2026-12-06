
using UnityEngine;
using DragonHunt.Level4;

/// <summary>
/// Makes Erik's axe hit enemies, Shield Bearers,
/// barricades and village cages.
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    public KeyCode attackKey = KeyCode.X;
    public int damage = 25;
    public float range = 0.9f;
    public float hitDelay = 0.15f;
    public float cooldown = 0.4f;
    public LayerMask enemyLayers;
    public Vector2 offset = new Vector2(0.7f, 0.3f);

    SpriteRenderer sr;
    PlayerHealth health;
    float cooldownTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (PauseMenu.IsPaused ||
            (health != null && health.IsDead))
            return;

        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (cooldownTimer <= 0f &&
            Input.GetKeyDown(attackKey))
        {
            Debug.Log("ATTACK key pressed");

            cooldownTimer = cooldown;
            Invoke(nameof(DoHit), hitDelay);
        }
    }

    Vector2 HitPoint()
    {
        float dir = (sr != null && sr.flipX) ? -1f : 1f;

        return (Vector2)transform.position +
               new Vector2(offset.x * dir, offset.y);
    }

    void DoHit()
    {
        // Detect enemies on the Enemy layer.
        foreach (var col in Physics2D.OverlapCircleAll(
            HitPoint(), range, enemyLayers))
        {
            // Normal enemies.
            var target = col.GetComponentInParent<IDamageable>();

            if (target != null)
                target.TakeDamage(damage, transform.position);
        }

        // Detect all nearby objects, regardless of layer.
        var all = Physics2D.OverlapCircleAll(HitPoint(), range);

        Debug.Log("DoHit: circle overlaps " + all.Length + " colliders");

        foreach (var col in all)
        {
            Debug.Log("Overlap: " + col.name);

            // NEW: Detect Shield Bearer directly.
            var shield = col.GetComponentInParent<ShieldFighter>();

            if (shield != null)
            {
                Debug.Log("SHIELD BEARER HIT!");

                shield.Hit(transform.position);
            }

            // Barricades.
            var barricade =
                col.GetComponentInParent<BreakableBarricade>();

            if (barricade != null)
                barricade.OnAxeHit(null);

            // Village cages.
            var cage =
                col.GetComponentInParent<VillageDragonCage>();

            if (cage != null)
                cage.OnAxeHit(null);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (sr == null)
            sr = GetComponent<SpriteRenderer>();

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(HitPoint(), range);
    }
}
