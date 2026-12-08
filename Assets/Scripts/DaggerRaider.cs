using UnityEngine;


public class DaggerRaider : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    public float maxSpeed = 3.5f;
    public int damage = 15;
    public int maxHealth = 50;
    public float noticeRange = 12f;

    [Header("Sound (file name in Resources/Audio)")]
    public string attackSound = "dagger_slash";

    [Header("References")]
    public SpriteRenderer sr;
    public Transform player;

    [Header("Ambush")]
    public bool waitForPlayer = false;   // tick: stands still until an AmbushTrigger wakes him up

    [Header("Intro dialogue (said once, the first time Erik comes close)")]
    public DialogueManager dialogueManager;
    public AudioClip introClip;
    public string[] introSentences;
    public float[] introStartTimes;
    public float talkRange = 4f;
    public Vector2 bubbleOffset = new Vector2(0f, 1.5f);

    private Rigidbody2D rb;
    private Animator anim;
    private int health;
    private bool isDead = false;
    private bool saidIntro = false;
    private bool talking = false;
    private bool chasing = false;

    // Gets the components and finds Erik and the Dialogue Manager
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        if (rb != null) rb.freezeRotation = true;
        health = maxHealth;

        if (player == null)
        {
            PlayerHealth p = FindObjectOfType<PlayerHealth>();
            if (p != null) player = p.transform;
        }
        if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
    }

    // Says the intro when Erik is close; once he notices Erik he keeps chasing him
    void FixedUpdate()
    {
        if (isDead || rb == null) return;

        if (!saidIntro && introSentences != null && introSentences.Length > 0 && player != null &&
            Vector2.Distance(transform.position, player.position) <= talkRange)
        {
            saidIntro = true;
            StartCoroutine(Intro());
        }

        bool someoneTalking = dialogueManager != null && dialogueManager.dialogueBox.activeSelf;
        if (waitForPlayer || talking || someoneTalking)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            if (anim != null) anim.SetFloat("Speed", 0f);
            return;
        }

        if (player != null && Vector2.Distance(transform.position, player.position) <= noticeRange)
            chasing = true;

        if (player != null && chasing)
        {
            float dir = player.position.x < transform.position.x ? -1f : 1f;
            rb.velocity = new Vector2(dir * maxSpeed, rb.velocity.y);
            if (sr != null) sr.flipX = (dir < 0f);
        }
        else
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
            anim.SetFloat("Height", rb.velocity.y);
        }
    }

    // Faces Erik and says the intro lines
    System.Collections.IEnumerator Intro()
    {
        talking = true;
        if (sr != null) sr.flipX = player.position.x < transform.position.x;
        if (dialogueManager != null)
            yield return StartCoroutine(dialogueManager.Say(transform, introSentences, introClip, introStartTimes, bubbleOffset));
        talking = false;
    }

    // Called by AmbushTrigger when Erik lands behind the crates
    public void WakeUp()
    {
        waitForPlayer = false;
        chasing = true;
        if (sr != null && player != null) sr.flipX = player.position.x < transform.position.x;   // turn to face Erik
    }

    // Turns him around
    public void Flip()
    {
        if (sr != null) sr.flipX = !sr.flipX;
    }

    // Contact with Erik or a wall (Enter = first touch, Stay = still touching)
    void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other, flipOnHit: true);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        HandleHit(other, flipOnHit: false);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider, flipOnHit: true);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        HandleHit(collision.collider, flipOnHit: false);
    }

    // Hurts Erik; on first touch also plays the attack and turns around
    void HandleHit(Collider2D other, bool flipOnHit)
    {
        if (isDead || talking) return;

        PlayerHealth hp = other.GetComponentInParent<PlayerHealth>();
        if (hp != null)
        {
            hp.TakeDamage(damage, transform.position);
            if (flipOnHit) SoundManager.Play(attackSound);
            if (flipOnHit && anim != null) anim.SetTrigger("Attack");
            if (flipOnHit) Flip();
        }
        else if (flipOnHit && other.CompareTag("Wall"))
        {
            Flip();
        }
    }

    // Allows Erik's axe (PlayerAttack) to damage and defeat the Dagger Raider
    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (isDead) return;
        Debug.Log($"Dagger Raider took {amount} damage from {fromPosition}");

        waitForPlayer = false;   // hit while hiding -> fight back
        chasing = true;
        health -= amount;
        if (anim != null) anim.SetTrigger("Damage");

        if (health <= 0)
        {
            isDead = true;
            if (rb != null) rb.velocity = Vector2.zero;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            Destroy(gameObject, 0.4f);
        }
    }
}
