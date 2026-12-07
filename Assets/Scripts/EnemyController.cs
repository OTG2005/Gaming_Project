using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Super class for the Level 5 enemies (Lab 6, Exercise #19 "Create A Super Class For Your Enemies").
/// The Crossbow Hunter, the Warlord and their armies all inherit from it, so the shared things
/// live here once:
///   - maxSpeed, damage, sr and Flip()                     (Lab 6, Exercise #19)
///   - touching the enemy hurts Erik (OnTriggerEnter2D / OnCollisionEnter2D, Lab 6 Exercise #19)
///   - health + TakeDamage() so Erik's axe (PlayerAttack) and Astrid can hurt it
///   - the Speed / Height / Grounded animator parameters  (Lab 3, Exercises #08 and #09)
///   - "scripted" mode used by the BossScenario: the enemy waits, walks to a point, and only
///     fights once StartFight() is called.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour, IDamageable
{
    [Header("Enemy (Lab 6 super class)")]
    public float maxSpeed = 2f;             // walking / running speed
    public int damage = 10;                 // damage of the enemy's own attacks / bolts (and of touching him if "Damage On Touch" is on)
    [Tooltip("OFF: just touching an enemy doesn't hurt - only his attacks do (the Warlord's strikes, the bolts).")]
    public bool damageOnTouch = false;
    public SpriteRenderer sr;
    public int maxHealth = 50;
    public bool spriteFacesRight = true;    // all the sprite sheets face RIGHT
    public LayerMask groundLayer;           // tick "Ground"
    [Tooltip("Very heavy, so Erik and Astrid can't push the enemy around (Erik's mass is about 10).")]
    public float bodyMass = 1000f;

    [Header("Scenario")]
    [Tooltip("ON for the bosses: they don't fight until the BossScenario calls StartFight().")]
    public bool waitForScenario = false;
    public float scriptedMoveSpeed = 4.5f;  // speed when the scenario makes him walk somewhere

    [Header("Health bar (optional, bosses)")]
    public GameObject bossBarRoot;          // the whole bar - hidden until the fight starts
    public HealthBarUI bossBar;

    [Header("Defeat")]
    public bool fadeOutWhenDefeated = true; // army soldiers fade away, bosses stay on the floor
    public AudioClip defeatSfx;             // optional sound when it is defeated

    // ---- events (used by SpawnPoint, BossScenario, EnemyWave-style scripts)
    public System.Action<EnemyController> onDied;
    public System.Action<EnemyController> onDamaged;

    protected Rigidbody2D rb;
    protected Animator anim;
    protected Collider2D col;
    protected Transform player;
    protected PlayerHealth playerHealth;

    public int Health { get; protected set; }
    public bool IsDead { get; protected set; }
    public bool FightStarted { get; protected set; }
    /// Can Erik / Astrid hit it right now? (not while it is waiting for the scenario)
    public virtual bool IsTargetable { get { return !IsDead && (FightStarted || !waitForScenario); } }
    public float HealthPercent { get { return maxHealth > 0 ? (float)Mathf.Max(Health, 0) / maxHealth : 0f; } }

    // scripted walk (BossScenario)
    bool hasMoveTarget; float moveTargetX;
    public bool IsMoving { get { return hasMoveTarget; } }

    protected virtual void Reset() { groundLayer = LayerMask.GetMask("Ground"); }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        col = GetComponent<Collider2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        rb.freezeRotation = true;
        rb.useAutoMass = false;
        rb.mass = bodyMass;                     // the player doesn't push the enemies
        Health = maxHealth;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
        if (!waitForScenario) FightStarted = true;
    }

    protected virtual void Start()
    {
        playerHealth = FindObjectOfType<PlayerHealth>();
        if (playerHealth != null) player = playerHealth.transform;
    }

    // ------------------------------------------------------------------ Lab 6: Flip()
    //If true turn to false, if false turn to true
    public void Flip() { sr.flipX = !sr.flipX; }

    /// Turn to look left (dx < 0) or right (dx > 0).
    protected virtual void Face(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f) sr.flipX = spriteFacesRight ? dx < 0f : dx > 0f;
    }

    protected float FacingDir() { return (sr.flipX == spriteFacesRight) ? -1f : 1f; }

    // ------------------------------------------------------------------ scenario commands
    /// The fight begins: the enemy starts using its AI.
    public virtual void StartFight()
    {
        if (IsDead || FightStarted) return;
        FightStarted = true;
        hasMoveTarget = false;
        if (bossBarRoot != null) bossBarRoot.SetActive(true);
        UpdateBossBar();
    }

    /// The scenario takes control: the enemy waits (can't be hit, doesn't attack) until StartFight().
    public void HoldForScenario()
    {
        if (IsDead) return;
        waitForScenario = true;
        FightStarted = false;
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
    }

    /// Walk to a point on the X axis (used by the scenario: "the boss moves away").
    public void WalkTo(float x) { moveTargetX = x; hasMoveTarget = true; }

    /// Instantly place the enemy (e.g. just off-screen before he walks in).
    public void PlaceAt(Vector2 pos)
    {
        transform.position = new Vector3(pos.x, pos.y, transform.position.z);
        rb.velocity = Vector2.zero;
    }

    // ------------------------------------------------------------------ no collisions while the scenario moves him
    // While "pass through" is on, the boss doesn't collide with Erik, Astrid, Shadow or other enemies
    // (he still stands on the ground). The BossScenario turns it on at the start and off when the boss
    // has reached his waiting position.
    public bool PassThrough { get; private set; }
    readonly System.Collections.Generic.List<KeyValuePair<Collider2D, Collider2D>> ignoredPairs =
        new System.Collections.Generic.List<KeyValuePair<Collider2D, Collider2D>>();
    Coroutine passThroughRoutine;

    public void SetPassThrough(bool on)
    {
        if (on == PassThrough) return;
        PassThrough = on;
        if (on) passThroughRoutine = StartCoroutine(PassThroughLoop());
        else
        {
            if (passThroughRoutine != null) StopCoroutine(passThroughRoutine);
            passThroughRoutine = null;
            foreach (var pair in ignoredPairs)
                if (pair.Key != null && pair.Value != null) Physics2D.IgnoreCollision(pair.Key, pair.Value, false);
            ignoredPairs.Clear();
        }
    }

    System.Collections.IEnumerator PassThroughLoop()
    {
        while (PassThrough)                     // (keeps going after a boss is defeated: he lies there and nobody bumps into him)
        {
            // (re-checked every 0.2 s: the army spawns while the boss is still walking)
            var mine = GetComponentsInChildren<Collider2D>();
            foreach (var other in FindObjectsOfType<Collider2D>())
            {
                if (other == null || other.isTrigger || other.transform.IsChildOf(transform)) continue;
                if (((1 << other.gameObject.layer) & groundLayer.value) != 0) continue;     // he still stands on the ground
                if (other.GetComponentInParent<PlayerHealth>() == null && other.GetComponentInParent<Freya_Controller>() == null &&
                    other.GetComponentInParent<Shadow>() == null && other.GetComponentInParent<EnemyController>() == null) continue;
                foreach (var m in mine)
                {
                    if (m == null || m.isTrigger || Physics2D.GetIgnoreCollision(m, other)) continue;
                    Physics2D.IgnoreCollision(m, other, true);
                    ignoredPairs.Add(new KeyValuePair<Collider2D, Collider2D>(m, other));
                }
            }
            yield return new WaitForSeconds(0.2f);
        }
    }

    /// A defeated boss lies there and talks (moves his mouth and hand) while the defeat line plays.
    public void SetTalking(bool on) { AnimBool("Talking", on); }

    /// Turn towards Erik (used while the boss talks).
    public void LookAtPlayer() { if (player != null) Face(player.position.x - transform.position.x); }

    /// Called from FixedUpdate of the children: returns true while a scripted walk is going on.
    protected bool DoScriptedMove()
    {
        if (!hasMoveTarget) return false;
        float dx = moveTargetX - transform.position.x;
        // arrived - or the ground ends in front of him (never walk off the level)
        if (Mathf.Abs(dx) < 0.2f || (IsGrounded() && !HasGroundAhead(Mathf.Sign(dx))))
        {
            hasMoveTarget = false;
            rb.velocity = new Vector2(0f, rb.velocity.y);
            LookAtPlayer();
            return true;
        }
        Face(dx);
        rb.velocity = new Vector2(Mathf.Sign(dx) * scriptedMoveSpeed, rb.velocity.y);
        return true;
    }

    // ------------------------------------------------------------------ getting hit
    public virtual void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (IsDead || !IsTargetable) return;
        if (!BlocksHit(amount, fromPosition))
        {
            Health -= amount;
            UpdateBossBar();
            StartCoroutine(Flash(new Color(1f, 0.5f, 0.5f)));
            onDamaged?.Invoke(this);
            if (Health <= 0) { Die(); return; }
            OnHurt(fromPosition);
        }
    }

    /// Children can block a hit (the Warlord outside his openings). Return true = no damage.
    protected virtual bool BlocksHit(int amount, Vector2 from) { return false; }

    /// Children react to a hit (Hurt animation, cancel attack...).
    protected virtual void OnHurt(Vector2 from) { AnimTrigger("Hit"); }

    protected virtual void Die()
    {
        IsDead = true;
        Health = 0;
        if (waitForScenario)                    // a boss: falls over with his own sprite sheet (Dying -> DownIdle -> Talking)
        {
            AnimBool("BossDeath", true);
            AnimTrigger("BossDie");
        }
        AnimBool("Dead", true);                 // Any State -> Defeat (the armies)
        ClipPlayer.Play(defeatSfx);
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
        if (waitForScenario)
        {
            // a boss keeps falling until he lands (he may be killed in the air, e.g. during a jump),
            // but nobody can stand on him or push him: Erik, Freya and Shadow walk through him
            rb.isKinematic = false;
            rb.velocity = new Vector2(0f, Mathf.Min(rb.velocity.y, 0f));
            rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            SetPassThrough(true);
        }
        else
        {
            rb.velocity = Vector2.zero;
            rb.isKinematic = true;
            if (col != null) col.enabled = false;
        }
        onDied?.Invoke(this);
        if (fadeOutWhenDefeated) StartCoroutine(FadeOut());
    }

    System.Collections.IEnumerator FadeOut()
    {
        yield return new WaitForSeconds(0.9f);  // let the Defeat animation play first
        for (float a = 1f; a > 0f; a -= Time.deltaTime * 1.5f)
        { var c = sr.color; c.a = a; sr.color = c; yield return null; }
        Destroy(gameObject);
    }

    protected System.Collections.IEnumerator Flash(Color c)
    {
        sr.color = c;
        yield return new WaitForSeconds(0.1f);
        if (!(IsDead && fadeOutWhenDefeated)) sr.color = Color.white;   // (a boss that fell over must not stay red)
    }

    protected void UpdateBossBar() { if (bossBar != null) bossBar.SetValue(HealthPercent); }

    // ------------------------------------------------------------------ Lab 6: touching hurts Erik
    void OnTriggerEnter2D(Collider2D other)    { HurtPlayer(other); }
    void OnCollisionEnter2D(Collision2D c)     { HurtPlayer(c.collider); }
    void OnCollisionStay2D(Collision2D c)      { HurtPlayer(c.collider); }

    protected virtual void HurtPlayer(Collider2D other)
    {
        if (!damageOnTouch || IsDead || !FightStarted || damage <= 0) return;
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null) hp.TakeDamage(damage, transform.position);   // (PlayerHealth has its own immunity time)
    }

    // ------------------------------------------------------------------ helpers
    protected bool PlayerAvailable()
    {
        return player != null && player.gameObject.activeInHierarchy && (playerHealth == null || !playerHealth.IsDead);
    }

    // Lab 3: Speed / Height / Grounded drive the Animator
    protected void UpdateAnimator()
    {
        if (anim == null) return;
        anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
        anim.SetFloat("Height", rb.velocity.y);
        anim.SetBool("Grounded", IsDead || IsGrounded());
    }

    protected void AnimBool(string p, bool v)  { if (anim != null) anim.SetBool(p, v); }
    protected void AnimInt(string p, int v)    { if (anim != null) anim.SetInteger(p, v); }
    protected void AnimTrigger(string p)       { if (anim != null) anim.SetTrigger(p); }

    protected bool IsGrounded()
    {
        if (col == null) return true;
        Bounds b = col.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.8f, 0.1f), 0f, groundLayer);
    }

    protected bool HasGroundAt(float offsetX)
    {
        if (col == null) return true;
        Vector2 from = new Vector2(col.bounds.center.x + offsetX, col.bounds.min.y + 0.1f);
        return Physics2D.Raycast(from, Vector2.down, 2f, groundLayer);
    }

    protected bool HasGroundAhead(float dir)
    {
        float ext = col != null ? col.bounds.extents.x : 0.5f;
        return HasGroundAt(dir * (ext + 0.3f));
    }
}
