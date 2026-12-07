using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// The rope on the ground in front of the alarm bell.
    /// SET UP: empty object with a thin BoxCollider2D (Is Trigger ON) lying on the ground line
    /// (about 2 units wide, 0.3 tall). Erik can JUMP over it. Touching it rings the bell.
    [RequireComponent(typeof(Collider2D))]
    public class Tripwire : MonoBehaviour
    {
        public AlarmBell bell;
        void Reset() { GetComponent<Collider2D>().isTrigger = true; }
        void OnTriggerEnter2D(Collider2D c) { if (DH.AsPlayer(c) != null && bell != null) bell.Ring(); }
    }
}
