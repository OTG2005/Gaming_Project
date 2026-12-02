using UnityEngine;

/// <summary>
/// The Warlord (boss) and his spear soldiers (army). Inherits the Lab 6 EnemyController super class.
///
/// He has 3 attacks. Each one starts with a clear WIND-UP pose (the warning), then the attack:
///   1 STRIKE  - spear raised overhead, then brought down in front of him   -> step back
///   2 LUNGE   - leans back, then dashes forward with a thrust              -> jump over / get away
///   3 SWEEP   - crouches low, then sweeps the floor on BOTH sides          -> JUMP over it
/// After the SWEEP he is out of breath (Recover) = the opening. As a boss he blocks axe hits
/// outside his openings.
///
/// Boss:  tick "Wait For Scenario" (the BossScenario plays his voice lines and starts the fight).
/// Army:  "Is Boss" OFF, "Wait For Scenario" OFF, lower stats, warlord_army override controller.
///
/// Animator parameters: Speed, Height, Grounded, Attack (int 0-3), Release (trigger),
///                      Vulnerable (bool), Hit (trigger), Dead (bool)
/// </summary>
public class Warlord : EnemyController
{
    [Header("Boss or army soldier")]
    public bool isBoss = true;
    public bool blockOutsideOpening = true; // boss: only takes damage while Recovering / resting

    [Header("Moving")]
    public float activateRange = 10f;       // army: starts chasing when Erik is this close
    public bool canJump = true;
    public float jumpSpeed = 9f;

    [Header("Choosing an attack")]
    public float closeRange = 2.5f;
    public float lungeRange = 6f;
    public int sweepAtLeastEvery = 3;

    [Header("Strike (overhead)")]
    public int strikeDamage = 20;
    public float strikeWindup = 0.6f;
    public Vector2 strikeBox = new Vector2(2.2f, 2.4f);

    [Header("Lunge (forward dash)")]
    public int lungeDamage = 15;
    public float lungeWindup = 0.5f;
    public float lungeSpeed = 11f;
    public float lungeTime = 0.35f;
    public Vector2 lungeBox = new Vector2(1.6f, 1.8f);

    [Header("Sweep (low, both sides)")]
    public int sweepDamage = 20;
    public float sweepWindup = 0.7f;
    public Vector2 sweepBox = new Vector2(6f, 0.7f);
    public float recoverTime = 1.6f;

    [Header("Timing")]
    public float activeTime = 0.15f;
    public float restTime = 0.6f;
    public float staggerTime = 0.4f;
    public float angryWindupMultiplier = 0.75f;

    [Header("Sound effects (not voice lines)")]
    public AudioClip attackSfx;             // optional whoosh on each attack
    public AudioClip blockSfx;              // optional metal clink when he blocks

    [Header("Optional")]
    public FreyaCallout freya;              // Astrid's speech bubble: reads his posture for the player

    enum State { Waiting, Chase, Windup, Attacking, Rest, Recover }
    State state = State.Waiting;
    const int NONE = 0, STRIKE = 1, LUNGE = 2, SWEEP = 3;

    int currentAttack, lastAttack, attacksSinceSweep;
    float timer, dir = 1f;
    bool hitThisAttack, toldToWait;

    public bool IsVulnerable { get { return state == State.Recover || state == State.Rest || !blockOutsideOpening; } }

    protected override void Start()
    {
        base.Start();
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
    }

    public override void StartFight()
    {
        base.StartFight();
        if (state == State.Waiting) state = State.Chase;
        if (isBoss && freya != null) freya.Say("The Warlord! Watch his spear!");
    }

