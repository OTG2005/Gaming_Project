using System.Collections.Generic;
using UnityEngine;
using DragonHunt.Level4;

public class PlayerAttack : MonoBehaviour
{
    public KeyCode attackKey;
    public int damage = 25;
    public float range = 0.9f;
    public float hitDelay = 0.15f;
    public float cooldown = 0.4f;
    public LayerMask enemyLayers;
    public Vector2 offset = new Vector2(0.7f, 0.3f);
    public bool useAnimationEvent;
    public bool IsWindingUp => swingPending;

    SpriteRenderer sprite;
    Animator animator;
    PlayerHealth health;
    float cooldownTimer;
    bool swingPending;
    readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (PauseMenu.IsPaused || (health != null && health.IsDead)) return;
        cooldownTimer -= Time.deltaTime;
        if (Input.GetKeyDown(attackKey)) StartSwing();
    }

    void StartSwing()
    {
        if (cooldownTimer > 0f || PauseMenu.IsPaused || (health != null && health.IsDead)) return;
        cooldownTimer = cooldown;

        if (useAnimationEvent)
        {
            swingPending = true;
            animator.Play("Base Layer.hit", 0, 0f);
            SoundManager.Play("axe_swing");
        }
        else
        {
            Invoke(nameof(DoHit), hitDelay);
        }
    }

    // Called by the contact frame in Level 2's attack clip.
    public void OnAxeImpact()
    {
        if (!useAnimationEvent || !swingPending) return;
        swingPending = false;
        if (health == null || !health.IsDead) DoHit();
    }

    void OnDisable()
    {
        swingPending = false;
    }

    Vector2 HitPoint(float facing)
    {
        return (Vector2)transform.position + new Vector2(offset.x * facing, offset.y);
    }

    void DoHit()
    {
        float facing = sprite != null && sprite.flipX ? -1f : 1f;
        bool hitSoundPlayed = false;
        hitTargets.Clear();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(HitPoint(facing), range, enemyLayers))
        {
            IDamageable target = collider.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            if (useAnimationEvent)
            {
                bool cageBehind = target is DragonCage && (collider.bounds.center.x - transform.position.x) * facing <= 0f;
                if (cageBehind || !hitTargets.Add(target)) continue;

                if (!hitSoundPlayed && !(target is DragonCage))
                {
                    SoundManager.Play("axe_hit");
                    hitSoundPlayed = true;
                }
            }
            target.TakeDamage(damage, transform.position);
        }

        // Level 4 targets that are not on the Enemy layer / not IDamageable: Shield Bearers, barricades, village cages
        var shields = new HashSet<ShieldFighter>();
        var barricades = new HashSet<BreakableBarricade>();
        var cages = new HashSet<VillageDragonCage>();
        var rareCages = new HashSet<RareDragonCage>();
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(HitPoint(facing), range))
        {
            var rareCage = collider.GetComponentInParent<RareDragonCage>();
            if (rareCage != null && rareCages.Add(rareCage)) rareCage.OnAxeHit();

            var shield = collider.GetComponentInParent<ShieldFighter>();
            if (shield != null && shields.Add(shield)) shield.Hit(transform.position);

            var barricade = collider.GetComponentInParent<BreakableBarricade>();
            if (barricade != null && barricades.Add(barricade)) barricade.OnAxeHit(null);

            var cage = collider.GetComponentInParent<VillageDragonCage>();
            if (cage != null && cages.Add(cage)) cage.OnAxeHit(null);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        float facing = sprite != null && sprite.flipX ? -1f : 1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(HitPoint(facing), range);
    }
}