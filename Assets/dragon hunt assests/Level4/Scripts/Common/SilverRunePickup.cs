using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON THE SILVER RUNE (sprite + CircleCollider2D, Is Trigger ON).
    /// Report: every level has one hidden silver rune that gives 20 health.
    public class SilverRunePickup : MonoBehaviour
    {
        public int heal = 20;
        public static int Collected;           // HUD can read this
        public TMPro.TMP_Text hudText;         // optional TextMeshPro text "SILVER RUNE 0/1"
        public string sound = "silver_rune_pickup";
        Vector3 home;

        void Awake() { home = transform.position; Collected = 0; }
        void Update() { transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.12f; }

        void OnTriggerEnter2D(Collider2D c)
        {
            var hp = DH.AsPlayer(c); if (hp == null) return;
            hp.Heal(heal); Collected++;
            if (hudText != null) hudText.text = "SILVER RUNE " + Collected + "/1";
            DH.Sfx(sound);
            gameObject.SetActive(false);
        }
    }
}
