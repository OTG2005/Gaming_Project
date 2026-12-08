using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// ANYTHING ERIK CAN SMASH with his axe (X): crates, barrels, the fallen beams on the villager...
/// Works with Erik's own PlayerAttack (it is an IDamageable, like your enemies).
/// When it breaks it can switch ON hidden objects (the courage spell, an enemy...) and run "On Broken"
/// (e.g. VillagerEscape.Run on the trapped villager).
///
/// SET UP on the prop:
///   Layer = Enemy  (the layer ticked in Erik's PlayerAttack > Enemy Layers)
///   BoxCollider2D (Is Trigger OFF if it should block Erik)
///   this script
public class BreakableProp : MonoBehaviour, IDamageable
{
  
    public int hitsNeeded = 2;
    public float hitCooldown = 0.2f;
    public string hitSound = "dummy_hit_wood";
    public string breakSound = "beast_hit";
    public GameObject splintersPrefab;          // optional: splinters prefab

    [Header("What appears (switched-OFF objects in the scene)")]
    public List<GameObject> spawnOnBreak = new List<GameObject>();
    public float spawnDelay = 0.25f;
    public string freyaLine = "";

    public UnityEvent onBroken;

    int hits; bool broken; float nextHit; Vector3 home;

    void Awake() { home = transform.position; }

    /// Called by Erik's PlayerAttack.
    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (broken || Time.time < nextHit) return;
        nextHit = Time.time + hitCooldown;
        hits++;
        if (hitSound != "") SoundManager.Play(hitSound);
        if (hits >= hitsNeeded) StartCoroutine(Break());
        else StartCoroutine(Shake());
    }

    IEnumerator Shake()
    {
        for (float t = 0; t < 0.15f; t += Time.deltaTime) { transform.position = home + (Vector3)Random.insideUnitCircle * 0.07f; yield return null; }
        transform.position = home;
    }

    IEnumerator Break()
    {
        broken = true;
        if (breakSound != "") SoundManager.Play(breakSound, 0.8f);
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (splintersPrefab != null) Destroy(Instantiate(splintersPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity), 2f);

        var srs = GetComponentsInChildren<SpriteRenderer>();
        Vector3 s0 = transform.localScale;
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            foreach (var sr in srs) { var c = sr.color; c.a = 1f - k; sr.color = c; }
            transform.localScale = s0 * (1f + 0.25f * k);
            yield return null;
        }
        if (spawnDelay > 0.35f) yield return new WaitForSeconds(spawnDelay - 0.35f);
        foreach (var e in spawnOnBreak) if (e != null) e.SetActive(true);
        FreyaSays.Line(freyaLine);
        onBroken.Invoke();
        gameObject.SetActive(false);
    }
}
