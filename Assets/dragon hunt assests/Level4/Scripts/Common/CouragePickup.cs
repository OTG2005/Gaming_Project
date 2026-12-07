using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON THE GOLDEN COURAGE ORB (sprite + CircleCollider2D, Is Trigger ON).
    /// Report: the courage spell gives the axe double damage for 10 seconds.
    public class CouragePickup : MonoBehaviour
    {
        public float seconds = 10f;
        public string sound = "rune_pickup";
        Vector3 home;

        void Awake() { home = transform.position; }
        void Update()
        {
            transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2.4f) * 0.12f;
            transform.Rotate(0f, 0f, 30f * Time.deltaTime);
        }

        void OnTriggerEnter2D(Collider2D c)
        {
            var hp = DH.AsPlayer(c); if (hp == null) return;
            hp.SendMessage("OnCourage", seconds, SendMessageOptions.DontRequireReceiver);
            DH.Sfx(sound);
            gameObject.SetActive(false);
        }
    }
}
