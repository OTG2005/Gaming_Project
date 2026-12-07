using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// LEVEL 4 UNIQUE TRAP - "Crashing tide".
    /// A wave rushes up the beach every few seconds. If Erik TOUCHES the wave,
    /// every other script on him is frozen and he is thrown back a few steps (once per wave).
    ///
    /// SET UP: empty object "Tide" with this script (no collider needed on it).
    /// Child "tide_wave" = wave sprite + BoxCollider2D (Is Trigger ON), NO Rigidbody2D.
    /// Drag the child into Wave Sprite AND Wave Collider.
    public class TideWave : MonoBehaviour
    {
        public SpriteRenderer waveSprite;
        public Collider2D waveCollider;        // the trigger collider on the wave sprite
        public float interval = 5f;
        public float warnTime = 0.8f;          // the water pulls back first (the tell)
        public float rushTime = 1.1f;
        public float pushDirection = -1f;      // -1 = towards the sea on the left
        public float knockbackDistance = 4f;   // how many "steps" he is thrown back
        public float knockbackDuration = 0.4f; // how long the throw takes
        public float hopHeight = 0.6f;         // small hop during the throw (0 = none)
        public int damage = 5;
        public float travel = 6f;              // how far the wave moves up the beach
        public string sound = "amb_wind_loop";

        bool rushing, touchable, hitThisWave, knockingBack;
        Vector3 home;
        float next;
        ContactFilter2D filter;
        readonly List<Collider2D> hits = new List<Collider2D>();

        void Awake()
        {
            if (waveCollider == null)
                Debug.LogError("TideWave on '" + name + "': Wave Collider slot is EMPTY", this);
            if (waveSprite != null) home = waveSprite.transform.position;
            if (waveCollider != null) waveCollider.isTrigger = true;
            filter = new ContactFilter2D();
            filter.NoFilter();
            filter.useTriggers = true;
            next = Time.time + interval;
        }

        void Update()
        {
            if (Time.time >= next && !rushing) StartCoroutine(Rush());
        }

        void FixedUpdate()
        {
            if (!touchable || hitThisWave || knockingBack || waveCollider == null) return;

            hits.Clear();
            Physics2D.OverlapCollider(waveCollider, filter, hits);
            foreach (var c in hits)
            {
                var hp = DH.AsPlayer(c);
                if (hp == null) continue;

                hitThisWave = true;   // only one knockback per wave
                hp.TakeDamage(damage, hp.transform.position - Vector3.right * pushDirection);

                var rb = hp.GetComponent<Rigidbody2D>();
                if (rb != null) StartCoroutine(Knockback(hp, rb));
                else Debug.LogWarning("TideWave: Erik has no Rigidbody2D", hp);
                break;
            }
        }

        IEnumerator Knockback(PlayerHealth hp, Rigidbody2D rb)
        {
            knockingBack = true;
            Debug.Log("Wave KNOCKBACK started");                 // DEBUG
            hp.SetMovement(false);

            // freeze every other script on Erik (his movement script included)
            var frozen = new List<MonoBehaviour>();
            foreach (var mb in rb.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb.enabled && mb != (MonoBehaviour)hp)
                {
                    mb.enabled = false;
                    frozen.Add(mb);
                }
            }

            Vector2 start = rb.position;
            for (float t = 0; t < knockbackDuration; t += Time.fixedDeltaTime)
            {
                float k = t / knockbackDuration;
                float x = start.x + pushDirection * knockbackDistance * k;
                float y = start.y + Mathf.Sin(k * Mathf.PI) * hopHeight;
                rb.position = new Vector2(x, y);
                rb.velocity = Vector2.zero;
                yield return new WaitForFixedUpdate();
            }

            rb.velocity = Vector2.zero;
            foreach (var mb in frozen) if (mb != null) mb.enabled = true;   // give his scripts back
            hp.SetMovement(true);
            knockingBack = false;
        }

        IEnumerator Rush()
        {
            rushing = true;
            hitThisWave = false;
            DH.Sfx(sound, 0.8f);

            // warning: water pulls back, harmless
            if (waveSprite != null)
            {
                for (float t = 0; t < warnTime; t += Time.deltaTime)
                {
                    waveSprite.transform.position = home + Vector3.right * pushDirection * 0.8f * (t / warnTime);
                    DH.SetAlpha(waveSprite, 0.6f);
                    yield return null;
                }
            }

            // rush: wave moves up the beach and throws Erik back on touch
            touchable = true;
            for (float t = 0; t < rushTime; t += Time.deltaTime)
            {
                float k = t / rushTime;
                if (waveSprite != null)
                {
                    waveSprite.transform.position = home + Vector3.right * -pushDirection * travel * Mathf.Sin(k * Mathf.PI);
                    DH.SetAlpha(waveSprite, 1f - k * 0.3f);
                }
                yield return null;
            }
            touchable = false;

            if (waveSprite != null) { waveSprite.transform.position = home; DH.SetAlpha(waveSprite, 0.6f); }
            next = Time.time + interval;
            rushing = false;
        }
    }
}