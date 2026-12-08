using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// END OF LEVEL 4 (report): "At the end Erik spots the cage holding the dragon high up in the fortress."
    /// SET UP: empty object at the great stone gate with a BoxCollider2D (Is Trigger ON).
    ///  - Cage Target : the small cage sprite high on the fortress tower (cage_dragon.png, glowing).
    ///  - Next Scene  : the name of your Level 5 scene (must be in File > Build Settings).
    /// Erik stops, the camera pans up to the cage, Freya speaks, then the screen fades and Level 5 loads.
    /// This is the EXIT of Level 4 (optional: it waits until everything in "Must Be Defeated" is beaten).
    [RequireComponent(typeof(Collider2D))]
    public class FortressCageReveal : MonoBehaviour
    {
        public Transform cageTarget;
        public Camera cam;
        public float panTime = 1.5f;
        public float holdTime = 2f;
        [Tooltip("How far the camera may rise while panning (the backgrounds end just above the normal view)")]
        public float camRise = 0.3f;
        public string freyaLine = "There - the cage, up in the fortress!";
        public string nextScene = "Level_5";
        public string sound = "level_complete";
        public float fadeTime = 1.2f;
        public System.Collections.Generic.List<GameObject> mustBeDefeated = new System.Collections.Generic.List<GameObject>();
        public string lockedLine = "We can't leave yet - the hunters are still here!";
        bool done; float nextLockedMsg;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D c)
        {
            var hp = DH.AsPlayer(c);
            if (done || hp == null) return;
            foreach (var e in mustBeDefeated)
                if (e != null && e.activeInHierarchy)
                {
                    if (Time.time > nextLockedMsg) { DH.FreyaSay(lockedLine); nextLockedMsg = Time.time + 3f; }
                    return;
                }
            done = true;
            StartCoroutine(Reveal(hp));
        }

        IEnumerator Reveal(PlayerHealth hp)
        {
            hp.SetMovement(false);
            var rb = hp.GetComponent<Rigidbody2D>(); if (rb != null) rb.velocity = Vector2.zero;
            if (cam == null) cam = Camera.main;
            var follow = cam.GetComponent("CameraFollow") as Behaviour;
            if (follow != null) follow.enabled = false;

            Vector3 a = cam.transform.position;
            Vector3 b = cageTarget != null ? new Vector3(cageTarget.position.x, Mathf.Min(cageTarget.position.y - 1f, a.y + camRise), a.z) : a;
            for (float t = 0; t < panTime; t += Time.deltaTime) { cam.transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / panTime)); yield return null; }
            DH.FreyaSay(freyaLine);
            DH.Sfx(sound);
            yield return new WaitForSeconds(holdTime);
            if (!string.IsNullOrEmpty(nextScene)) yield return NextLevelGate.FadeAndLoad(nextScene, fadeTime);
        }
    }
}
