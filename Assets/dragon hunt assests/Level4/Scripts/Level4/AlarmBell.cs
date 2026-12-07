using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// LEVEL 4 UNIQUE TRAP - "Tripwire alarm bell".
    /// Ring() is called by a Tripwire or a WatchLight. The bell swings, rings, and Dagger Raiders run in.
    ///
    /// SET UP: alarm_bell.png sprite with this script. Make 1-2 empty "RaiderSpawn" points off-screen
    /// (to the right). Drag a Dagger Raider PREFAB into Raider Prefab.
    /// Optional: drag the ArenaLock of this area so the new raiders must be beaten before the gate opens.
    public class AlarmBell : MonoBehaviour
    {
        public DaggerRaider raiderPrefab;
        public Transform[] spawnPoints;
        public float spawnGap = 0.6f;
        public ArenaLock addToArena;
        public string bellSound = "checkpoint_light";
        public string freyaLine = "The alarm! More of them!";
        public Transform bellPart;              // the swinging part (optional, otherwise the whole sprite)

        public bool Rung { get; private set; }

        public void Ring()
        {
            if (Rung) return;
            Rung = true;
            StartCoroutine(RingRoutine());
        }

        IEnumerator RingRoutine()
        {
            DH.Sfx(bellSound); DH.FreyaSay(freyaLine);
            Transform swing = bellPart != null ? bellPart : transform;
            Quaternion home = swing.localRotation;
            StartCoroutine(Swing(swing, home));
            foreach (var sp in spawnPoints)
            {
                yield return new WaitForSeconds(spawnGap);
                if (raiderPrefab == null || sp == null) continue;
                var r = Instantiate(raiderPrefab, sp.position, Quaternion.identity);
                r.detectRange = 30f;            // they come straight for Erik
                if (addToArena != null) addToArena.AddEnemy(r.gameObject);
            }
        }

        IEnumerator Swing(Transform s, Quaternion home)
        {
            for (float t = 0; t < 2.5f; t += Time.deltaTime)
            {
                s.localRotation = home * Quaternion.Euler(0, 0, Mathf.Sin(t * 14f) * 18f * (1f - t / 2.5f));
                if (Mathf.Repeat(t, 0.5f) < Time.deltaTime) DH.Sfx(bellSound, 0.6f);
                yield return null;
            }
            s.localRotation = home;
        }
    }
}
