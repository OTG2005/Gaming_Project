using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lab 6, Exercise #21 - "Create an Enemy that Spawns at a Certain Point", used for the boss ARMIES.
/// Put it on the trigger point (an object with a Collider2D, "Is Trigger" ticked).
///
/// Changes from the lab version:
///  - spawns "count" enemies ALL AT ONCE (4 for the Crossbow army, 6 for the Warlord army),
///    side by side around the spawn point
///  - spawns only ONCE (walking through the trigger again does nothing)
///  - knows when the whole army is defeated (Cleared / onCleared), so the BossScenario can wait for it
///  - when a BossScenario uses this army, the scenario decides WHEN to spawn (after the boss's intro)
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SpawnPoint : MonoBehaviour
{
    //Place the respawnable enemy prefab into this variable
    public Transform enemy;

    //Place the gameObject you want the enemy prefab to spawn at
    public Transform spawnPoint;

    [Header("Army")]
    public int count = 4;                   // how many enemies come at once
    public float spacing = 1.6f;            // distance between them
    [Tooltip("OFF when a BossScenario starts this army (it is then spawned after the boss's intro).")]
    public bool spawnOnPlayerEnter = true;

    public bool Spawned { get; private set; }
    public bool Cleared { get; private set; }
    public int Alive { get; private set; }
    public System.Action onCleared;

    readonly List<EnemyController> army = new List<EnemyController>();

    void Reset() { GetComponent<Collider2D>().isTrigger = true; }

    public void RespawnEnemy()
    {
        if (Spawned || enemy == null) return;
        Spawned = true;
        Transform at = spawnPoint != null ? spawnPoint : transform;

        for (int i = 0; i < count; i++)
        {
            // spread them out: 0, +1, -1, +2, -2 ... times spacing
            int step = (i + 1) / 2;
            float offset = (i % 2 == 1 ? step : -step) * spacing;
            Vector3 pos = at.position + new Vector3(offset, 0f, 0f);

            //Create an instance of the enemy at the spawn point's position and rotation values
            Transform t = Instantiate(enemy, pos, at.rotation);
            t.name = enemy.name + " " + (i + 1);

            var e = t.GetComponent<EnemyController>();
            if (e != null)
            {
                army.Add(e);
                Alive++;
                e.onDied += OnSoldierDied;
            }
        }
        if (Alive == 0) SetCleared();
    }

    void OnSoldierDied(EnemyController e)
    {
        Alive--;
        if (Alive <= 0) SetCleared();
    }

    void SetCleared()
    {
        if (Cleared) return;
        Cleared = true;
        onCleared?.Invoke();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!spawnOnPlayerEnter) return;
        if (other.CompareTag("Player") || other.GetComponentInParent<PlayerHealth>() != null)
            RespawnEnemy();
    }

    void OnDrawGizmos()
    {
        if (spawnPoint == null) return;
        Gizmos.color = Color.magenta;
        for (int i = 0; i < count; i++)
        {
            int step = (i + 1) / 2;
            float offset = (i % 2 == 1 ? step : -step) * spacing;
            Gizmos.DrawWireSphere(spawnPoint.position + new Vector3(offset, 0f, 0f), 0.3f);
        }
    }
}
