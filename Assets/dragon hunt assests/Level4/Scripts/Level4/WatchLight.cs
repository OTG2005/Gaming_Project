using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// LEVEL 4 UNIQUE TRAP - "Watch-light" (the camp is heavily guarded - report).
    /// A lantern on a watchtower swings a cone of light over the path. If the cone stays on Erik
    /// for a moment, the alarm bell rings and extra Dagger Raiders run in.
    ///
    /// SET UP: lantern.png sprite high up. Child "Cone" = light_cone.png sprite with its PIVOT AT THE TOP
    /// (the narrow end) + PolygonCollider2D (Is Trigger ON). Put this script on the Cone.
    public class WatchLight : MonoBehaviour
    {
        public float swingAngle = 35f;          // degrees left and right of straight down
        public float swingSpeed = 0.6f;
        public float spotTime = 0.6f;           // Erik must stay in the light this long
        public AlarmBell alarm;
        public Color calm = new Color(1f, 0.9f, 0.55f, 0.35f);
        public Color spotted = new Color(1f, 0.35f, 0.25f, 0.55f);

        SpriteRenderer sr; float inLight; bool fired;

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            if (fired) { if (sr != null) sr.color = spotted; return; }
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * swingSpeed * Mathf.PI) * swingAngle);
            if (sr != null) sr.color = Color.Lerp(calm, spotted, inLight / spotTime);
        }

        void OnTriggerStay2D(Collider2D c)
        {
            if (fired || DH.AsPlayer(c) == null) return;
            inLight += Time.deltaTime;
            if (inLight >= spotTime) { fired = true; if (alarm != null) alarm.Ring(); }
        }

        void OnTriggerExit2D(Collider2D c) { if (DH.AsPlayer(c) != null) inLight = 0f; }
    }
}
