
using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// Shield Bearer: walks at Erik and attacks when close.
    /// Takes damage from any direction and dies after 3 hits.
    public class ShieldFighter : MonoBehaviour
    {
        public int maxHealth = 3;
        public float detectRange = 8f;
        public float walkSpeed = 1.3f;
        public float attackRange = 1.5f;
        public float windUp = 0.5f;
        public float attackCooldown = 1.6f;
        public int attackDamage = 15;
        public float turnDelay = 1f;
        

        // Changed: Erik can now damage him from any direction.
        public bool blockFromFront = false;

        public float blockPush = 6f;
        public bool spriteFacesRight = true;

        public string blockSound = "axe_hit";
        public string hurtSound = "beast_hit";
        public string deathSound = "beast_defeat";
        public string freyaLine = "A Shield Bearer! Keep hitting him - three blows will break his guard.";

        int health;
        bool dead, busy, warned;

        float turnTimer, nextAttack, lastHitTime = -10f;
        float facing = 1f;

        Rigidbody2D rb;
        SpriteRenderer sr;
        Animator anim;
        PlayerHealth player;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponentInChildren<SpriteRenderer>();
            anim = GetComponent<Animator>();

            health = maxHealth;

            if (sr != null)
                facing = spriteFacesRight
                    ? (sr.flipX ? -1f : 1f)
                    : (sr.flipX ? 1f : -1f);

            if (rb == null)
                Debug.LogError("ShieldFighter on '" + name +
                    "': needs a Rigidbody2D", this);
        }

        void FixedUpdate()
        {
            if (dead || busy || rb == null) return;

            if (player == null)
                player = FindObjectOfType<PlayerHealth>();

            if (player == null) return;

            float dx = player.transform.position.x -
                       transform.position.x;

            if (Mathf.Abs(dx) > detectRange)
            {
                Stop();
                return;
            }

            if (!warned && !string.IsNullOrEmpty(freyaLine))
            {
                warned = true;
                DH.FreyaSay(freyaLine);
            }

            float dir = Mathf.Sign(dx);

            if (dir != facing)
            {
                Stop();
                turnTimer += Time.fixedDeltaTime;

                if (turnTimer >= turnDelay)
                {
                    Face(dir);
                    turnTimer = 0f;
                }

                return;
            }

            turnTimer = 0f;

            if (Mathf.Abs(dx) > attackRange * 0.9f)
            {
                rb.velocity = new Vector2(
                    facing * walkSpeed,
                    rb.velocity.y
                );

                SetFloat("Speed", walkSpeed);
            }
            else if (Time.time >= nextAttack)
            {
                StartCoroutine(Attack());
            }
            else
            {
                Stop();
            }
        }

        void Stop()
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            SetFloat("Speed", 0f);
        }

        void Face(float dir)
        {
            facing = dir;

            if (sr != null)
                sr.flipX = spriteFacesRight
                    ? dir < 0f
                    : dir > 0f;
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
                Vector2 d = player.transform.position -
                            transform.position;

                bool inFront = Mathf.Sign(d.x) == facing;

                if (inFront &&
                    Mathf.Abs(d.x) <= attackRange + 0.4f &&
                    Mathf.Abs(d.y) < 1.5f)
                {
                    player.TakeDamage(
                        attackDamage,
                        transform.position
                    );
                }
            }

            yield return new WaitForSeconds(0.4f);

            busy = false;
        }

        // Called by Erik's PlayerAttack script.
        public void Hit(Vector2 from)
        {
            if (dead) return;

            // Prevent the same swing from registering multiple hits.
            if (Time.time - lastHitTime < 0.2f)
                return;

            lastHitTime = Time.time;

            float side = Mathf.Sign(
                from.x - transform.position.x
            );

            // Only blocks if you manually enable blockFromFront.
            if (blockFromFront && side == facing)
            {
                DH.Sfx(blockSound);
                SetTrigger("Block");

                if (player == null)
                    player = FindObjectOfType<PlayerHealth>();

                if (player != null)
                {
                    var prb = player.GetComponent<Rigidbody2D>();

                    if (prb != null)
                    {
                        prb.velocity = new Vector2(
                            facing * blockPush,
                            2f
                        );
                    }
                }

                return;
            }

            // Every successful hit removes 1 health.
            health--;

            DH.Sfx(hurtSound);

            Debug.Log("Shield Bearer Health: " + health);

            if (health <= 0)
            {
                StartCoroutine(Die());
            }
            else
            {
                StartCoroutine(Flash());
            }
        }

        IEnumerator Flash()
        {
            if (sr == null) yield break;

            sr.color = new Color(1f, 0.4f, 0.4f);

            yield return new WaitForSeconds(0.12f);

            if (!dead)
                sr.color = Color.white;
        }

        IEnumerator Die()
        {
            dead = true;

            DH.Sfx(deathSound);

            rb.velocity = Vector2.zero;

            foreach (var c in GetComponents<Collider2D>())
                c.enabled = false;

            rb.simulated = false;

            if (sr != null)
            {
                for (float t = 0; t < 0.6f; t += Time.deltaTime)
                {
                    DH.SetAlpha(sr, 1f - t / 0.6f);
                    yield return null;
                }
            }

            gameObject.SetActive(false);
        }

        // Animator helpers.
        bool Has(string param)
        {
            if (anim == null) return false;

            foreach (var p in anim.parameters)
            {
                if (p.name == param)
                    return true;
            }

            return false;
        }

        void SetTrigger(string n)
        {
            if (Has(n))
                anim.SetTrigger(n);
        }

        void SetFloat(string n, float v)
        {
            if (Has(n))
                anim.SetFloat(n, v);
        }
    }
}
