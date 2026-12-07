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
    /// Erik stops, the camera pans up to the cage, Freya speaks, then Level 5 loads.
    [RequireComponent(typeof(Collider2D))]
    public class FortressCageReveal : MonoBehaviour
    {
        public Transform cageTarget;
        public Camera cam;
        public float panTime = 1.5f;
        public float holdTime = 2f;
        public string freyaLine = "There - the cage, up in the fortress!";
        public string nextScene = "Level5";
        public string sound = "level_complete";
        bool done;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D c)
        {
            var hp = DH.AsPlayer(c);
            if (done || hp == null) return;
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
            Vector3 b = cageTarget != null ? new Vector3(cageTarget.position.x, cageTarget.position.y - 1f, a.z) : a;
            for (float t = 0; t < panTime; t += Time.deltaTime) { cam.transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / panTime)); yield return null; }
            DH.FreyaSay(freyaLine);
            DH.Sfx(sound);
            yield return new WaitForSeconds(holdTime);
            if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
        }
    }
}
