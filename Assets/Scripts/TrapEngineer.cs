using UnityEngine;

public class TrapEngineer : MonoBehaviour, IDamageable
{
    public int maxHealth = 50;
    public int contactDamage = 10;
    public GameObject ringPrefab;
    public Transform throwPoint;
    public float attackRange = 8f;
    public float aimTime = 0.7f;
    public float throwCooldown = 2.2f;
    public float ringSpeed = 7f;
    public DragonCage cage;
    public float netTime = 25f;
    public bool spriteFacesRight = true;
    public FreyaCallout freya;
    public string throwSound = "sfx_trap_throw";
    public string defeatSound = "beast_defeat";

    [Header("Ambush")]
    public bool waitForPlayer = false;

    [Header("Intro dialogue (said once, the first time Erik comes close)")]
    public DialogueManager dialogueManager;
    public AudioClip introClip;
    public string[] introSentences;
    public float[] introStartTimes;
    public float talkRange = 6f;
    public Vector2 bubbleOffset = new Vector2(0f, 1.5f);

    PlayerHealth player;
    SpriteRenderer sprite;
    Animator animator;
    int health;
    float throwTimer = 1f;
    float netTimer;
    bool saidIntro;
    bool talking;

    // Gets the components and finds Erik, Freya and the Dialogue Manager
    void Start()
    {
        player = FindObjectOfType<PlayerHealth>();
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        GetComponent<Rigidbody2D>().freezeRotation = true;
        health = maxHealth;
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
        if (dialogueManager == null) dialogueManager = FindObjectOfType<DialogueManager>();
    }

    // Says the intro, aims and throws rings at Erik, nets the dragon over time
    void Update()
    {
        if (health <= 0 || player == null) return;

        bool aiming = animator.GetBool("Aiming");
        Vector2 distance = player.transform.position - transform.position;

        if (waitForPlayer) return;

        if (!saidIntro && introSentences != null && introSentences.Length > 0 && distance.magnitude <= talkRange)
        {
            saidIntro = true;
            StartCoroutine(Intro());
        }

        if (talking || DialogueManager.IsTalking)
        {
            if (aiming) animator.SetBool("Aiming", false);
            return;
        }

        if (player.IsDead || !player.isActiveAndEnabled || distance.magnitude > attackRange)
        {
            if (aiming)
            {
                animator.SetBool("Aiming", false);
                throwTimer = aimTime;
            }
            return;
        }

        if (Mathf.Abs(distance.x) > 0.05f)
        {
            sprite.flipX = spriteFacesRight ? distance.x < 0f : distance.x > 0f;
        }

        throwTimer -= Time.deltaTime;
        if (throwTimer <= 0f)
        {
            if (aiming) ThrowRing();
            else
            {
                animator.SetBool("Aiming", true);
                throwTimer = aimTime;
            }
        }

        if (cage == null || cage.IsFreed || cage.IsNetted) return;
        netTimer += Time.deltaTime;
        if (netTimer >= netTime)
        {
            cage.Net();
            if (freya != null) freya.Say("He netted a dragon!");
        }
    }

    // Faces Erik and says the intro lines
    System.Collections.IEnumerator Intro()
    {
        talking = true;
        float dx = player.transform.position.x - transform.position.x;
        sprite.flipX = spriteFacesRight ? dx < 0f : dx > 0f;
        if (dialogueManager != null)
            yield return StartCoroutine(dialogueManager.Say(transform, introSentences, introClip, introStartTimes, bubbleOffset));
        else if (introClip != null)
        {
            ClipPlayer.PlayStoryVoice(introClip);
            yield return new WaitForSeconds(introClip.length);
        }
        throwTimer = aimTime;
        talking = false;
    }

    // Called by the AmbushTrigger: start fighting and say the intro
    public void WakeUp()
    {
        if (health <= 0) return;
        waitForPlayer = false;
        if (!saidIntro && introSentences != null && introSentences.Length > 0)
        {
            saidIntro = true;
            StartCoroutine(Intro());
        }
    }

    // Throws a spiked ring at Erik
    void ThrowRing()
    {
        animator.SetBool("Aiming", false);
        throwTimer = throwCooldown;
        animator.ResetTrigger("Hit");
        animator.SetTrigger("Throw");
        if (ringPrefab == null) return;

        float facing = sprite.flipX == spriteFacesRight ? -1f : 1f;
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.85f, 0.5f);
        if (throwPoint != null) origin = throwPoint.position;

        Vector2 target = (Vector2)player.transform.position + Vector2.up * 0.5f;
        GameObject projectile = Instantiate(ringPrefab, origin, Quaternion.identity);
        projectile.GetComponent<SpikedRing>().Launch(target - origin, ringSpeed);
        SoundManager.Play(throwSound);
    }

    // Touching him hurts Erik
    void OnCollisionEnter2D(Collision2D collision)
    {
        OnCollisionStay2D(collision);
    }

    // Damages Erik while touching (not while talking)
    void OnCollisionStay2D(Collision2D collision)
    {
        PlayerHealth otherPlayer = collision.collider.GetComponentInParent<PlayerHealth>();
        if (health > 0 && !talking && otherPlayer != null) otherPlayer.TakeDamage(contactDamage, transform.position, false);
    }

    // Takes damage, flashes red, and is destroyed at 0 health
    public void TakeDamage(int amount, Vector2 from)
    {
        if (health <= 0) return;
        waitForPlayer = false;
        health -= amount;
        if (health > 0)
        {
            sprite.color = Color.red;
            CancelInvoke(nameof(ResetColor));
            Invoke(nameof(ResetColor), 0.1f);
            animator.SetTrigger("Hit");
            return;
        }

        animator.SetBool("Aiming", false);
        animator.SetBool("Dead", true);
        ResetColor();
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.velocity = Vector2.zero;
        body.bodyType = RigidbodyType2D.Kinematic;
        GetComponent<Collider2D>().enabled = false;
        SoundManager.Play(defeatSound);
        Destroy(gameObject, 0.65f);
    }

    // Sets the sprite colour back to normal
    void ResetColor()
    {
        sprite.color = Color.white;
    }
}
