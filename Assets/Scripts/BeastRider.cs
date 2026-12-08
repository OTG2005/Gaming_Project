using UnityEngine;

/// <summary>Beast Rider: waits, growls (warning), charges in a straight line, stops, turns, repeats.
/// Put on the rider. Needs Rigidbody2D (Freeze Rotation Z), a Collider2D, Animator, Layer = Enemy.</summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BeastRider : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    public int maxHealth = 75;             // 3 axe hits
    public int contactDamage = 20;

    [Header("Charge")]
    public float noticeRange = 7f;         // starts the attack when Erik is this close
    public float warnTime = 0.8f;          // growl before charging (time to react)
    public float chargeSpeed = 9f;
    public float chargeDistance = 8f;
    public float restTime = 1.2f;          // tired after charging: best moment to hit him

    [Header("Animator state names")]
    public string idleState = "anim";
    public string runState = "Run";
    public string hitState = "hit";

    [Header("Optional")]
    public AudioSource growlSound;
    public FreyaCallout freya;             // drag Freya here so she shouts the warning

    [Header("Escort mode")]
    public bool escortMode = false;        // tick: he only walks the captive dragon to the ship
    public Transform escortTo;             // where he walks to (the ShipPoint)
    public float escortSpeed = 3f;
    public float escortStartRange = 22f;   // starts walking when Erik is this close
    public bool waitForTrigger = false;
    public float boardTime = 2.5f;         // seconds to climb into the ship

    [Header("Farewell")]
    public DialogueManager dialogueManager;
    public AudioClip farewellClip;         // the text-to-speech voice file
    public Vector2 bubbleOffset = new Vector2(0f, 3.1f);
    public float[] farewellStartTimes = { 0f, 3.24f, 6.26f };
    public string[] farewellSentences =
    {
        "Too slow, little Viking.",
        "The dragon belongs to the Warlord now.",
        "If you want it back... come to Vorgrim. If you dare."
    };

    enum State { Idle, Warn, Charge, Rest, Escort, WaitAtShip, Speak, Dead }
    State state = State.Idle;

    Rigidbody2D rb; SpriteRenderer sr; Animator anim;
    Transform player;
    int health; float timer; float startX; float dir;
    bool saidFarewell;
    string current = "";

    public System.Action<BeastRider> onDied;   // used by EnemyWave

    // Gets the components and sets his health
    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); sr = GetComponent<SpriteRenderer>(); anim = GetComponent<Animator>();
        rb.freezeRotation = true;
        health = maxHealth;
    }

    // Finds Erik, Freya and the Dialogue Manager
    void Start()
    {
        var p = FindObjectOfType<PlayerHealth>();
        if (p != null) player = p.transform;
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
        if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
        PassThroughAllies();
    }

    // Freya and Shadow pass through him instead of colliding
    void PassThroughAllies()
    {
        Collider2D myCol = GetComponent<Collider2D>();
        if (myCol == null) return;
        foreach (Freya_Controller f in FindObjectsOfType<Freya_Controller>())
            foreach (Collider2D c in f.GetComponentsInChildren<Collider2D>())
                Physics2D.IgnoreCollision(myCol, c);
        foreach (Shadow s in FindObjectsOfType<Shadow>())
            if (s.team == Shadow.Team.Ally)
                foreach (Collider2D c in s.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(myCol, c);
    }

    // Charge pattern: idle, warn, charge, rest (escort mode has its own logic)
    void Update()
    {
        if (state == State.Dead || player == null) return;
        if (escortMode) { UpdateEscort(); return; }
        float dx = player.position.x - transform.position.x;
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Idle:
                Face(dx);
                Play(idleState);
                if (Mathf.Abs(dx) < noticeRange) StartWarn(dx);
                break;
            case State.Warn:
                // small shake so the player sees it coming
                transform.position += new Vector3(Mathf.Sin(Time.time * 60f) * 0.01f, 0, 0);
                if (timer <= 0f) { state = State.Charge; startX = transform.position.x; Play(runState); }
                break;
            case State.Charge:
                if (Mathf.Abs(transform.position.x - startX) >= chargeDistance)
                { state = State.Rest; timer = restTime; Play(idleState); }
                break;
            case State.Rest:
                if (timer <= 0f) state = State.Idle;
                break;
        }
    }

    // Escort mode: walk the dragon to the ship and wait there
    void UpdateEscort()
    {
        if (state == State.Speak || state == State.WaitAtShip) return;
        if (state != State.Escort)
        {
            Play(idleState);
            if (!waitForTrigger && escortTo != null && Mathf.Abs(player.position.x - transform.position.x) < escortStartRange)
                state = State.Escort;
            return;
        }
        float dx = escortTo.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.3f)
        {
            rb.velocity = Vector2.zero;
            state = State.WaitAtShip;
            Play(idleState);
            return;
        }
        dir = Mathf.Sign(dx);
        Face(dx);
        Play(runState);
    }

    // Called by the trigger: start walking to the ship
    public void StartEscort()
    {
        waitForTrigger = false;
        if (escortMode && escortTo != null && state == State.Idle) state = State.Escort;
    }

    // Called by levelend: stop and say the farewell
    public void StartFarewell()
    {
        if (!escortMode || saidFarewell || state == State.Speak || state == State.Dead) return;
        state = State.Speak;
        rb.velocity = new Vector2(0f, rb.velocity.y);
        Play(idleState);
        StartCoroutine(Farewell());
    }

    // Says the farewell lines, then boards the ship
    System.Collections.IEnumerator Farewell()
    {
        Face(player.position.x - transform.position.x);

        if (dialogueManager != null)
        {
            yield return StartCoroutine(dialogueManager.Say(transform, farewellSentences, farewellClip, farewellStartTimes, bubbleOffset));
        }
        else if (farewellClip != null)
        {
            ClipPlayer.PlayStoryVoice(farewellClip);
            yield return new WaitForSeconds(farewellClip.length);
        }

        saidFarewell = true;
        Board();
    }

    // Turns off his physics and starts the boarding animation
    void Board()
    {
        state = State.Dead;
        rb.velocity = Vector2.zero;
        rb.isKinematic = true;
        GetComponent<Collider2D>().enabled = false;
        Face(escortTo.position.x - transform.position.x);
        Play(runState);
        StartCoroutine(BoardShip());
    }

    // Moves him at charge or escort speed
    void FixedUpdate()
    {
        float vx = state == State.Charge ? dir * chargeSpeed
                 : state == State.Escort ? dir * escortSpeed : 0f;
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    // Growls and shakes before charging
    void StartWarn(float dx)
    {
        dir = Mathf.Sign(dx);
        Face(dx);
        state = State.Warn; timer = warnTime;
        if (growlSound != null) growlSound.Play();
        if (freya != null) freya.Say("Watch the charge!");
    }

    // Flips the sprite to face a direction
    void Face(float dx)
    {
        // the sprite sheet faces RIGHT; flip when the player is to the left
        if (Mathf.Abs(dx) > 0.05f) sr.flipX = dx < 0f;
    }

    // Touching Erik hurts him
    void OnCollisionEnter2D(Collision2D c) { HurtPlayer(c.collider); }
    void OnCollisionStay2D(Collision2D c)  { HurtPlayer(c.collider); }

    // Damages Erik on contact (not in escort mode)
    void HurtPlayer(Collider2D other)
    {
        if (state == State.Dead || escortMode) return;
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null) hp.TakeDamage(contactDamage, transform.position);
    }

    // Takes damage from Erik's attacks
    public void TakeDamage(int amount, Vector2 from)
    {
        if (state == State.Dead || escortMode) return;   // the escort can't be stopped: the hunters escape
        health -= amount;
        Play(hitState);
        if (health <= 0) Die();
    }
    // Defeated: stop, disable collisions and fade out
    void Die()
    {
        state = State.Dead;
        rb.velocity = Vector2.zero;
        GetComponent<Collider2D>().enabled = false;
        rb.isKinematic = true;
        onDied?.Invoke(this);
        StartCoroutine(FadeOut());
    }

    // Moves him into the ship while he shrinks and fades, then hides him
    System.Collections.IEnumerator BoardShip()
    {
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        float time = Mathf.Max(boardTime, Vector2.Distance(start, escortTo.position) / escortSpeed);
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            transform.position = Vector3.Lerp(start, escortTo.position, t);
            transform.localScale = Vector3.Lerp(startScale, startScale * 0.25f, t);
            Color c = sr.color; c.a = 1f - t; sr.color = c;
            yield return null;
        }
        gameObject.SetActive(false);
    }

    // Fades the sprite out, then hides him
    System.Collections.IEnumerator FadeOut()
    {
        // knocked out and runs away (no blood) – just fade
        for (float a = 1f; a > 0f; a -= Time.deltaTime * 1.5f)
        { var c = sr.color; c.a = a; sr.color = c; yield return null; }
        gameObject.SetActive(false);
    }

    // Plays an animation (only if it is not already playing)
    void Play(string s)
    {
        if (anim == null || s == current) return;
        anim.Play(s, 0, 0f); current = s;
    }

    // Shows his notice range in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, noticeRange);
    }
}
