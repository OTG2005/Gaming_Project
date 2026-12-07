using System.Collections;
using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON A PLATFORM (sprite + BoxCollider2D on the Ground layer).
    /// When Erik lands on it: it shakes, then falls, then comes back after a few seconds.
    /// Level 1: crumbling lookout planks.  Level 4: crumbling rock ledges / steps.
    public class CrumblingPlatform : MonoBehaviour
    {
        public float shakeTime = 1f;      // Level 1 planks 1 s, Level 4 rock 0.7 s
        public float shakeAmount = 0.06f;
        public float fallDistance = 6f;
        public float fallTime = 0.6f;
        public float respawnTime = 4f;
        public string crackSound = "dummy_hit_wood";

        Vector3 home; bool busy;
        Collider2D[] cols; SpriteRenderer[] srs;

        void Awake() { home = transform.position; cols = GetComponentsInChildren<Collider2D>(); srs = GetComponentsInChildren<SpriteRenderer>(); }

        void OnCollisionEnter2D(Collision2D c)
        {
            if (busy || DH.AsPlayer(c.collider) == null) return;
            if (c.transform.position.y < transform.position.y) return;     // only when landing on top
            StartCoroutine(Crumble());
        }

        IEnumerator Crumble()
        {
            busy = true;
            DH.Sfx(crackSound);
            for (float t = 0; t < shakeTime; t += Time.deltaTime)
            {
                transform.position = home + (Vector3)Random.insideUnitCircle * shakeAmount * (t / shakeTime + 0.3f);
                yield return null;
            }
            foreach (var c in cols) c.enabled = false;
            Vector3 a = home, b = home + Vector3.down * fallDistance;
            for (float t = 0; t < fallTime; t += Time.deltaTime)
            {
                float k = t / fallTime;
                transform.position = Vector3.Lerp(a, b, k * k);
                foreach (var s in srs) DH.SetAlpha(s, 1f - k);
                yield return null;
            }
            yield return new WaitForSeconds(respawnTime);
            transform.position = home;
            foreach (var s in srs) DH.SetAlpha(s, 1f);
            foreach (var c in cols) c.enabled = true;
            busy = false;
        }
    }
}
