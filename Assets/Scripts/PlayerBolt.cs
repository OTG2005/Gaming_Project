using UnityEngine;

/// <summary>
/// Lab 9, Exercise #27 - the bolt Erik shoots with the Crossbow Hunter's crossbow (the lab's PlayerBullet).
///  - hits an enemy  -> reduces its health, then disappears
///  - hits a wall / the ground -> disappears
///  - flies for "lifeTime" seconds without hitting anything -> disappears
///
/// Prefab ("Assets/prefab/ErikBolt.prefab", made by Dragon Hunt > Build Erik Crouch + Crossbow):
/// SpriteRenderer (arrow pointing RIGHT), trigger Collider2D, Rigidbody2D with Gravity Scale 0.
/// </summary>
public class PlayerBolt : MonoBehaviour
{
    public float speed = 16f;
    public PlayerShooting player; //a variable that stores the Shooting script that is attached to the Player
    //This can be used as a more elegant alternative to FindObjectOfType<PlayerShooting>()
    public int damage = 20;
    public LayerMask groundLayer;           // tick "Ground" (the lab's "Wall" tag)

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    private float timer = 0;
    private float lifeTime = 2;

    void Reset() { groundLayer = LayerMask.GetMask("Ground"); }

    // Start is called before the first frame update
    void Start()
    {
        // intialises the sprite renderer and rigidbody of the bullet
        // and accesses the script on the player that shoots the bullet
        if (player == null) player = FindObjectOfType<PlayerShooting>();
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");

        //makes sure the bullet and player are in the same direction
        if (player != null && player.sr != null) sr.flipX = player.sr.flipX;
    }

    void Update()
    {
        if (sr.flipX)
        {
            rb.velocity = new Vector2(-speed, rb.velocity.y);
        }
        else
        {
            rb.velocity = new Vector2(speed, rb.velocity.y);
        }
        // makes sure the bullet gets destroyed after a few seconds so it doesnt travel
        // FOREVER
        if ((timer += Time.deltaTime) >= lifeTime)
        {
            Destroy(gameObject);
        }
    }

    // Damage to the enemy
    void OnTriggerEnter2D(Collider2D other)
    {
        // never hurt Erik, Astrid or Shadow
        if (other.GetComponentInParent<PlayerHealth>() != null || other.GetComponentInParent<Freya_Controller>() != null
            || other.GetComponentInParent<Shadow>() != null) return;

        if (other.tag == "Enemy" || other.GetComponentInParent<EnemyController>() != null)
        {
            var enemy = other.GetComponentInParent<IDamageable>();
            var ec = other.GetComponentInParent<EnemyController>();
            if (ec != null && !ec.IsTargetable) return;          // a boss who is still talking: fly past
            if (enemy != null) enemy.TakeDamage(damage, player != null ? (Vector2)player.transform.position : (Vector2)transform.position);
            Destroy(gameObject);
            return;
        }

        if (other.tag == "Wall" || ((1 << other.gameObject.layer) & groundLayer.value) != 0)
        {
            Destroy(gameObject);
        }
    }
}
