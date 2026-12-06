using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT AT THE EDGE OF A GAP THAT IS TOO WIDE TO JUMP (BoxCollider2D, Is Trigger ON, about 2 units wide).
    /// Drag an empty object on the other side into Landing Point.
    /// While Erik stands here and presses K, Shadow carries him across.
    [RequireComponent(typeof(Collider2D))]
    public class ShadowGapZone : MonoBehaviour
    {
        public Transform landingPoint;
        public SpriteRenderer hintGlow;       // optional green glow that pulses while Erik is here
        bool inside;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void Update()
        {
            if (hintGlow == null) return;
            DH.SetAlpha(hintGlow, inside ? 0.5f + 0.5f * Mathf.Sin(Time.time * 6f) : 0.25f);
        }

        void OnTriggerEnter2D(Collider2D c) { if (DH.AsPlayer(c) != null) inside = true; }
        void OnTriggerExit2D(Collider2D c) { if (DH.AsPlayer(c) != null) inside = false; }

        void OnDrawGizmos()
        {
            if (landingPoint == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, landingPoint.position);
            Gizmos.DrawWireSphere(landingPoint.position, 0.3f);
        }
    }
}
