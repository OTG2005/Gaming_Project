using System.Collections;
using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON ERIK (once).
    /// When the attack key is pressed it hits everything in front of Erik that has
    /// one of the new level scripts (enemies, cages, debris...). Your old PlayerAttack can stay
    /// for the animation and the old enemies - this script only sends "OnAxeHit".
    /// Also handles the Courage spell (double damage for a few seconds).
    public class ErikAxeHits : MonoBehaviour
    {
        [Header("Keys (report: R). X is kept because your game already uses it)")]
        public KeyCode attackKey = KeyCode.R;
        public KeyCode altAttackKey = KeyCode.X;

        [Header("Hit")]
        public int damage = 1;
        public float hitDelay = 0.12f;      // wait for the swing to reach the front
        public float cooldown = 0.35f;      // report: short wait between attacks
        public float range = 1.1f;          // how far in front
        public float radius = 0.8f;
        public Vector2 offset = new Vector2(0f, 0.9f);   // from Erik's feet to his chest
        public LayerMask hitLayers = ~0;

        [Header("Facing (Erik looks left when flipX is true or scale.x < 0)")]
        public SpriteRenderer erikSprite;
        public bool invertFacing = false;

        [Header("Courage spell")]
        public GameObject courageEffect;     // optional glow child, switched on while active
        public float CourageLeft { get; private set; }

        float nextAttack;

        void Awake() { if (erikSprite == null) erikSprite = GetComponentInChildren<SpriteRenderer>(); }

        void Update()
        {
            if (CourageLeft > 0f)
            {
                CourageLeft -= Time.deltaTime;
                if (courageEffect != null) courageEffect.SetActive(CourageLeft > 0f);
            }
            if (Time.time < nextAttack) return;
            var hp = GetComponent<PlayerHealth>();
            if (hp != null && hp.IsDead) return;
            if (Input.GetKeyDown(attackKey) || Input.GetKeyDown(altAttackKey))
            {
                nextAttack = Time.time + cooldown;
                StartCoroutine(Swing());
            }
        }

        public float Facing()
        {
            float f = Mathf.Sign(transform.localScale.x);
            if (erikSprite != null && erikSprite.flipX) f = -f;
            return invertFacing ? -f : f;
        }

        IEnumerator Swing()
        {
            yield return new WaitForSeconds(hitDelay);
            Vector2 center = (Vector2)transform.position + offset + new Vector2(Facing() * range, 0f);
            int dmg = CourageLeft > 0f ? damage * 2 : damage;
            var hit = new AxeHit(dmg, transform.position);
            var done = new System.Collections.Generic.HashSet<GameObject>();
            foreach (var c in Physics2D.OverlapCircleAll(center, radius, hitLayers))
            {
                if (c.transform.IsChildOf(transform)) continue;
                var root = c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject;
                if (!done.Add(root)) continue;
                root.SendMessage("OnAxeHit", hit, SendMessageOptions.DontRequireReceiver);
            }
        }

        /// Called by CouragePickup.
        public void OnCourage(float seconds)
        {
            CourageLeft = Mathf.Max(CourageLeft, seconds);
            if (courageEffect != null) courageEffect.SetActive(true);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector2 center = (Vector2)transform.position + offset + new Vector2(Facing() * range, 0f);
            Gizmos.DrawWireSphere(center, radius);
        }
    }
}
