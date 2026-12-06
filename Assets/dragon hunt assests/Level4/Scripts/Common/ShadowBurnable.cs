using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace DragonHunt.Common
{
    /// PUT ON A GREEN-GLOWING BARRIER OR NET (sprite + BoxCollider2D, NOT trigger, so it blocks Erik).
    /// Only Shadow's fire (K) can remove it. The green glow pulses so the player knows (report).
    public class ShadowBurnable : MonoBehaviour
    {
        public SpriteRenderer sprite;
        public float pulseSpeed = 3f;
        public float burnTime = 1.2f;
        public UnityEvent onBurned;            // e.g. villagers behind it run away

        public bool Burned { get; private set; }
        Color baseColor;

        void Awake() { if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>(); if (sprite != null) baseColor = sprite.color; }

        void Update()
        {
            if (Burned || sprite == null) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed);
            sprite.color = Color.Lerp(baseColor, new Color(0.75f, 1f, 0.8f, baseColor.a), k * 0.35f);
        }

        public void Burn()
        {
            if (Burned) return;
            Burned = true;
            StartCoroutine(BurnRoutine());
        }

        IEnumerator BurnRoutine()
        {
            yield return new WaitForSeconds(0.35f);      // fire reaches it
            DH.Sfx("fire_burst");
            for (float t = 0; t < burnTime; t += Time.deltaTime)
            {
                float k = t / burnTime;
                if (sprite != null) sprite.color = Color.Lerp(new Color(0.4f, 1f, 0.5f, 1f), new Color(0.05f, 0.05f, 0.05f, 0f), k);
                transform.localScale = new Vector3(transform.localScale.x, Mathf.Lerp(transform.localScale.y, transform.localScale.y * 0.2f, Time.deltaTime * 2f), 1f);
                yield return null;
            }
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            onBurned.Invoke();
            gameObject.SetActive(false);
        }
    }
}
