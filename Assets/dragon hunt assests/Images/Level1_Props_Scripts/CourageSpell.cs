using System.Collections;
using UnityEngine;

/// COURAGE SPELL pickup: Erik's axe does double damage for 10 seconds.
/// It does NOT change Erik's scripts: while the spell lasts it doubles PlayerAttack's damage value,
/// then puts it back.
///
/// SET UP on courage_spell.png: CircleCollider2D (Is Trigger ON) + this script.
/// To hide it inside a crate: switch it OFF and put it in the crate's BreakableProp > Spawn On Break.
public class CourageSpell : MonoBehaviour
{
    public float seconds = 10f;
    public int multiplier = 2;
    public Color erikTint = new Color(1f, 0.9f, 0.55f);   // Erik glows gold while it lasts
    public string sound = "rune_pickup";
    public string freyaLine = "A courage rune! Your axe hits twice as hard!";
    Vector3 home;

    void OnEnable() { home = transform.position; }
    void Update() { transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2.4f) * 0.12f; }

    void OnTriggerEnter2D(Collider2D c)
    {
        var attack = c.GetComponentInParent<PlayerAttack>();
        if (attack == null) return;
        var buff = attack.GetComponent<CourageBuff>();
        if (buff == null) buff = attack.gameObject.AddComponent<CourageBuff>();
        buff.Begin(attack, seconds, multiplier, erikTint);
        SoundManager.Play(sound);
        FreyaSays.Line(freyaLine);
        gameObject.SetActive(false);
    }
}

/// Added to Erik automatically by CourageSpell (you never add it yourself).
public class CourageBuff : MonoBehaviour
{
    PlayerAttack attack; SpriteRenderer sr; int baseDamage; float left; Color tint; bool active;

    public void Begin(PlayerAttack a, float seconds, int multiplier, Color t)
    {
        if (!active) { attack = a; baseDamage = a.damage; }
        attack.damage = baseDamage * Mathf.Max(1, multiplier);
        sr = GetComponent<SpriteRenderer>(); tint = t;
        left = Mathf.Max(left, seconds); active = true;
    }

    void Update()
    {
        if (!active) return;
        left -= Time.deltaTime;
        if (sr != null) sr.color = Color.Lerp(Color.white, tint, 0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
        if (left <= 0f) End();
    }

    void End()
    {
        active = false;
        if (attack != null) attack.damage = baseDamage;
        if (sr != null) sr.color = Color.white;
    }

    void OnDisable() { if (active) End(); }
}
