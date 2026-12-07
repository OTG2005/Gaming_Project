using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// TRAINING DUMMY - breaks after 3 hits of Erik's axe.
/// Works with Erik's own PlayerAttack (X key): it is an IDamageable, exactly like your enemies.
/// Your PlayerSounds already plays the wood sound when it hits a TrainingDummy.
///
/// SET UP on the dummy:
///   Layer = Enemy  (the layer ticked in PlayerAttack > Enemy Layers)
///   BoxCollider2D (Is Trigger ON = Erik walks through, OFF = it blocks him)
///   this script
public class TrainingDummy : MonoBehaviour, IDamageable
{
  
    public int hitsToBreak = 3;
    public float hitCooldown = 0.2f;             // one swing = one hit

    
    public float wobbleAngle = 12f;
    public Color hitColor = new Color(1f, 0.8f, 0.6f);
    public GameObject piecesPrefab;              // optional: splinters prefab

  
    public string freyaLineOnBreak = "Good! Now you're ready for the real hunters.";

    
    public float destroyDelay = 0.6f;
    public UnityEvent onBroken;

    int hits; bool broken; float nextHit;
    SpriteRenderer sr; Quaternion homeRot; Vector3 homeScale;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        homeRot = transform.localRotation; homeScale = transform.localScale;
    }

    /// Called by Erik's PlayerAttack.
    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (broken || Time.time < nextHit) return;
        nextHit = Time.time + hitCooldown;
        hits++;
        float dir = Mathf.Sign(transform.position.x - fromPosition.x);
        if (hits >= hitsToBreak) StartCoroutine(Break(dir));
        else StartCoroutine(Wobble(dir));
    }

    IEnumerator Wobble(float dir)
    {
        if (sr != null) sr.color = hitColor;
        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            float a = Mathf.Sin(t / 0.35f * Mathf.PI * 3f) * wobbleAngle * (1f - t / 0.35f);
            transform.localRotation = homeRot * Quaternion.Euler(0, 0, -a * dir);
            if (t > 0.1f && sr != null) sr.color = Color.white;
            yield return null;
        }
        transform.localRotation = homeRot;
        if (sr != null) sr.color = Color.white;
    }

    IEnumerator Break(float dir)
    {
        broken = true;
        SoundManager.Play("beast_hit", 0.7f);
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (piecesPrefab != null) Destroy(Instantiate(piecesPrefab, transform.position + Vector3.up * 0.8f, Quaternion.identity), 2f);
        FreyaSays.Line(freyaLineOnBreak);
        onBroken.Invoke();
        for (float t = 0; t < destroyDelay; t += Time.deltaTime)
        {
            float k = t / destroyDelay;
            transform.localRotation = homeRot * Quaternion.Euler(0, 0, -dir * 80f * k);   // topples over
            transform.localScale = homeScale * (1f - 0.2f * k);
            if (sr != null) { var col = sr.color; col.a = 1f - k; sr.color = col; }
            yield return null;
        }
        Destroy(gameObject);
    }
}
