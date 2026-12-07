using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// HUNTERS' CAGE with a small village dragon. 3 axe hits (Erik's PlayerAttack, X):
/// the cage breaks open and the little dragon flies away.
///
/// SET UP on the cage (cage_dragon.png):
///   Layer = Enemy (ticked in PlayerAttack > Enemy Layers), BoxCollider2D Is Trigger ON, this script.
///   Broken Sprite = cage_broken.png.
///   Flying Dragon = a SWITCHED-OFF child with dragon_fly.png.
public class CagedVillageDragon : MonoBehaviour, IDamageable
{
    public int hitsToOpen = 3;
    public float hitCooldown = 0.2f;
    public Sprite brokenSprite;
    public GameObject flyingDragon;
    public Vector2 flyAway = new Vector2(6f, 9f);
    public float flyTime = 1.6f;
    public GameObject splintersPrefab;
    public string hitSound = "dummy_hit_wood";
    public string freeSound = "rune_pickup";
    public string freyaLine = "You freed it! Fly, little one!";
    public UnityEvent onFreed;

    int hits; bool open; float nextHit; SpriteRenderer sr; Vector3 home;

    void Awake() { sr = GetComponent<SpriteRenderer>(); home = transform.position; }

    void Update()
    {
        if (open || sr == null) return;          // soft blue pulse = "you can break this"
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
        sr.color = Color.Lerp(Color.white, new Color(0.8f, 0.9f, 1f), k * 0.5f);
    }

    /// Called by Erik's PlayerAttack.
    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (open || Time.time < nextHit) return;
        nextHit = Time.time + hitCooldown;
        hits++; SoundManager.Play(hitSound);
        if (hits >= hitsToOpen) StartCoroutine(Open());
        else StartCoroutine(Shake());
    }

    IEnumerator Shake()
    {
        for (float t = 0; t < 0.15f; t += Time.deltaTime) { transform.position = home + (Vector3)Random.insideUnitCircle * 0.06f; yield return null; }
        transform.position = home;
    }

    IEnumerator Open()
    {
        open = true;
        if (sr != null) { sr.color = Color.white; if (brokenSprite != null) sr.sprite = brokenSprite; }
        if (splintersPrefab != null) Destroy(Instantiate(splintersPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity), 1.5f);
        SoundManager.Play(freeSound);
        FreyaSays.Line(freyaLine);
        onFreed.Invoke();
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;

        if (flyingDragon != null)
        {
            flyingDragon.transform.SetParent(null);
            flyingDragon.SetActive(true);
            var dsr = flyingDragon.GetComponent<SpriteRenderer>();
            Vector3 a = flyingDragon.transform.position, b = a + (Vector3)flyAway;
            for (float t = 0; t < flyTime; t += Time.deltaTime)
            {
                float k = t / flyTime;
                flyingDragon.transform.position = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI * 4f) * 0.25f;
                if (dsr != null && k > 0.7f) { var c = dsr.color; c.a = 1f - (k - 0.7f) / 0.3f; dsr.color = c; }
                yield return null;
            }
            flyingDragon.SetActive(false);
        }
    }
}
