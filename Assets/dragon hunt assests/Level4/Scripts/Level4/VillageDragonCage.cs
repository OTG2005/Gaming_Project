using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// Secondary goal (report): "Cages with village dragons glow to show that Erik's axe can break them.
    /// Breaking a cage frees the dragon."
    /// SET UP: cage_dragon.png (or the empty cage + a dragon child) with a BoxCollider2D (Is Trigger ON is fine).
    /// Drag a small dragon sprite object into Dragon if you want it to fly away separately.
    public class VillageDragonCage : MonoBehaviour
    {
        public int hitsNeeded = 3;
        public SpriteRenderer cageSprite;
        public Transform dragon;                // optional: flies up and away
        public string hitSound = "axe_hit";
        public string freeSound = "rune_pickup";
        public static int Freed;

        int hits; bool open;

        void Awake() { if (cageSprite == null) cageSprite = GetComponentInChildren<SpriteRenderer>(); }

        void Update()
        {
            if (open || cageSprite == null) return;      // runic glow pulse
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            cageSprite.color = Color.Lerp(Color.white, new Color(0.75f, 0.88f, 1f), k * 0.6f);
        }

        public void OnAxeHit(AxeHit hit)
        {
            if (open) return;
            hits++; DH.Sfx(hitSound);
            if (hits >= hitsNeeded) StartCoroutine(Free());
        }

        IEnumerator Free()
        {
            open = true; Freed++; DH.Sfx(freeSound);
            if (dragon != null)
            {
                dragon.SetParent(null);
                Vector3 a = dragon.position, b = a + new Vector3(4f, 9f, 0f);
                for (float t = 0; t < 1.5f; t += Time.deltaTime) { dragon.position = Vector3.Lerp(a, b, t / 1.5f); yield return null; }
                dragon.gameObject.SetActive(false);
            }
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { DH.SetAlpha(cageSprite, 1f - t / 0.5f); yield return null; }
            gameObject.SetActive(false);
        }
    }
}
