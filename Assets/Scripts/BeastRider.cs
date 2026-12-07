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

    [Header("Escort mode (never attacks Erik)")]
    public bool escortMode = false;        // tick: he only walks the captive dragon to the ship
    public Transform escortTo;             // where he walks to (the ShipPoint)
    public float escortSpeed = 3f;
    public float escortStartRange = 22f;   // starts walking when Erik is this close
    public float boardTime = 2.5f;         // seconds to climb into the ship

    [Header("Farewell (Lab 9 Dialogue Manager)")]
    public DialogueManager dialogueManager;
    public AudioClip farewellClip;         // the text-to-speech voice file
    public float talkRange = 10f;          // waits at the ship until Erik is this close
    public Vector2 bubbleOffset = new Vector2(0f, 3.5f);   // where the speech bubble sits, above his head
    public string[] farewellSentences =
    {
        "Too slow, little Viking.",
        "The dragon belongs to the Warlord now.",
        "If you want it back... come to Vorgrim. If you dare."
    };

    enum State { Idle, Warn, Charge, Rest, Escort, Speak, Dead }
    State state = State.Idle;

    Rigidbody2D rb; SpriteRenderer sr; Animator anim;
    Transform player;
    int health; float timer; float startX; float dir;
    string current = "";

    public System.Action<BeastRider> onDied;   // used by EnemyWave

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>(); sr = GetComponent<SpriteRenderer>(); anim = GetComponent<Animator>();
        rb.freezeRotation = true;
        health = maxHealth;
    }

    void Start()
    {
        var p = FindObjectOfType<PlayerHealth>();
        if (p != null) player = p.transform;
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
        if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
    }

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

    void UpdateEscort()
    {
        if (state == State.Speak) return;          // the Farewell coroutine is in charge
        if (state != State.Escort)
        {
            Play(idleState);
            if (escortTo != null && Mathf.Abs(player.position.x - transform.position.x) < escortStartRange)
                state = State.Escort;
            return;
        }
        float dx = escortTo.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.3f)
        {
            // reached the ship: say the farewell to Erik, then climb aboard
            state = State.Speak;
            rb.velocity = Vector2.zero;
            Play(idleState);
            StartCoroutine(Farewell());
            return;
        }
        dir = Mathf.Sign(dx);
        Face(dx);
        Play(runState);
    }

    // Lab 9: coroutine + Dialogue Manager (Erik presses E to read the next sentence)
    System.Collections.IEnumerator Farewell()
    {
        // wait at the ship until Erik comes close
        while (Vector2.Distance(player.position, transform.position) > talkRange)
            yield return null;

        Face(player.position.x - transform.position.x);
        ClipPlayer.PlayStoryVoice(farewellClip);

        if (dialogueManager != null)
        {
            // share the voice clip's time between the sentences (3 seconds each if there is no clip)
            float timePerSentence = farewellClip != null ? farewellClip.length / farewellSentences.Length : 3f;

            dialogueManager.SetSentences(farewellSentences);
            StartCoroutine(dialogueManager.TypeDialogue());
            for (int i = 0; i < farewellSentences.Length; i++)
            {
                // keep the speech bubble above his head while this sentence shows
                for (float t = 0f; t < timePerSentence; t += Time.deltaTime)
                {
                    MoveBubble();
                    yield return null;
                }
                if (dialogueManager.dialogueBox.activeSelf)   // E may already have skipped to the end
                    dialogueManager.NextSentence();           // next sentence, or close the box after the last one
            }
        }
        else if (farewellClip != null)
        {
            yield return new WaitForSeconds(farewellClip.length);
        }

        // climb aboard the ship (the dragon follows him in)
        state = State.Dead;
        rb.velocity = Vector2.zero;
        rb.isKinematic = true;
        GetComponent<Collider2D>().enabled = false;
        StartCoroutine(BoardShip());
    }

    // the bubble is on the screen (Canvas), so turn the point above his head into a screen position
    void MoveBubble()
    {
        Vector3 aboveHead = transform.position + (Vector3)bubbleOffset;
        dialogueManager.dialogueBox.transform.position = Camera.main.WorldToScreenPoint(aboveHead);
    }

    void FixedUpdate()
    {
        float vx = state == State.Charge ? dir * chargeSpeed
                 : state == State.Escort ? dir * escortSpeed : 0f;
        rb.velocity = new Vector2(vx, rb.velocity.y);
    }

    void StartWarn(float dx)
    {
        dir = Mathf.Sign(dx);
        Face(dx);
        state = State.Warn; timer = warnTime;
        if (growlSound != null) growlSound.Play();
        if (freya != null) freya.Say("Watch the charge!");
    }

    void Face(float dx)
    {
        // the sprite sheet faces RIGHT; flip when the player is to the left
        if (Mathf.Abs(dx) > 0.05f) sr.flipX = dx < 0f;
    }

    void OnCollisionEnter2D(Collision2D c) { HurtPlayer(c.collider); }
    void OnCollisionStay2D(Collision2D c)  { HurtPlayer(c.collider); }

    void HurtPlayer(Collider2D other)
    {
        if (state == State.Dead || escortMode) return;
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null) hp.TakeDamage(contactDamage, transform.position);
    }

    public void TakeDamage(int amount, Vector2 from)
    {
        if (state == State.Dead || escortMode) return;   // the escort can't be stopped: the hunters escape
        health -= amount;
        Play(hitState);
        if (health <= 0) Die();
    }
    void Die()
    {
        state = State.Dead;
        rb.velocity = Vector2.zero;
        GetComponent<Collider2D>().enabled = false;
        rb.isKinematic = true;
        onDied?.Invoke(this);
        StartCoroutine(FadeOut());
    }

    // Lab 9: a coroutine spreads the effect over time - move up to the ship, get smaller, fade out
    System.Collections.IEnumerator BoardShip()
    {
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / boardTime)
        {
            transform.position = Vector3.Lerp(start, escortTo.position, t);
            transform.localScale = Vector3.Lerp(startScale, startScale * 0.25f, t);
            Color c = sr.color; c.a = 1f - t; sr.color = c;
            yield return null;
        }
        gameObject.SetActive(false);
    }

    System.Collections.IEnumerator FadeOut()
    {
        // knocked out and runs away (no blood) – just fade
        for (float a = 1f; a > 0f; a -= Time.deltaTime * 1.5f)
        { var c = sr.color; c.a = a; sr.color = c; yield return null; }
        gameObject.SetActive(false);
    }

    void Play(string s)
    {
        if (anim == null || s == current) return;
        anim.Play(s, 0, 0f); current = s;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, noticeRange);
    }
}
