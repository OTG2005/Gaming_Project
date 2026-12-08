using UnityEngine;

/// <summary>
/// Shadow - the black dragon. Not placed in Level 5 yet.
///
/// Team = Ally  (default): follows Erik like Astrid and attacks enemies near him.
/// Team = Enemy          : hunts Erik instead (put him on the Enemy layer so Erik's axe can hit him).
///
/// Damage abilities:
///   FIRE BREATH - rears up and roars (warning), then breathes green fire in front of him:
///                 hurts everything inside the flame box several times while it lasts.
///   POUNCE      - crouches, then leaps at the target; hurts what he lands on / crashes into.
///   CONTACT     - (enemy team only) touching him hurts Erik a little.
/// He has health too: Hurt animation when hit, Defeat animation when his health reaches 0
/// (tick "Can Be Defeated" off to make an ally that can't die, like Astrid).
///
/// Setup: SpriteRenderer (shadow_spritesheet_0), Rigidbody2D (Freeze Rotation Z), BoxCollider2D,
/// Animator with "shadow.controller" (made by Dragon Hunt > Build Shadow Animations), this script.
///
/// Animator parameters: Speed, Height, Grounded, Breath (trigger), Pounce (trigger), Hit (trigger), Dead (bool)
/// </summary>
public class Shadow : MonoBehaviour, IDamageable
{
    public enum Team { Ally, Enemy }

    [Header("Team")]
    public Team team = Team.Ally;
    public LayerMask enemyLayers;            // Ally: who he attacks (tick "Enemy")

    [Header("Stats")]
    public int maxHealth = 300;
    public bool canBeDefeated = true;
    public int contactDamage = 10;           // enemy team only

    [Header("Moving")]
    public float runSpeed = 5.5f;
    public float catchUpSpeed = 8f;
    public float followDistance = 2.5f;      // ally: stays this far behind Erik
    public float teleportDistance = 16f;     // ally: further than this -> appears next to Erik
    public float jumpSpeed = 10f;
    public float engageRange = 9f;           // looks for targets this close

    [Header("Fire breath")]
    public int breathDamage = 12;            // per tick
    public int breathTicks = 3;              // how many times the flame hurts
    public float breathWindup = 0.6f;        // rear up + roar = the warning
    public float breathDuration = 0.6f;
    public float breathCooldown = 3.5f;
    public Vector2 breathBox = new Vector2(4f, 1.6f);
    public float breathRange = 4.5f;         // uses the breath when the target is this close
    public Vector2 mouthOffset = new Vector2(1.2f, 0.6f);
    public AudioClip breathSfx;

    [Header("Pounce")]
    public int pounceDamage = 25;
    public float pounceWindup = 0.35f;       // crouch = the warning
    public Vector2 pounceJump = new Vector2(9f, 7f);
    public float pounceCooldown = 2.5f;
    public float pounceMinRange = 2f;        // pounces when the target is between these
    public float pounceMaxRange = 7f;
    public AudioClip pounceSfx;

    [Header("Melee")]
    public float clawRange = 1.6f;           // very close: a quick pounce-in-place (bite/claw)

    [Header("Other")]
    public LayerMask groundLayer;
    public bool spriteFacesRight = true;
    public AudioClip hurtSfx, defeatSfx;

    public int Health { get; private set; }
    public bool IsDead { get; private set; }
    public System.Action<Shadow> onDied;

    enum State { Move, BreathWindup, Breathing, PounceWindup, Pouncing, Hurt }
    State state = State.Move;

    Rigidbody2D rb; SpriteRenderer sr; Animator anim; Collider2D col;
    Transform erik; PlayerHealth erikHealth;
    Transform target;
    float timer, breathTimer, pounceTimer, tickTimer;
    int ticksLeft;
    bool pounceHit;
    bool breathingAtNet;
    float dir = 1f;

    // Default layers when the script is added
    void Reset()
    {
        groundLayer = LayerMask.GetMask("Ground");
        enemyLayers = LayerMask.GetMask("Enemy");
    }

