using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace DragonHunt.Common
{
    /// "Gate locked until the area is clear" (report).
    /// PUT ON AN EMPTY OBJECT with a BoxCollider2D (Is Trigger ON) across the fight area.
    ///  - Enemies : drag every enemy of this fight.
    ///  - Walls   : objects with BoxCollider2D that block the way out (gate sprite, invisible wall). Turned ON when Erik walks in.
    /// When every enemy is defeated (destroyed or switched off) the walls switch OFF and On Cleared runs.
    [RequireComponent(typeof(Collider2D))]
    public class ArenaLock : MonoBehaviour
    {
        public List<GameObject> enemies = new List<GameObject>();
        public List<GameObject> walls = new List<GameObject>();
        public bool lockOnEnter = true;
        public string freyaLineOnLock = "";
        public string freyaLineOnClear = "";
        public string lockSound = "checkpoint_light";
        public UnityEvent onCleared;

        bool locked, cleared;

        void Reset() { GetComponent<Collider2D>().isTrigger = true; }
        void Start() { foreach (var w in walls) if (w != null) w.SetActive(!lockOnEnter); }

        void OnTriggerEnter2D(Collider2D c)
        {
            if (locked || cleared || DH.AsPlayer(c) == null) return;
            locked = true;
            foreach (var w in walls) if (w != null) w.SetActive(true);
            DH.Sfx(lockSound);
            if (freyaLineOnLock != "") DH.FreyaSay(freyaLineOnLock);
        }

        void Update()
        {
            if (!locked || cleared) return;
            foreach (var e in enemies) if (e != null && e.activeInHierarchy) return;
            cleared = true;
            foreach (var w in walls) if (w != null) w.SetActive(false);
            if (freyaLineOnClear != "") DH.FreyaSay(freyaLineOnClear);
            onCleared.Invoke();
        }

        /// Alarm bells add extra raiders to the fight.
        public void AddEnemy(GameObject e) { if (!enemies.Contains(e)) enemies.Add(e); }
    }
}
