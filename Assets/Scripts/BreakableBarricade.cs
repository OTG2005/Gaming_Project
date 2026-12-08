
using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    public class BreakableBarricade : MonoBehaviour
    {
        [Header("Barricade Settings")]
        public int hitsNeeded = 3;
        public SpriteRenderer sprite;
        public Collider2D blocker;
        public GameObject revealOnBreak;

        [Header("Hit Effects")]
        public float hitCooldown = 0.35f;
        public float shakeAmount = 0.08f;
        public float shakeTime = 0.15f;
        public float fadeTime = 0.4f;

        [Header("Sounds")]
        public string hitSound = "axe_hit";
        public string breakSound = "rune_pickup";

        [Header("Freya Dialogue")]
        public FreyaWarningDialogue freyaDialogue;

        private int hits;
        private bool broken;
        private float lastHit = -10f;
        private Vector3 home;
        private Coroutine shaking;

        void Awake()
        {
            if (sprite == null)
                sprite = GetComponentInChildren<SpriteRenderer>();

            if (blocker == null)
                blocker = GetComponent<Collider2D>();

            if (blocker == null)
                Debug.LogError(
                    "BreakableBarricade on '" + name +
                    "': no Collider2D found", this);

            home = transform.position;

            if (revealOnBreak != null)
                revealOnBreak.SetActive(false);
        }

        [ContextMenu("Test Hit")]
        void TestHit()
        {
            OnAxeHit(null);
        }

        public void OnAxeHit(AxeHit hit)
        {
            if (broken)
                return;

            if (Time.time - lastHit < hitCooldown)
                return;

            lastHit = Time.time;

            hits++;

            Debug.Log("Barricade hit " + hits + "/" + hitsNeeded);

            DH.Sfx(hitSound);

            if (hits >= hitsNeeded)
            {
                StartCoroutine(Break());
            }
            else
            {
                if (shaking != null)
                    StopCoroutine(shaking);

                shaking = StartCoroutine(Shake());
            }
        }

        IEnumerator Shake()
        {
            for (float t = 0; t < shakeTime; t += Time.deltaTime)
            {
                transform.position =
                    home + (Vector3)(Random.insideUnitCircle * shakeAmount);

                yield return null;
            }

            transform.position = home;
        }

        IEnumerator Break()
        {
            broken = true;

            if (shaking != null)
                StopCoroutine(shaking);

            transform.position = home;

            DH.Sfx(breakSound);

            // Remove the barricade collision.
            if (blocker != null)
                blocker.enabled = false;

            SpriteRenderer revealSr = null;

            // Reveal the Shield Bearer.
            if (revealOnBreak != null)
            {
                revealOnBreak.SetActive(true);

                // Show Freya's warning when the Shield Bearer appears.
                if (freyaDialogue != null)
                {
                    freyaDialogue.ShowWarning();
                }
                else
                {
                    Debug.LogWarning(
                        "Freya Dialogue is not assigned on " + name);
                }

                revealSr =
                    revealOnBreak.GetComponentInChildren<SpriteRenderer>();

                if (revealSr != null)
                    DH.SetAlpha(revealSr, 0f);
            }

            // Fade out the green barricade
            // while the Shield Bearer fades in.
            if (sprite != null)
            {
                for (float t = 0; t < fadeTime; t += Time.deltaTime)
                {
                    float k = t / fadeTime;

                    DH.SetAlpha(sprite, 1f - k);

                    if (revealSr != null)
                        DH.SetAlpha(revealSr, k);

                    transform.position =
                        home + (Vector3)(
                            Random.insideUnitCircle *
                            shakeAmount * (1f - k));

                    yield return null;
                }
            }

            if (revealSr != null)
                DH.SetAlpha(revealSr, 1f);

            // Let the Shield Bearer start fighting now that he is visible.
            if (revealOnBreak != null)
            {
                ShieldFighter fighter =
                    revealOnBreak.GetComponentInChildren<ShieldFighter>();

                if (fighter != null)
                    fighter.ReleaseFromBarricade();
            }

            // Remove the broken barricade.
            gameObject.SetActive(false);
        }
    }
}
