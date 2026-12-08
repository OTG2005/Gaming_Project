
using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    public class ShieldFighter : MonoBehaviour
    {
        [Header("Health")]
        public int maxHealth = 5;

        [Header("Movement")]
        public float detectRange = 15f;
        public float walkSpeed = 2.5f;
        public float turnDelay = 0.35f;

        [Header("Attack")]
        public float attackRange = 1.6f;
        public float windUp = 0.4f;
        public float attackCooldown = 1.3f;
        public int attackDamage = 15;
        public float attackRecovery = 0.3f;

        [Header("Defense")]
        public bool blockFromFront = true;
        [Range(0f, 1f)]
        public float blockChance = 0.4f;
        public float blockCooldown = 1.2f;
        public float blockPush = 6f;

        [Header("Facing")]
        public bool spriteFacesRight = true;

        [Header("Sounds")]
        public string hurtSound = "beast_hit";
        public string deathSound = "beast_defeat";
        public string blockSound = "axe_hit";

        [Header("Barricade")]
        public bool waitingForBarricade = true;

        private int health;
        private bool dead;
        private bool busy;
        private bool warned;

        private float turnTimer;
        private float nextAttack;
        private float nextBlock;
        private float lastHitTime = -10f;
        private float facing = 1f;

        private Rigidbody2D rb;
        private Collider2D body;
        private Collider2D playerBody;
        private SpriteRenderer sr;
        private Animator anim;
        private PlayerHealth player;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<Collider2D>();
            sr = GetComponentInChildren<SpriteRenderer>();
            anim = GetComponentInChildren<Animator>();

            health = maxHealth;
            facing = spriteFacesRight ? 1f : -1f;

            if (rb != null)
                rb.freezeRotation = true;
            else
                Debug.LogError("ShieldFighter needs a Rigidbody2D!", this);

            // Keep the Shield Bearer invisible until released.
            if (sr != null)
                DH.SetAlpha(sr, 0f);
        }

        void FixedUpdate()
        {
            if (dead || rb == null)
                return;

            // Do absolutely nothing until the barricade is destroyed.
            if (waitingForBarricade)
            {
                Stop();
                SetFloat("Speed", 0f);
                return;
            }

            if (busy)
                return;

            if (player == null)
            {
                player = FindObjectOfType<PlayerHealth>();
                playerBody = player != null ? player.GetComponent<Collider2D>() : null;
            }

            if (player == null)
            {
                Stop();
                return;
            }

            float dx = player.transform.position.x - transform.position.x;
            float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
            float distance = Mathf.Abs(dx);

            if (distance > detectRange)
            {
                Stop();
                SetFloat("Speed", 0f);
                return;
            }

            if (!warned)
            {
                warned = true;
                Debug.Log("Shield Bearer detected Erik!");
            }

            // Turn towards Erik.
            if (Mathf.Sign(dx) != facing && distance > 0.1f)
            {
                Stop();
                SetFloat("Speed", 0f);

                turnTimer += Time.fixedDeltaTime;

                if (turnTimer >= turnDelay)
                {
                    Face(dx);
                    turnTimer = 0f;
                }

                return;
            }

            turnTimer = 0f;

            // Chase Erik. His big shield collider stops him before his centre
            // gets close, so he also attacks once his body touches Erik's.
            if (distance > attackRange * 0.9f && EdgeGap() > 0.15f)
            {
                rb.velocity = new Vector2(
                    facing * walkSpeed,
                    rb.velocity.y
                );

                SetFloat("Speed", Mathf.Abs(rb.velocity.x));
            }
            else
            {
                Stop();
                SetFloat("Speed", 0f);

                if (Time.time >= nextAttack && dy < 1.5f)
                    StartCoroutine(Attack());
            }
        }

        // Horizontal space between his collider and Erik's (0 or less = touching).
        float EdgeGap()
        {
            if (body == null || playerBody == null || !body.enabled || !playerBody.enabled)
                return float.MaxValue;

            Bounds a = body.bounds;
            Bounds b = playerBody.bounds;

            return Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x);
        }

        void Stop()
        {
            if (rb != null)
                rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        void Face(float dx)
        {
            if (Mathf.Abs(dx) < 0.01f)
                return;

            facing = Mathf.Sign(dx);

            if (sr != null)
                sr.flipX = (facing < 0f) == spriteFacesRight;
        }

        IEnumerator Attack()
        {
            busy = true;
            nextAttack = Time.time + attackCooldown;

            Stop();

            SetTrigger("Attack");

            yield return new WaitForSeconds(windUp);

            if (!dead && player != null)
            {
                float dx = player.transform.position.x - transform.position.x;
                float dy = Mathf.Abs(player.transform.position.y - transform.position.y);

                bool playerInFront = Mathf.Sign(dx) == facing;
                bool playerInRange = Mathf.Abs(dx) <= attackRange + 0.5f
                                     || EdgeGap() <= 0.6f;

                if (playerInFront && playerInRange && dy < 1.5f)
                {
                    player.TakeDamage(attackDamage, transform.position);
                }
            }

            yield return new WaitForSeconds(attackRecovery);

            busy = false;
        }

        // Called by BreakableBarricade after the Shield Bearer appears.
        public void ReleaseFromBarricade()
        {
            waitingForBarricade = false;

            nextAttack = Time.time + 0.5f;

            Debug.Log("Shield Bearer released! He can now chase Erik.");
        }

        // Called by Erik's PlayerAttack.
        public void Hit(Vector2 from)
        {
            if (dead)
                return;

            // Being hit always wakes him up.
            if (waitingForBarricade)
                ReleaseFromBarricade();

            // Prevent one axe swing from registering multiple hits.
            if (Time.time - lastHitTime < 0.2f)
                return;

            lastHitTime = Time.time;

            float side = Mathf.Sign(from.x - transform.position.x);

            // Try to block attacks coming from the front.
            if (blockFromFront &&
                side == facing &&
                Time.time >= nextBlock &&
                Random.value < blockChance)
            {
                nextBlock = Time.time + blockCooldown;

                SetTrigger("Block");
                DH.Sfx(blockSound);

                if (player != null)
                {
                    Rigidbody2D playerRb =
                        player.GetComponent<Rigidbody2D>();

                    if (playerRb != null)
                    {
                        playerRb.velocity = new Vector2(
                            -facing * blockPush,
                            2f
                        );
                    }
                }

                return;
            }

            // The attack was not blocked.
            health--;

            DH.Sfx(hurtSound);
            SetTrigger("Damage");

            Debug.Log("Shield Bearer health: " + health);

            if (health <= 0)
                StartCoroutine(Die());
            else
                StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            if (sr == null)
                yield break;

            sr.color = Color.red;

            yield return new WaitForSeconds(0.12f);

            sr.color = Color.white;
        }

        IEnumerator Die()
        {
            dead = true;
            busy = true;

            DH.Sfx(deathSound);

            Stop();

            if (rb != null)
                rb.simulated = false;

            Collider2D[] colliders =
                GetComponentsInChildren<Collider2D>();

            foreach (Collider2D col in colliders)
                col.enabled = false;

            if (sr != null)
            {
                for (float t = 0; t < 0.5f; t += Time.deltaTime)
                {
                    DH.SetAlpha(sr, 1f - t / 0.5f);
                    yield return null;
                }
            }

            gameObject.SetActive(false);
        }

        bool Has(string parameter)
        {
            if (anim == null)
                return false;

            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.name == parameter)
                    return true;
            }

            return false;
        }

        void SetTrigger(string parameter)
        {
            if (Has(parameter))
                anim.SetTrigger(parameter);
        }

        void SetFloat(string parameter, float value)
        {
            if (Has(parameter))
                anim.SetFloat(parameter, value);
        }
    }
}
