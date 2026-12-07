using UnityEngine;

namespace DragonHunt.Common
{
    /// Small helpers used by all Dragon Hunt level scripts.
    public static class DH
    {
        static PlayerHealth cached;

        /// Erik's PlayerHealth (your existing script). Found once and remembered.
        public static PlayerHealth Player
        {
            get
            {
                if (cached == null) cached = Object.FindObjectOfType<PlayerHealth>();
                return cached;
            }
        }

        /// Returns Erik's PlayerHealth if this collider belongs to Erik, otherwise null.
        public static PlayerHealth AsPlayer(Collider2D c)
        {
            return c == null ? null : c.GetComponentInParent<PlayerHealth>();
        }

        /// Plays a sound through your SoundManager (file name inside Assets/Resources/Audio).
        public static void Sfx(string name, float volume = 1f)
        {
            if (!string.IsNullOrEmpty(name)) SoundManager.Play(name, volume);
        }

        /// Makes Freya say a line (calls Say(string) on your Freya object, if it has one).
        public static void FreyaSay(string line, string voiceSound = "")
        {
            var freya = GameObject.Find("Freya");
            if (freya != null) freya.SendMessage("Say", line, SendMessageOptions.DontRequireReceiver);
            Sfx(voiceSound);
        }

        public static void SetAlpha(SpriteRenderer sr, float a)
        {
            if (sr == null) return;
            var c = sr.color; c.a = a; sr.color = c;
        }

        public static bool HasParam(Animator anim, string name)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return false;
            foreach (var p in anim.parameters) if (p.name == name) return true;
            return false;
        }
    }

    /// Sent to anything Erik's axe touches: SendMessage("OnAxeHit", AxeHit).
    public class AxeHit
    {
        public int damage;
        public Vector2 from;   // Erik's position when he swung
        public AxeHit(int d, Vector2 f) { damage = d; from = f; }
    }
}
