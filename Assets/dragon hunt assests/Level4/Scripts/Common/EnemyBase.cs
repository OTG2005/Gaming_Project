using System.Collections;
using UnityEngine;

namespace DragonHunt.Common
{
    /// Shared brain for the new enemies (Beast Rider L1, Dagger Raider, Shield Bearer).
    /// You never add this one by itself - add BeastRiderL1 / DaggerRaider / ShieldBearer.
    /// Needs: SpriteRenderer, Rigidbody2D (Freeze Rotation Z), CapsuleCollider2D, layer "Enemy".
    /// Animator is optional; if it has these parameters they are used:
    ///   Speed (float)  Attack (trigger)  Hurt (trigger)  Dead (bool)  Charge (bool)  Block (trigger)
    [RequireComponent(typeof(Rigidbody2D))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [Header("Health")]
        public int maxHealth = 2;
        public float hurtFlash = 0.12f;
        public float knockbackTaken = 3f;

        [Header("Detection (report: hunters only attack when Erik comes close)")]
        public float detectRange = 9f;
        public bool spriteFacesRight = true;   // the sheets face right; set false if yours face left

        [Header("Sounds")]
        public string hurtSound = "beast_hit";
        public string deathSound = "beast_defeat";

        protected Rigidbody2D rb; protected SpriteRenderer sr; protected Animator anim;
        protected int hp; protected bool dead; protected Transform player;
        protected float facing = -1f;          // -1 = looking left (towards Erik coming from the left)

        public bool IsDead => dead;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>(); rb.freezeRotation = true;
            sr = GetComponentInChildren<SpriteRenderer>(); anim = GetComponentInChildren<Animator>();
            hp = maxHealth;
        }

        protected virtual void Start() { if (DH.Player != null) player = DH.Player.transform; }

        protected bool PlayerNear(float range)
        {
            if (player == null || !player.gameObject.activeInHierarchy) return false;
            var ph = DH.Player; if (ph != null && ph.IsDead) return false;
            return Mathf.Abs(player.position.x - transform.position.x) < range && Mathf.Abs(player.position.y - transform.position.y) < 4f;
        }

        protected float DirToPlayer() { return player == null ? facing : Mathf.Sign(player.position.x - transform.position.x); }

        protected void Face(float dir)
        {
            if (dir == 0) return;
            facing = Mathf.Sign(dir);
            if (sr != null) sr.flipX = spriteFacesRight ? facing < 0 : facing > 0;
        }

        protected void SetSpeedParam(float v) { if (DH.HasParam(anim, "Speed")) anim.SetFloat("Speed", Mathf.Abs(v)); }
        protected void Trigger(string p) { if (DH.HasParam(anim, p)) anim.SetTrigger(p); }
        protected void SetBool(string p, bool v) { if (DH.HasParam(anim, p)) anim.SetBool(p, v); }

        /// Hurts Erik if he is inside a box in front of this enemy.
        protected bool HitPlayerInFront(float reach, float height, int damage)
        {
            if (player == null) return false;
            float dx = (player.position.x - transform.position.x) * facing;
            float dy = player.position.y - transform.position.y;
            if (dx > -0.3f && dx < reach && Mathf.Abs(dy) < height)
            {
                DH.Player.TakeDamage(damage, transform.position);
                return true;
            }
            return false;
        }

        /// Sent by ErikAxeHits.
        public virtual void OnAxeHit(AxeHit hit)
        {
            if (dead) return;
            if (!CanBeHit(hit)) return;
            hp -= hit.damage;
            DH.Sfx(hurtSound);
            StartCoroutine(Flash());
            float dir = Mathf.Sign(transform.position.x - hit.from.x);
            rb.velocity = new Vector2(dir * knockbackTaken, 1.5f);
            Trigger("Hurt");
            if (hp <= 0) StartCoroutine(Die());
            else OnHurt();
        }

        protected virtual bool CanBeHit(AxeHit hit) { return true; }
        protected virtual void OnHurt() { }

        IEnumerator Flash()
        {
            if (sr == null) yield break;
            sr.color = new Color(1f, 0.45f, 0.45f); yield return new WaitForSeconds(hurtFlash); if (!dead) sr.color = Color.white;
        }

        /// Report: "When a hunter's health goes to 0 he gets knocked out or runs."
        protected virtual IEnumerator Die()
        {
            dead = true; SetBool("Dead", true); DH.Sfx(deathSound);
            rb.velocity = Vector2.zero; rb.isKinematic = true;      // stays where he fell
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;   // Erik can walk through
            yield return new WaitForSeconds(0.6f);
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { DH.SetAlpha(sr, 1f - t / 0.8f); yield return null; }
            gameObject.SetActive(false);              // ArenaLock counts this as defeated
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
            Gizmos.DrawWireCube(transform.position, new Vector3(detectRange * 2f, 4f, 0f));
        }
    }
}