    // Gets the components, health and default layers
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>(); col = GetComponent<Collider2D>();
        rb.freezeRotation = true;
        Health = maxHealth;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        if (enemyLayers.value == 0) enemyLayers = LayerMask.GetMask("Enemy");
    }

    Dialogue bossDialogue;

    // Finds Erik and lets them walk through each other
    void Start()
    {
        bossDialogue = FindObjectOfType<Dialogue>();
        erikHealth = FindObjectOfType<PlayerHealth>();
        if (erikHealth != null) erik = erikHealth.transform;
        // the ally dragon and Erik walk through each other
        if (team == Team.Ally && erik != null && col != null)
            foreach (var c in erik.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(col, c);
    }

    // ------------------------------------------------------------------ brain
    // Picks a target and runs the breath / pounce states
    void Update()
    {
        UpdateAnimator();
        if (IsDead || erik == null) return;

        if (state == State.Move && DialogueManager.SomeoneIsTalking(bossDialogue)) return;

        timer -= Time.deltaTime;
        if (breathTimer > 0f) breathTimer -= Time.deltaTime;
        if (pounceTimer > 0f) pounceTimer -= Time.deltaTime;

        switch (state)
        {
            case State.Move:
                if (talkHold) { target = null; break; }          // a boss is talking: no fighting
                target = FindTarget();
                if (team == Team.Ally && target == null && erik.gameObject.activeInHierarchy &&
                    Vector2.Distance(transform.position, erik.position) > teleportDistance)
                    TeleportToErik();
                if (target != null) ChooseAbility();
                break;

            case State.BreathWindup:
                if (target != null) Face(target.position.x - rb.position.x);
                if (timer <= 0f) StartBreathing();
                break;

            case State.Breathing:
                tickTimer -= Time.deltaTime;
                if (tickTimer <= 0f && ticksLeft > 0)
                {
                    ticksLeft--;
                    tickTimer = breathDuration / Mathf.Max(1, breathTicks);
                    HurtInBox(BreathCenter(), breathBox, breathDamage);
                }
                if (timer <= 0f)
                {
                    breathingAtNet = false;
                    state = State.Move;
                }
                break;

            case State.PounceWindup:
                if (timer <= 0f) Leap();
                break;

            case State.Pouncing:
                if (!pounceHit) pounceHit = HurtInBox(col != null ? (Vector2)col.bounds.center : (Vector2)transform.position,
                                                       col != null ? (Vector2)col.bounds.size * 1.1f : Vector2.one * 2f, pounceDamage);
                if (timer <= 0f && IsGrounded()) state = State.Move;
                break;

            case State.Hurt:
                if (timer <= 0f) state = State.Move;
                break;
        }
    }

    // Moves toward the target or follows Erik, jumping when needed
    void FixedUpdate()
    {
        if (IsDead || erik == null) return;
        if (state == State.Pouncing || state == State.Hurt) return;          // keep the jump / knockback speed
        if (state != State.Move) { StopX(); return; }                        // stands still while breathing
        if (talkHold) { MoveToTalkSpot(); return; }
        if (DialogueManager.SomeoneIsTalking(bossDialogue)) { StopX(); return; }

        float goalX, speed = runSpeed;
        if (target != null)
        {
            float side = Mathf.Sign(transform.position.x - target.position.x);
            goalX = target.position.x + side * clawRange * 0.8f;
        }
        else if (team == Team.Ally && erik.gameObject.activeInHierarchy)
        {
            var erikSr = erik.GetComponent<SpriteRenderer>();
            float erikFacing = (erikSr != null && erikSr.flipX) ? -1f : 1f;
            goalX = erik.position.x - erikFacing * followDistance;
            if (Mathf.Abs(erik.position.x - transform.position.x) > followDistance * 3f) speed = catchUpSpeed;
        }
        else { StopX(); return; }

        float dx = goalX - transform.position.x;
        if (Mathf.Abs(dx) < 0.3f) { StopX(); return; }
        float move = Mathf.Sign(dx);
        rb.velocity = new Vector2(move * speed, rb.velocity.y);
        if (target == null) Face(move);
        Unstick(move);

        // jump up to ledges / over walls
        if (IsGrounded() && rb.velocity.y <= 0.1f && (WallAhead(move) ||
            (team == Team.Ally && target == null && erik.position.y - transform.position.y > 1.5f && Mathf.Abs(erik.position.x - transform.position.x) < 4f)))
            rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
    }

    // ------------------------------------------------------------------ talk spot (BossScenario)
    bool talkHold; float talkX; Transform talkLook;

    /// A boss is about to talk: walk to x and stand there facing lookAt (no fighting) until ReleaseTalkSpot().
    public void GoToTalkSpot(float x, Transform lookAt) { talkHold = true; talkX = x; talkLook = lookAt; target = null; }
    public void ReleaseTalkSpot() { talkHold = false; }
    public bool AtTalkSpot { get { return !talkHold || IsDead || Mathf.Abs(transform.position.x - talkX) < 0.35f; } }

    void MoveToTalkSpot()
    {
        float dx = talkX - transform.position.x;
        if (Mathf.Abs(dx) > teleportDistance)               // far away: appear at the spot
        {
            transform.position = new Vector3(talkX, transform.position.y + 0.3f, transform.position.z);
            rb.velocity = Vector2.zero;
            return;
        }
        if (Mathf.Abs(dx) < 0.3f)
        {
            StopX();
            if (talkLook != null) Face(talkLook.position.x - transform.position.x);
            return;
        }
        float move = Mathf.Sign(dx);
        rb.velocity = new Vector2(move * (Mathf.Abs(dx) > 3f ? catchUpSpeed : runSpeed), rb.velocity.y);
        Face(move);
        if (IsGrounded() && rb.velocity.y <= 0.1f && WallAhead(move)) rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
        Unstick(move);
    }

    // Shadow's box collider can catch on the seam where two ground tiles meet (Level 5 at x = 10):
    // he runs but doesn't move. Then lift him a hair over the edge (a few tries, then give up until he moves again).
    float stuckTime, lastX; int unstickTries;
    void Unstick(float move)
    {
        bool stuck = IsGrounded() && Mathf.Abs(rb.position.x - lastX) < 0.002f;
        lastX = rb.position.x;
        if (!stuck) { stuckTime = 0f; unstickTries = 0; return; }
        stuckTime += Time.fixedDeltaTime;
        if (stuckTime < 0.12f || unstickTries >= 3) return;
        stuckTime = 0f;
        unstickTries++;
        rb.position += new Vector2(move * 0.05f, 0.1f);
    }

    // ------------------------------------------------------------------ choosing an ability
    Transform FindTarget()
    {
        if (team == Team.Enemy)
        {
            bool erikHere = erik.gameObject.activeInHierarchy && (erikHealth == null || !erikHealth.IsDead);
            return erikHere && Vector2.Distance(transform.position, erik.position) <= engageRange * 1.5f ? erik : null;
        }

        Transform best = null; float bestDist = float.MaxValue;
        foreach (var hit in Physics2D.OverlapCircleAll(transform.position, engageRange, enemyLayers))
        {
            if (hit.GetComponentInParent<IDamageable>() == null) continue;
            if (hit.GetComponentInParent<CrossbowBolt>() != null) continue;
            var e = hit.GetComponentInParent<EnemyController>();
            if (e != null && !e.IsTargetable) continue;
            float d = Vector2.Distance(transform.position, hit.transform.position);
            if (d < bestDist) { bestDist = d; best = hit.transform; }
        }
        return best;
    }

    // Chooses fire breath or pounce based on distance
    void ChooseAbility()
    {
        float dx = target.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        if (!IsGrounded()) return;

        if (breathTimer <= 0f && dist <= breathRange) StartBreath(dx);
        else if (pounceTimer <= 0f && dist >= pounceMinRange && dist <= pounceMaxRange) StartPounce(dx);
        else if (pounceTimer <= 0f && dist < clawRange) StartPounce(dx);      // close: short claw leap
    }

    // Moves to a spot and breathes fire at a net
    public bool BreatheAtNet(Transform net, Vector2 castPosition)
    {
        if (IsDead || net == null || anim == null || anim.runtimeAnimatorController == null)
        {
            return false;
        }

        RaycastHit2D ground = Physics2D.Raycast(castPosition + Vector2.up * 4f, Vector2.down, 9f, groundLayer);
        if (ground.collider != null && col != null)
        {
            castPosition.y = ground.point.y + (transform.position.y - col.bounds.min.y) + 0.02f;
        }

        rb.position = castPosition;
        rb.velocity = Vector2.zero;
        target = net;
        breathingAtNet = true;
        anim.ResetTrigger("Pounce");
        anim.ResetTrigger("Hit");
        StartBreath(net.position.x - castPosition.x);
        return true;
    }

    // Starts the fire breath wind-up
    void StartBreath(float dx)
    {
        Face(dx);
        state = State.BreathWindup;
        timer = breathWindup;
        breathTimer = breathCooldown;
        if (anim != null) anim.SetTrigger("Breath");       // rear up -> roar -> fire -> recover
    }

    // Starts breathing fire
    void StartBreathing()
    {
        state = State.Breathing;
        timer = breathDuration;
        if (breathingAtNet) timer += 0.25f;
        ticksLeft = breathTicks;
        tickTimer = 0f;
        ClipPlayer.Play(breathSfx);
    }

    // Starts the pounce wind-up
    void StartPounce(float dx)
    {
        Face(dx);
        dir = Mathf.Sign(dx);
        state = State.PounceWindup;
        timer = pounceWindup;
        pounceTimer = pounceCooldown;
        if (anim != null) anim.SetTrigger("Pounce");       // crouch -> leap
    }

    // Leaps at the target
    void Leap()
    {
        state = State.Pouncing;
        timer = 0.25f;
        pounceHit = false;
        float dist = target != null ? Mathf.Abs(target.position.x - transform.position.x) : pounceMaxRange;
        float power = Mathf.Clamp01(dist / pounceMaxRange);
        rb.velocity = new Vector2(dir * Mathf.Max(2.5f, pounceJump.x * power), pounceJump.y * Mathf.Lerp(0.5f, 1f, power));
        ClipPlayer.Play(pounceSfx);
    }

    // Centre of the fire breath area
    Vector2 BreathCenter()
    {
        Vector2 mouth = (Vector2)transform.position + new Vector2(FacingDir() * mouthOffset.x, mouthOffset.y);
        return mouth + new Vector2(FacingDir() * breathBox.x * 0.5f, 0f);
    }

    /// Hurts the other side inside a box. Returns true if something was hit.
    bool HurtInBox(Vector2 center, Vector2 size, int amount)
    {
        bool any = false;
        if (team == Team.Enemy)
        {
            foreach (var h in Physics2D.OverlapBoxAll(center, size, 0f))
            {
                var hp = h.GetComponentInParent<PlayerHealth>();
                if (hp != null) { hp.TakeDamage(amount, transform.position); return true; }
            }
            return false;
        }

        var done = new System.Collections.Generic.HashSet<IDamageable>();
        foreach (var h in Physics2D.OverlapBoxAll(center, size, 0f, enemyLayers))
        {
            var d = h.GetComponentInParent<IDamageable>();
            if (d == null || done.Contains(d) || ReferenceEquals(d, this)) continue;
            var e = h.GetComponentInParent<EnemyController>();
            if (e != null && !e.IsTargetable) continue;
            done.Add(d);
            d.TakeDamage(amount, transform.position);
            any = true;
        }
        return any;
    }

    // ------------------------------------------------------------------ getting hit
    public void TakeDamage(int amount, Vector2 from)
    {
        if (IsDead) return;
        ClipPlayer.Play(hurtSfx);
        if (canBeDefeated) Health -= amount;
        StartCoroutine(Flash());
        if (canBeDefeated && Health <= 0) { Die(); return; }

        // a big hit interrupts the breath wind-up
        if (!breathingAtNet && (state == State.BreathWindup || state == State.Move))
        {
            state = State.Hurt;
            timer = 0.35f;
            if (anim != null) anim.SetTrigger("Hit");
            rb.velocity = new Vector2(Mathf.Sign(transform.position.x - from.x) * 2.5f, 2.5f);
        }
    }

    // Defeated: stop and play the death animation
    void Die()
    {
        IsDead = true;
        if (anim != null) anim.SetBool("Dead", true);
        ClipPlayer.Play(defeatSfx);
        rb.velocity = Vector2.zero;
        rb.isKinematic = true;
        if (col != null) col.enabled = false;
        onDied?.Invoke(this);
    }

    // Flashes red when hit
    System.Collections.IEnumerator Flash()
    {
        sr.color = new Color(1f, 0.55f, 0.55f);
        yield return new WaitForSeconds(0.1f);
        sr.color = Color.white;
    }

    // On contact: ignore Erik (ally) or hurt Erik (enemy)
    void OnCollisionEnter2D(Collision2D c) { IgnoreErikAgain(c.collider); ContactHurt(c.collider); }
    void OnCollisionStay2D(Collision2D c)  { IgnoreErikAgain(c.collider); ContactHurt(c.collider); }

    // Ally Shadow never collides with Erik
    void IgnoreErikAgain(Collider2D other)
    {
        if (team != Team.Ally || col == null) return;
        if (other.GetComponentInParent<PlayerHealth>() != null) Physics2D.IgnoreCollision(col, other);
    }

    // Enemy Shadow hurts Erik on contact
    void ContactHurt(Collider2D other)
    {
        if (IsDead || team != Team.Enemy || contactDamage <= 0) return;
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null) hp.TakeDamage(contactDamage, transform.position);
    }

    // ------------------------------------------------------------------ helpers
    void TeleportToErik()
    {
        var erikSr = erik.GetComponent<SpriteRenderer>();
        float erikFacing = (erikSr != null && erikSr.flipX) ? -1f : 1f;
        transform.position = erik.position + new Vector3(-erikFacing * followDistance, 0.5f, 0f);
        rb.velocity = Vector2.zero;
    }

    // Stops moving sideways
    void StopX() { rb.velocity = new Vector2(0f, rb.velocity.y); }

    // Sends speed, height and grounded to the Animator
    void UpdateAnimator()
    {
        if (anim == null) return;
        anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
        anim.SetFloat("Height", rb.velocity.y);
        anim.SetBool("Grounded", IsDead || IsGrounded());
    }

    // Flips the sprite to face a direction
    void Face(float dx) { if (Mathf.Abs(dx) > 0.05f) sr.flipX = spriteFacesRight ? dx < 0f : dx > 0f; }
    // 1 if facing right, -1 if facing left
    float FacingDir() { return (sr.flipX == spriteFacesRight) ? -1f : 1f; }

    // True if standing on the ground
    bool IsGrounded()
    {
        if (col == null) return true;
        Bounds b = col.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.8f, 0.1f), 0f, groundLayer);
    }

    // True if a wall is in front
    bool WallAhead(float move)
    {
        if (col == null) return false;
        Vector2 from = new Vector2(col.bounds.center.x, col.bounds.min.y + 0.3f);
        return Physics2D.Raycast(from, new Vector2(move, 0f), col.bounds.extents.x + 0.3f, groundLayer);
    }

    // Shows the ranges in the Scene view
    void OnDrawGizmosSelected()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, engageRange);
        Gizmos.color = Color.green;  Gizmos.DrawWireCube(BreathCenter(), breathBox);
    }
}
