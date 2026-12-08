using UnityEngine;

/// <summary>
/// Freya - Erik's AI ally (report 3.1 / 4.1.3): follows Erik, fights hunters next to him,
/// and cannot be defeated. Her speech bubble is the separate FreyaCallout script (put both on her).
///
/// What she does every frame:
///   1. If Erik is far away (fell behind, or Erik respawned at a checkpoint) -> she appears next to him.
///   2. If ANY enemy is within her engage range -> she goes and fights it, and does NOT follow
///      Erik (or teleport to him) until no enemies are left in that range.
///   3. Otherwise she follows Erik, staying a little behind him, and jumps when Erik is higher,
///      when a wall is in her way, or to cross a gap Erik already crossed.
///
/// Setup on the Freya object: Rigidbody2D (Freeze Rotation Z), Collider2D, Animator
/// (freya_spritesheet_0 1), this script. Set Ground Layer = Ground and Enemy Layers = Enemy.
///
/// Animator parameters used: Speed (float), Height (float), Grounded (bool), Attack (trigger), Hit (trigger)
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Freya_Controller : MonoBehaviour
{
    [Header("Following Erik")]
    public Transform player;                // Erik (found automatically if empty)
    public float followDistance = 1.8f;     // how far behind Erik she stays
    public float runSpeed = 5f;
    public float catchUpSpeed = 7.5f;       // faster when she is far behind
    public float teleportDistance = 14f;    // further than this -> she appears next to Erik

    [Header("Jumping")]
    public float jumpSpeed = 9f;
    public float jumpCooldown = 0.5f;

    [Header("Fighting")]
    public LayerMask enemyLayers;           // tick "Enemy"
    public float engageRange = 9f;          // any enemy this close to her -> she goes and fights it
    public float maxHeightDifference = 4f;  // ignores enemies far above / below her (other platforms)
    public float attackRange = 1.3f;
    public int damage = 15;                 // a bit weaker than Erik's axe (25)
    public float attackCooldown = 0.9f;
    public float hitDelay = 0.25f;          // wait until the sword swing lands in the animation

    [Header("Ground")]
    public LayerMask groundLayer;           // tick "Ground"

    [Header("Optional")]
    public bool spriteFacesRight = true;
    public FreyaCallout callout;            // her speech bubble (found on her if empty)

    Rigidbody2D rb; SpriteRenderer sr; Animator anim; Collider2D col;
    Transform target;                       // the hunter she is fighting right now
    Collider2D targetCol;
    float attackTimer, jumpTimer, hitReactTimer;
    bool grounded;

    // Default layers when the script is added
    void Reset()
    {
        groundLayer = LayerMask.GetMask("Ground");
        enemyLayers = LayerMask.GetMask("Enemy");
    }

    Dialogue bossDialogue;

    // Gets the components and default layers
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>(); col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        if (enemyLayers.value == 0) enemyLayers = LayerMask.GetMask("Enemy");
        if (callout == null) callout = GetComponent<FreyaCallout>();
    }

    // Finds Erik and lets them walk through each other
    void Start()
    {
        bossDialogue = FindObjectOfType<Dialogue>();
        if (player == null)
        {
            var p = FindObjectOfType<PlayerHealth>();
            if (p != null) player = p.transform;
        }
        // Freya and Erik walk through each other instead of pushing each other around
        if (player != null && col != null)
            foreach (var c in player.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(col, c);
    }

    // ------------------------------------------------------------------ brain (every frame)
    // Picks a target, attacks when close, teleports to Erik if too far
    void Update()
    {
        UpdateAnimator();
        if (player == null) return;
        if (DialogueManager.SomeoneIsTalking(bossDialogue)) return;

        grounded = IsGrounded();
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (jumpTimer > 0f) jumpTimer -= Time.deltaTime;
        if (hitReactTimer > 0f) hitReactTimer -= Time.deltaTime;

        // 0. a boss is talking: she walks to her talk spot and waits there (no fighting)
        if (talkHold) { target = null; return; }

        // 1. pick an enemy to fight (she fights even while Erik is away / respawning)
        target = FindTarget();

        // 2. nothing to fight: Erik is respawning -> wait; Erik too far -> appear next to him
        if (target == null)
        {
            if (!player.gameObject.activeInHierarchy) return;
            if (Vector2.Distance(transform.position, player.position) > teleportDistance) { TeleportToErik(); return; }
        }
        if (target != null)
        {
            float dx = target.position.x - transform.position.x;
            Face(dx);
            if (GapToTarget() <= attackRange * 0.6f && attackTimer <= 0f) StartAttack();
        }
    }

    // ------------------------------------------------------------------ movement (physics)
    // Moves toward the target or follows behind Erik, jumping when needed
    void FixedUpdate()
    {
        if (player == null) { StopX(); return; }
        if (hitReactTimer > 0f) return;                    // being knocked back
        if (talkHold) { MoveToTalkSpot(); return; }        // walking to / standing at her talk spot comes first
        if (DialogueManager.SomeoneIsTalking(bossDialogue)) { StopX(); return; }
        if (target == null && !player.gameObject.activeInHierarchy) { StopX(); return; }

        float goalX, speed = runSpeed;
        if (target != null)
        {
            float side = Mathf.Sign(transform.position.x - target.position.x);
            goalX = target.position.x + side * (HalfWidth(targetCol) + HalfWidth(col) + 0.2f);
        }
        else
        {
            // stand a little BEHIND Erik (behind = opposite to where he is looking)
            var erikSr = player.GetComponent<SpriteRenderer>();
            float erikFacing = (erikSr != null && erikSr.flipX) ? -1f : 1f;
            goalX = player.position.x - erikFacing * followDistance;
            if (Mathf.Abs(player.position.x - transform.position.x) > followDistance * 3f) speed = catchUpSpeed;
        }

        float dx = goalX - transform.position.x;
        if (Mathf.Abs(dx) < 0.25f) { StopX(); if (target == null) FaceErik(); return; }

        float move = Mathf.Sign(dx);
        rb.velocity = new Vector2(move * speed, rb.velocity.y);
        if (target == null) Face(move);

        if (grounded && jumpTimer <= 0f && ShouldJump(move)) Jump();
    }

    // ------------------------------------------------------------------ talk spot (BossScenario)
    bool talkHold; float talkX; Transform talkLook;

    /// A boss is about to talk: walk to x and stand there facing lookAt (no fighting) until ReleaseTalkSpot().
    public void GoToTalkSpot(float x, Transform lookAt) { talkHold = true; talkX = x; talkLook = lookAt; target = null; }
    public void ReleaseTalkSpot() { talkHold = false; }
    public bool AtTalkSpot { get { return !talkHold || Mathf.Abs(transform.position.x - talkX) < 0.3f; } }

    void MoveToTalkSpot()
    {
        float dx = talkX - transform.position.x;
        if (Mathf.Abs(dx) > teleportDistance)               // far away (e.g. left behind): appear at the spot
        {
            transform.position = new Vector3(talkX, transform.position.y + 0.3f, transform.position.z);
            rb.velocity = Vector2.zero;
            return;
        }
        if (Mathf.Abs(dx) < 0.25f)
        {
            StopX();
            if (talkLook != null) Face(talkLook.position.x - transform.position.x);
            return;
        }
        float move = Mathf.Sign(dx);
        rb.velocity = new Vector2(move * (Mathf.Abs(dx) > 3f ? catchUpSpeed : runSpeed), rb.velocity.y);
        Face(move);
        if (grounded && jumpTimer <= 0f && WallAhead(move)) Jump();
    }

    // ------------------------------------------------------------------ fighting
    // Finds the closest enemy she can hit
    Transform FindTarget()
    {
        Transform best = null;
        targetCol = null;
        float bestDist = float.MaxValue;
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, engageRange, enemyLayers))
        {
            // only things that can be hit: living enemies that are really fighting
            // (not a boss who is still talking / waiting for his fight, not a crossbow bolt)
            if (hit.GetComponentInParent<IDamageable>() == null) continue;
            var enemy = hit.GetComponentInParent<EnemyController>();
            if (enemy != null && !enemy.IsTargetable) continue;
            if (hit.GetComponentInParent<CrossbowBolt>() != null) continue;
            if (Mathf.Abs(hit.transform.position.y - transform.position.y) > maxHeightDifference) continue;
            float d = Vector2.Distance(transform.position, hit.transform.position);
            if (d < bestDist) { bestDist = d; best = hit.transform; targetCol = hit; }
        }
        return best;
    }

    // Plays the attack animation and lands the hit after a short delay
    void StartAttack()
    {
        attackTimer = attackCooldown;
        if (anim != null) anim.SetTrigger("Attack");
        Invoke(nameof(DoHit), hitDelay);
    }

    // Damages every enemy in front of her
    void DoHit()
    {
        // same idea as Erik's PlayerAttack: a circle in front of her hurts every enemy inside it
        Vector2 point = (Vector2)transform.position + new Vector2(FacingDir() * attackRange * 0.6f, 0.2f);
        foreach (var hit in Physics2D.OverlapCircleAll(point, attackRange * 0.6f, enemyLayers))
        {
            var enemy = hit.GetComponentInParent<IDamageable>();
            if (enemy != null) enemy.TakeDamage(damage, transform.position);
        }
        SoundManager.Play("axe_swing", 0.6f);
    }

    /// Freya can't be defeated - hunters only knock her back a little (plays her Damage animation).
    void OnCollisionEnter2D(Collision2D c)
    {
        if (col != null && c.collider.GetComponentInParent<PlayerHealth>() != null)
        {
            Physics2D.IgnoreCollision(col, c.collider);
            return;
        }

        if (((1 << c.gameObject.layer) & enemyLayers.value) == 0 || hitReactTimer > 0f) return;
        hitReactTimer = 0.4f;
        if (anim != null) anim.SetTrigger("Hit");
        float away = Mathf.Sign(transform.position.x - c.transform.position.x);
        rb.velocity = new Vector2(away * 3f, 3f);
    }

    // ------------------------------------------------------------------ following
    // True if Erik is higher, a wall is ahead, or there is a gap
    bool ShouldJump(float move)
    {
        // Erik is standing higher than her and close (e.g. on a ledge / fortress step)
        if (target == null && player.position.y - transform.position.y > 1.2f && Mathf.Abs(player.position.x - transform.position.x) < 4f) return true;
        // a wall is in her way
        if (WallAhead(move)) return true;
        // a gap in front of her, and Erik (or her target) is on the other side
        float goal = target != null ? target.position.x : player.position.x;
        if (!GroundAhead(move) && Mathf.Sign(goal - transform.position.x) == move) return true;
        return false;
    }

    // Jumps
    void Jump()
    {
        jumpTimer = jumpCooldown;
        rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);   // Height > 0 -> Freya_Jump animation
    }

    // Appears right behind Erik
    void TeleportToErik()
    {
        var erikSr = player.GetComponent<SpriteRenderer>();
        float erikFacing = (erikSr != null && erikSr.flipX) ? -1f : 1f;
        transform.position = player.position + new Vector3(-erikFacing * followDistance, 0.3f, 0f);
        rb.velocity = Vector2.zero;
        target = null;
    }

    // ------------------------------------------------------------------ helpers
    // Stops moving sideways
    void StopX() { rb.velocity = new Vector2(0f, rb.velocity.y); }

    // Half the width of a collider
    float HalfWidth(Collider2D c) { return c != null ? c.bounds.extents.x : 0f; }

    // Space between her body and the target's body
    float GapToTarget()
    {
        float centres = Mathf.Abs(target.position.x - transform.position.x);
        return centres - HalfWidth(col) - HalfWidth(targetCol);
    }

    // Sends speed, height and grounded to the Animator
    void UpdateAnimator()
    {
        if (anim == null) return;
        anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
        anim.SetFloat("Height", rb.velocity.y);
        anim.SetBool("Grounded", IsGrounded());
    }

    // Turns to face Erik
    void FaceErik() { if (player != null) Face(player.position.x - transform.position.x); }

    // Flips the sprite to face a direction
    void Face(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f) sr.flipX = spriteFacesRight ? dx < 0f : dx > 0f;
    }

    // 1 if facing right, -1 if facing left
    float FacingDir() { return (sr.flipX == spriteFacesRight) ? -1f : 1f; }

    // True if she is standing on the ground
    bool IsGrounded()
    {
        if (col == null) return true;
        Bounds b = col.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.8f, 0.1f), 0f, groundLayer);
    }

    // True if a wall is in front of her
    bool WallAhead(float move)
    {
        if (col == null) return false;
        Vector2 from = new Vector2(col.bounds.center.x, col.bounds.min.y + 0.3f);
        return Physics2D.Raycast(from, new Vector2(move, 0f), col.bounds.extents.x + 0.3f, groundLayer);
    }

    // True if there is ground in front of her
    bool GroundAhead(float move)
    {
        if (col == null) return true;
        Vector2 from = new Vector2(col.bounds.center.x + move * (col.bounds.extents.x + 0.4f), col.bounds.min.y + 0.1f);
        return Physics2D.Raycast(from, Vector2.down, 3f, groundLayer);
    }

    // Shows her ranges in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;  Gizmos.DrawWireSphere(transform.position, engageRange);
        Gizmos.color = Color.red;    Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
