using UnityEngine;

/// <summary>
/// The Crossbow Hunter (boss) and his army soldiers. Inherits the Lab 6 EnemyController super class.
///
/// Fight pattern (easy to read for the player):
///   AIM    - he raises the crossbow, the glint flashes (warning)
///   SHOOT  - a bolt flies towards where Erik WAS (Erik can jump / step away)
///   RELOAD - slow reload = the moment to run in and hit him
///   RETREAT- if Erik gets too close he jumps backwards (with a cooldown)
///
/// Boss:   tick "Wait For Scenario" - the BossScenario makes him say his intro, walk away,
///         and starts the fight at the second checkpoint. The voice lines are played by the scenario.
/// Army:   leave "Wait For Scenario" OFF - he fights as soon as Erik is in Notice Range.
///
/// Animator parameters: Speed, Height, Grounded, Aiming (bool), Shoot (trigger),
///                      Reloading (bool), Hit (trigger), Dead (bool)
/// </summary>
public class CrossbowHunter : EnemyController
{
    [Header("Seeing Erik")]
    public float noticeRange = 12f;         // starts shooting when Erik is this close
    public float aimHeight = 0.6f;          // aims at Erik's chest, not his feet

    [Header("Shooting")]
    public GameObject boltPrefab;           // the CrossbowBolt prefab
    public Transform firePoint;             // empty child at the tip of the crossbow
    public float aimTime = 0.8f;            // warning time before the shot (glint)
    public float boltSpeed = 11f;
    public float reloadTime = 1.6f;         // the "hit him now" window
    public float timeBetweenShots = 0.4f;

    [Header("Keeping distance")]
    public float retreatRange = 2.2f;
    public Vector2 retreatJump = new Vector2(4f, 6f);
    public float retreatCooldown = 2.5f;

    [Header("Getting hit")]
    public float hurtTime = 0.45f;          // he plays his Hurt (damage) animation and can't act for this long

    [Header("Patrol (army only, optional)")]
    public bool patrol = false;
    public float patrolDistance = 2f;

    [Header("Sound effects (not voice lines)")]
    public AudioClip shootSfx;              // optional "twang" when he fires
    public AudioClip hurtSfx;               // optional grunt / hit sound

    [Header("Optional")]
    public SpriteRenderer glint;            // flashes while aiming

    enum State { Idle, Aim, Reload, Retreat, Hurt }
    State state = State.Idle;

    float timer, shotTimer, retreatTimer, startX;
    int patrolDir = 1;

    protected override void Awake()
    {
        base.Awake();
        if (glint != null) glint.enabled = false;
    }

    protected override void Start()
    {
        base.Start();
        startX = transform.position.x;
    }

    bool SeesErik()
    {
        if (!PlayerAvailable()) return false;
        // once the boss fight has started he never "loses" Erik inside the arena
        float range = waitForScenario ? Mathf.Max(noticeRange, 18f) : noticeRange;
        return Vector2.Distance(transform.position, player.position) <= range;
    }

