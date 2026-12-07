using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace DragonHunt.Common
{
    /// PUT ON ERIK (once). Press K to call Shadow (report rules):
    ///  - standing in a ShadowGapZone  -> Shadow carries Erik over the gap
    ///  - a ShadowBurnable in front     -> Shadow burns the green barrier / net
    /// Then Shadow leaves and cannot be called again for 10 seconds.
    public class ShadowCaller : MonoBehaviour
    {
        public KeyCode callKey = KeyCode.K;
        public float cooldown = 10f;

        [Header("Shadow sprites (drag the PNGs' prefabs or scene objects, they get copied)")]
        public GameObject shadowFlyPrefab;     // sprite: shadow_fly.png
        public GameObject shadowFirePrefab;    // sprite: shadow_fire.png
        public float burnRange = 7f;

        [Header("Carry")]
        public float carryTime = 1.6f;
        public float carryHeight = 3f;
        public Vector2 riderOffset = new Vector2(-0.3f, 0.9f);   // where Erik sits on Shadow

        [Header("UI (optional)")]
        public Image cooldownFill;             // Image Type = Filled, it fills back up during the cooldown
        public GameObject readyIcon;           // switched on when Shadow can be called

        public float CooldownLeft { get; private set; }
        public bool Busy { get; private set; }
        ShadowGapZone zone;
        ErikAxeHits axe;

        void Awake() { axe = GetComponent<ErikAxeHits>(); }

        void Update()
        {
            if (CooldownLeft > 0f) CooldownLeft -= Time.deltaTime;
            if (cooldownFill != null) cooldownFill.fillAmount = 1f - Mathf.Clamp01(CooldownLeft / cooldown);
            if (readyIcon != null) readyIcon.SetActive(CooldownLeft <= 0f);

            if (Busy || CooldownLeft > 0f || !Input.GetKeyDown(callKey)) return;
            var hp = GetComponent<PlayerHealth>();
            if (hp != null && hp.IsDead) return;

            if (zone != null && zone.landingPoint != null) { StartCoroutine(Carry(zone)); return; }
            var target = FindBurnable();
            if (target != null) StartCoroutine(Burn(target));
            else DH.Sfx("ui_click");    // nothing to do here - no cooldown used
        }

        float Facing() { return axe != null ? axe.Facing() : Mathf.Sign(transform.localScale.x); }

        ShadowBurnable FindBurnable()
        {
            ShadowBurnable best = null; float bestD = burnRange;
            foreach (var b in FindObjectsOfType<ShadowBurnable>())
            {
                if (b.Burned) continue;
                float dx = b.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > burnRange || Mathf.Abs(b.transform.position.y - transform.position.y) > 4f) continue;
                if (Mathf.Sign(dx) != Facing() && Mathf.Abs(dx) > 1f) continue;
                if (Mathf.Abs(dx) < bestD) { bestD = Mathf.Abs(dx); best = b; }
            }
            return best;
        }

        IEnumerator Burn(ShadowBurnable target)
        {
            Busy = true; CooldownLeft = cooldown;
            DH.Sfx("shadow_roar");
            float side = Mathf.Sign(target.transform.position.x - transform.position.x);
            Vector3 hover = new Vector3(target.transform.position.x - side * 4f, transform.position.y + 3f, 0f);
            GameObject fly = shadowFirePrefab != null ? Instantiate(shadowFirePrefab) : null;
            if (fly != null)
            {
                Face(fly, side);
                Vector3 start = hover + new Vector3(-side * 14f, 4f, 0f);
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { fly.transform.position = Vector3.Lerp(start, hover, t / 0.6f); yield return null; }
                fly.transform.position = hover;
            }
            DH.Sfx("shadow_fire");
            target.Burn();
            yield return new WaitForSeconds(0.9f);
            if (fly != null)
            {
                Vector3 a = fly.transform.position, b = a + new Vector3(side * 14f, 6f, 0f);
                for (float t = 0; t < 0.7f; t += Time.deltaTime) { fly.transform.position = Vector3.Lerp(a, b, t / 0.7f); yield return null; }
                Destroy(fly);
            }
            Busy = false;
        }

        IEnumerator Carry(ShadowGapZone z)
        {
            Busy = true; CooldownLeft = cooldown;
            var hp = GetComponent<PlayerHealth>();
            var rb = GetComponent<Rigidbody2D>();
            if (hp != null) hp.SetMovement(false);
            if (rb != null) { rb.velocity = Vector2.zero; rb.simulated = false; }
            DH.Sfx("shadow_roar");

            float side = Mathf.Sign(z.landingPoint.position.x - transform.position.x);
            GameObject fly = shadowFlyPrefab != null ? Instantiate(shadowFlyPrefab) : null;
            Vector3 pick = transform.position - (Vector3)riderOffset;
            if (fly != null)
            {
                Face(fly, side);
                Vector3 s = pick + new Vector3(-side * 12f, 5f, 0f);
                for (float t = 0; t < 0.5f; t += Time.deltaTime) { fly.transform.position = Vector3.Lerp(s, pick, t / 0.5f); yield return null; }
            }
            Vector3 a = transform.position, b = z.landingPoint.position;
            for (float t = 0; t < carryTime; t += Time.deltaTime)
            {
                float k = t / carryTime;
                Vector3 p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * carryHeight;
                transform.position = p;
                if (fly != null) fly.transform.position = p - (Vector3)riderOffset;
                yield return null;
            }
            transform.position = b;
            if (rb != null) rb.simulated = true;
            if (hp != null) hp.SetMovement(true);
            if (fly != null)
            {
                Vector3 f0 = fly.transform.position, f1 = f0 + new Vector3(side * 12f, 6f, 0f);
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { fly.transform.position = Vector3.Lerp(f0, f1, t / 0.6f); yield return null; }
                Destroy(fly);
            }
            Busy = false;
        }

        static void Face(GameObject go, float side)
        {
            var sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.flipX = side < 0;     // the PNGs face right
        }

        void OnTriggerEnter2D(Collider2D c) { var z = c.GetComponent<ShadowGapZone>(); if (z != null) zone = z; }
        void OnTriggerExit2D(Collider2D c) { if (zone != null && c.GetComponent<ShadowGapZone>() == zone) zone = null; }
    }
}
