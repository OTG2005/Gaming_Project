using UnityEngine;

/// PUT ON A VILLAGER. Run() makes him run away and disappear.
/// Call Run() from a BreakableProp "On Broken ()" (the fallen beams), or tick Run On Start.
public class VillagerEscape : MonoBehaviour
{
    public bool runOnStart = false;
    public float speed = 4f;
    public float direction = -1f;          // -1 = left (back to the safe gate), 1 = right
    public float runDistance = 12f;
    public string freyaLine = "";

    bool running; float startX; Vector3 basePos; SpriteRenderer sr;

    void Start() { sr = GetComponentInChildren<SpriteRenderer>(); if (runOnStart) Run(); }

    public void Run()
    {
        if (running) return;
        running = true; startX = transform.position.x; basePos = transform.position;
        if (sr != null) sr.flipX = direction < 0;      // the villager sprites face right
        FreyaSays.Line(freyaLine);
    }

    void Update()
    {
        if (!running) return;
        basePos += Vector3.right * direction * speed * Time.deltaTime;
        transform.position = basePos + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.06f;
        float d = Mathf.Abs(transform.position.x - startX);
        if (sr != null && d > runDistance * 0.7f) { var c = sr.color; c.a = 1f - (d - runDistance * 0.7f) / (runDistance * 0.3f); sr.color = c; }
        if (d > runDistance) gameObject.SetActive(false);
    }
}