    // ------------------------------------------------------------------ brain
    void Update()
    {
        UpdateAnimator();
        if (IsDead || !FightStarted || player == null) return;

        bool erikHere = PlayerAvailable();
        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        bool grounded = IsGrounded();
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Waiting:     // army soldier waiting for Erik to come close
                if (erikHere && Vector2.Distance(transform.position, player.position) <= activateRange) state = State.Chase;
                break;

            case State.Chase:
                if (!erikHere) break;
                Face(dx);
                int attack = ChooseAttack(dist);
                if (attack != NONE && grounded) StartWindup(attack);
                else if (canJump && grounded && player.position.y - transform.position.y > 1.5f && dist < 4f)
                    rb.velocity = new Vector2(rb.velocity.x, jumpSpeed);
                break;

            case State.Windup:
                if (currentAttack != LUNGE) Face(dx);
                if (timer <= 0f) Release();
                break;

            case State.Attacking:
                if (!hitThisAttack) CheckHit();
                if (timer <= 0f) EndAttack();
                break;

            case State.Rest:
                if (timer <= 0f) state = State.Chase;
                break;

            case State.Recover:
                if (timer <= 0f) { AnimBool("Vulnerable", false); state = State.Chase; }
                break;
        }
    }

    void FixedUpdate()
    {
        if (IsDead) return;
        if (DoScriptedMove()) return;
        float vx = 0f;

        if (FightStarted && state == State.Chase && PlayerAvailable())
        {
            float dx = player.position.x - transform.position.x;
            if (Mathf.Abs(dx) > closeRange * 0.8f && HasGroundAhead(Mathf.Sign(dx)))
                vx = Mathf.Sign(dx) * maxSpeed * (Angry() ? 1.2f : 1f);
        }
        else if (state == State.Attacking && currentAttack == LUNGE)
        {
            vx = HasGroundAhead(dir) ? dir * lungeSpeed : 0f;
        }
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    // ------------------------------------------------------------------ attacks
    int ChooseAttack(float dist)
    {
        int pick = NONE;
        if (dist <= closeRange)
            pick = attacksSinceSweep >= sweepAtLeastEvery - 1 ? SWEEP : (Random.value < 0.5f ? STRIKE : SWEEP);
        else if (dist <= lungeRange) pick = LUNGE;

        if (pick != NONE && pick == lastAttack && pick != SWEEP && Random.value < 0.6f)
            pick = (dist <= closeRange) ? SWEEP : LUNGE;
        return pick;
    }

    void StartWindup(int attack)
    {
        currentAttack = attack;
        state = State.Windup;
        dir = FacingDir();
        AnimInt("Attack", attack);
        float t = attack == STRIKE ? strikeWindup : attack == LUNGE ? lungeWindup : sweepWindup;
        timer = Angry() ? t * angryWindupMultiplier : t;

        if (isBoss && freya != null)
        {
            if (attack == STRIKE) freya.Say("Overhead! Step back!");
            else if (attack == LUNGE) freya.Say("He's lunging! Jump!");
            else freya.Say("Low sweep! Jump over it!");
        }
    }

    void Release()
    {
        state = State.Attacking;
        hitThisAttack = false;
        AnimTrigger("Release");
        AnimInt("Attack", NONE);
        ClipPlayer.Play(attackSfx);
        timer = currentAttack == LUNGE ? lungeTime : activeTime;
        CheckHit();
    }

    void EndAttack()
    {
        lastAttack = currentAttack;
        if (currentAttack == SWEEP)
        {
            attacksSinceSweep = 0;
            state = State.Recover;
            timer = recoverTime;
            AnimBool("Vulnerable", true);
            if (isBoss && freya != null) freya.Say("He's open! Strike now!");
        }
        else
        {
            attacksSinceSweep++;
            state = State.Rest;
            timer = restTime;
        }
        currentAttack = NONE;
    }

    void CheckHit()
    {
        Vector2 center, size; int dmg;
        Bounds b = col != null ? col.bounds : new Bounds(transform.position, Vector3.one * 2f);
        if (currentAttack == STRIKE)
        { size = strikeBox; center = new Vector2(b.center.x + dir * (b.extents.x + size.x * 0.5f), b.center.y); dmg = strikeDamage; }
        else if (currentAttack == LUNGE)
        { size = lungeBox; center = new Vector2(b.center.x + dir * (b.extents.x + size.x * 0.5f), b.center.y); dmg = lungeDamage; }
        else
        { size = sweepBox; center = new Vector2(b.center.x, b.min.y + size.y * 0.5f); dmg = sweepDamage; }

        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            var hp = hit.GetComponentInParent<PlayerHealth>();
            if (hp != null) { hp.TakeDamage(dmg, transform.position); hitThisAttack = true; return; }
        }
    }

    // ------------------------------------------------------------------ getting hit
    protected override bool BlocksHit(int amount, Vector2 from)
    {
        if (IsVulnerable) return false;
        StartCoroutine(Flash(new Color(0.75f, 0.85f, 1f)));
        ClipPlayer.Play(blockSfx);
        if (isBoss && freya != null && !toldToWait) { toldToWait = true; freya.Say("He's blocking! Wait for his sweep!"); }
        return true;
    }

    protected override void OnHurt(Vector2 from)
    {
        if (state == State.Waiting) state = State.Chase;   // hitting a soldier wakes him up
        if (!isBoss && state == State.Windup)
        {
            AnimInt("Attack", NONE);
            currentAttack = NONE;
            state = State.Rest;
            timer = staggerTime;
        }
        if (!isBoss || state == State.Recover || state == State.Rest) AnimTrigger("Hit");
    }

    protected override void Die()
    {
        AnimInt("Attack", NONE);
        AnimBool("Vulnerable", false);
        if (isBoss && freya != null) freya.Say("He's down!");
        base.Die();
    }

    bool Angry() { return isBoss && Health <= maxHealth / 2; }

    void OnDrawGizmosSelected()
    {
        var c = GetComponent<Collider2D>();
        Bounds b = c != null ? c.bounds : new Bounds(transform.position, Vector3.one * 2f);
        var s = GetComponent<SpriteRenderer>();
        float d = (s != null && s.flipX) ? -1f : 1f;
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, activateRange);
        Gizmos.color = Color.red;    Gizmos.DrawWireCube(new Vector2(b.center.x + d * (b.extents.x + strikeBox.x * 0.5f), b.center.y), strikeBox);
        Gizmos.color = new Color(1f, 0.5f, 0f); Gizmos.DrawWireCube(new Vector2(b.center.x, b.min.y + sweepBox.y * 0.5f), sweepBox);
    }
}
