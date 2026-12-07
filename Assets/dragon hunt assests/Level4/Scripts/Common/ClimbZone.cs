using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON A LADDER / ROCK WALL with a BoxCollider2D (Is Trigger ON) covering the part Erik can climb.
    [RequireComponent(typeof(Collider2D))]
    public class ClimbZone : MonoBehaviour
    {
        void Reset() { GetComponent<Collider2D>().isTrigger = true; }
    }
}
