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

    PlayerHealth player;
    SpriteRenderer sprite;
    Animator animator;
    int health;
    float throwTimer = 1f;
    float netTimer;

    void Start()
    {
        player = FindObjectOfType<PlayerHealth>();
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        GetComponent<Rigidbody2D>().freezeRotation = true;
        health = maxHealth;
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
    }

    void Update()
    {
        if (health <= 0 || player == null) return;

        bool aiming = animator.GetBool("Aiming");
        Vector2 distance = player.transform.position - transform.position;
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

    void OnCollisionEnter2D(Collision2D collision)
    {
        OnCollisionStay2D(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        PlayerHealth otherPlayer = collision.collider.GetComponentInParent<PlayerHealth>();
        if (health > 0 && otherPlayer != null) otherPlayer.TakeDamage(contactDamage, transform.position, false);
    }

    public void TakeDamage(int amount, Vector2 from)
    {
        if (health <= 0) return;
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

    void ResetColor()
    {
        sprite.color = Color.white;
    }
}
