using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON AN EMPTY OBJECT with a BoxCollider2D (Is Trigger ON).
    /// When Erik walks in, Freya says the line once (your Freya object must be named "Freya"
    /// and have your FreyaCallout script with Say(string)).
    [RequireComponent(typeof(Collider2D))]
    public class FreyaLineTrigger : MonoBehaviour
    {
        [TextArea] public string line = "Watch the charge!";
        public string voiceSound = "";       // e.g. freya_watch_the_charge
        public bool onlyOnce = true;
        bool done;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }

        void OnTriggerEnter2D(Collider2D c)
        {
            if ((done && onlyOnce) || DH.AsPlayer(c) == null) return;
            done = true;
            DH.FreyaSay(line, voiceSound);
        }
    }
}
