using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    public class BreakableBarricade : MonoBehaviour
    {
        public int hitsNeeded = 3;
        public SpriteRenderer sprite;
        public Collider2D blocker;
        public GameObject revealOnBreak;        // shield bearer, hidden until the barricade breaks
        public float hitCooldown = 0.35f;
        public float shakeAmount = 0.08f;
        public float shakeTime = 0.15f;
        public float fadeTime = 0.4f;
        public string hitSound = "axe_hit";
        public string breakSound = "rune_pickup";

        int hits;
        bool broken;
        float lastHit = -10f;
        Vector3 home;
        Coroutine shaking;

        void Awake()
        {
            if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
            if (blocker == null) blocker = GetComponent<Collider2D>();
            if (blocker == null)
                Debug.LogError("BreakableBarricade on '" + name + "': no Collider2D found", this);
            home = transform.position;

            if (revealOnBreak != null) revealOnBreak.SetActive(false);
        }

        [ContextMenu("Test Hit")]
        void TestHit() { OnAxeHit(null); }

        public void OnAxeHit(AxeHit hit)
        {
            if (broken) return;
            if (Time.time - lastHit < hitCooldown) return;
            lastHit = Time.time;

            hits++;
            Debug.Log("Barricade hit " + hits + "/" + hitsNeeded);
            DH.Sfx(hitSound);

            if (hits >= hitsNeeded) StartCoroutine(Break());
            else
            {
                if (shaking != null) StopCoroutine(shaking);
                shaking = StartCoroutine(Shake());
            }
        }

        IEnumerator Shake()
        {
            for (float t = 0; t < shakeTime; t += Time.deltaTime)
            {
                transform.position = home + (Vector3)(Random.insideUnitCircle * shakeAmount);
                yield return null;
            }
            transform.position = home;
        }

        IEnumerator Break()
        {
            broken = true;
            if (shaking != null) StopCoroutine(shaking);
            transform.position = home;
            DH.Sfx(breakSound);

            if (blocker != null) blocker.enabled = false;

            SpriteRenderer revealSr = null;
            if (revealOnBreak != null)
            {
                revealOnBreak.SetActive(true);
                revealSr = revealOnBreak.GetComponentInChildren<SpriteRenderer>();
                if (revealSr != null) DH.SetAlpha(revealSr, 0f);
            }

            if (sprite != null)
            {
                for (float t = 0; t < fadeTime; t += Time.deltaTime)
                {
                    float k = t / fadeTime;
                    DH.SetAlpha(sprite, 1f - k);
                    if (revealSr != null) DH.SetAlpha(revealSr, k);
                    transform.position = home + (Vector3)(Random.insideUnitCircle * shakeAmount * (1f - k));
                    yield return null;
                }
            }
            if (revealSr != null) DH.SetAlpha(revealSr, 1f);

            gameObject.SetActive(false);
        }
    }
}