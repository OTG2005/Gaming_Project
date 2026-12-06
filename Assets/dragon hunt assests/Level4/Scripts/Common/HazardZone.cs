using UnityEngine;

namespace DragonHunt.Common
{
    /// A trigger area that hurts Erik while it is ACTIVE.
    /// Used by: fire-arrow rings (L1), forge vents, molten pour (L4). Other scripts switch Active on/off.
    /// You can also use it alone (Always Active) for any fire on the ground.
    [RequireComponent(typeof(Collider2D))]
    public class HazardZone : MonoBehaviour
    {
        public int damage = 10;
        public float repeatEvery = 1f;        // hurts again every second while standing in it
        public bool alwaysActive = false;
        public bool Active { get; set; }
        float next;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerStay2D(Collider2D c)
        {
            if (!(Active || alwaysActive) || Time.time < next) return;
            var hp = DH.AsPlayer(c); if (hp == null) return;
            hp.TakeDamage(damage, transform.position);
            next = Time.time + repeatEvery;
        }
    }
}