    // ------------------------------------------------------------------ brain
    void Update()
    {
        UpdateAnimator();
        if (IsDead || !FightStarted || player == null) return;

        bool grounded = IsGrounded();
        bool sees = SeesErik();
        float dx = player.position.x - transform.position.x;

        if (shotTimer > 0f) shotTimer -= Time.deltaTime;
        if (retreatTimer > 0f) retreatTimer -= Time.deltaTime;
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Idle:
                if (!sees) break;
                Face(dx);
                if (Mathf.Abs(dx) < retreatRange && retreatTimer <= 0f && grounded && HasGroundAt(-FacingDir() * (retreatJump.x * 0.5f + 0.5f)))
                    StartRetreat(dx);
                else if (shotTimer <= 0f && grounded)
                    StartAim();
                break;

            case State.Aim:
                Face(dx);
                if (glint != null) glint.enabled = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
                if (!sees) { CancelAim(); break; }
                if (timer <= 0f) Fire();
                break;

            case State.Reload:
                if (timer <= 0f)
                {
                    AnimBool("Reloading", false);
                    state = State.Idle;
                    shotTimer = timeBetweenShots;
                }
                break;

            case State.Retreat:
                if (timer <= 0f && grounded) state = State.Idle;
                break;

            case State.Hurt:
                if (timer <= 0f) state = State.Idle;
                break;
        }
    }

    void FixedUpdate()
    {
        if (IsDead) return;
        if (DoScriptedMove()) return;                  // the scenario is walking him somewhere
        if (!FightStarted) { rb.velocity = new Vector2(0f, rb.velocity.y); return; }
        if (state == State.Retreat) return;            // keep the speed of the jump
        if (state == State.Hurt) { rb.velocity = new Vector2(0f, rb.velocity.y); return; }

        float vx = 0f;
        if (state == State.Idle && patrol && !SeesErik())
        {
            // Lab 6 walking enemy: walk, and flip at the end of the path / edge of the ground
            if (transform.position.x > startX + patrolDistance) patrolDir = -1;
            if (transform.position.x < startX - patrolDistance) patrolDir = 1;
            if (!HasGroundAhead(patrolDir)) patrolDir = -patrolDir;
            vx = patrolDir * maxSpeed;
            Face(patrolDir);
        }
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    // ------------------------------------------------------------------ actions
    void StartAim()
    {
        state = State.Aim;
        timer = aimTime;
        AnimBool("Aiming", true);
    }

    void CancelAim()
    {
        state = State.Idle;
        AnimBool("Aiming", false);
        if (glint != null) glint.enabled = false;
        shotTimer = timeBetweenShots;
    }

    void Fire()
    {
        if (glint != null) glint.enabled = false;
        AnimTrigger("Shoot");
        AnimBool("Aiming", false);
        AnimBool("Reloading", true);
        ClipPlayer.Play(shootSfx);

        if (boltPrefab != null)
        {
            Vector2 origin = firePoint != null ? (Vector2)firePoint.position
                                               : (Vector2)transform.position + new Vector2(FacingDir() * 0.6f, 0.3f);
            Vector2 target = (Vector2)player.position + Vector2.up * aimHeight;
            var bolt = Instantiate(boltPrefab, origin, Quaternion.identity).GetComponent<CrossbowBolt>();
            if (bolt != null) bolt.Launch(target - origin, boltSpeed);
        }
        else Debug.LogWarning(name + ": no Bolt Prefab - drag the CrossbowBolt prefab in.");

        state = State.Reload;
        timer = reloadTime;
    }

    void StartRetreat(float dx)
    {
        state = State.Retreat;
        timer = 0.3f;
        retreatTimer = retreatCooldown;
        rb.velocity = new Vector2(-Mathf.Sign(dx) * retreatJump.x, retreatJump.y);
    }

    // ------------------------------------------------------------------ getting hit
    protected override void OnHurt(Vector2 from)
    {
        ClipPlayer.Play(hurtSfx);
        if (state == State.Aim) CancelAim();   // being hit spoils the shot

        // Always show the damage (Hurt) animation. Playing the state directly instead of only
        // setting the "Hit" trigger, because the Any State -> Jumping / Aim transitions could
        // otherwise skip it in the same frame.
        if (anim != null)
        {
            anim.ResetTrigger("Hit");
            if (anim.HasState(0, Animator.StringToHash("Hurt"))) anim.Play("Hurt", 0, 0f);
            else anim.SetTrigger("Hit");
        }

        // a hit while reloading doesn't skip the reload (that is still Erik's window)
        if (state != State.Reload)
        {
            state = State.Hurt;
            timer = hurtTime;
            shotTimer = Mathf.Max(shotTimer, timeBetweenShots);
        }
    }

    protected override void Die()
    {
        if (glint != null) glint.enabled = false;
        AnimBool("Aiming", false);
        AnimBool("Reloading", false);
        base.Die();
    }

    // ------------------------------------------------------------------ crossbow tip follows the facing
    protected override void Face(float dx)
    {
        base.Face(dx);
        float side = FacingDir();
        if (firePoint != null) MirrorX(firePoint, side);
        if (glint != null && glint.transform != transform) MirrorX(glint.transform, side);
    }

    static void MirrorX(Transform t, float side)
    {
        var p = t.localPosition;
        p.x = Mathf.Abs(p.x) * side;
        t.localPosition = p;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, noticeRange);
        Gizmos.color = Color.cyan;   Gizmos.DrawWireSphere(transform.position, retreatRange);
    }
}
