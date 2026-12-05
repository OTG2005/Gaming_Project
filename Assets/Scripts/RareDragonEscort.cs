using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Level 3 - The Harbour: the hunters have captured the rare young dragon.
///
/// The dragon is a CAPTIVE: it is tied to the escort Beast Rider with a rope and is dragged
/// along behind his back the whole way (Lab 6: a Transform target + MoveTowards in FixedUpdate).
/// When the rider climbs into the ship the dragon goes with him at the same moment:
/// same shrink, same fade, gone together. It never flies off on its own.
///
/// Only if the rider is knocked out does another hunter haul the dragon to the ship
/// (Lab 9: a Coroutine spreads that over time).
///
/// Put it on the rare dragon. Drag the escort beast rider into "Rider" and the
/// "ShipPoint" object into "Ship".
/// </summary>
public class RareDragonEscort : MonoBehaviour
{
    [Header("Who / where")]
    public Transform rider;                 // the escort beast rider (Escort Mode ticked)
    public Transform ship;                  // empty object on the ship's deck

    [Header("Dragged behind the rider")]
    public float behindDistance = 1.6f;     // how far behind the rider's back
    public float heightOffset = 0.6f;       // low: it is being dragged, not flying free
    public float followSpeed = 12f;
    public float struggleAmount = 0.12f;    // tugging against the rope
    public float struggleSpeed = 6f;
    public bool spriteFacesRight = true;    // untick if the dragon sprite looks left

    [Header("Rope (shows it is captive)")]
    public bool showRope = true;
    public Color ropeColor = new Color(0.45f, 0.3f, 0.15f);
    public float ropeWidth = 0.06f;
    public Vector2 ropeHandOffset = new Vector2(-0.3f, 0.9f);   // where the rider holds the rope

    [Header("Story")]
    public string freyaLine = "They're taking the dragon to the ship!";
    public string captiveSound = "sfx_baby_dragon_distress";
    public FreyaCallout freya;
    public UnityEvent onReachedShip = new UnityEvent();   // hook the end of level / cutscene here

    [Header("Only if the rider is knocked out")]
    public float haulTime = 3f;
    public float arcHeight = 2.5f;
    public float endScale = 0.25f;

    SpriteRenderer sr, riderSr;
    Rigidbody2D riderRb;
    LineRenderer rope;
    Vector3 myStartScale, riderStartScale;
    bool boarding, hauled, saidLine;

    void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        myStartScale = transform.localScale;
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();

        if (rider != null)
        {
            riderSr = rider.GetComponent<SpriteRenderer>();
            riderRb = rider.GetComponent<Rigidbody2D>();
            riderStartScale = rider.localScale;
            var br = rider.GetComponent<BeastRider>();
            if (br != null)
            {
                br.onBoarding += _ => boarding = true;
                br.onDied += _ => Haul();
            }
        }
        if (showRope) MakeRope();
    }

    void MakeRope()
    {
        rope = gameObject.AddComponent<LineRenderer>();
        rope.positionCount = 2;
        rope.useWorldSpace = true;
        rope.startWidth = rope.endWidth = ropeWidth;
        rope.material = new Material(Shader.Find("Sprites/Default"));
        rope.startColor = rope.endColor = ropeColor;
        if (sr != null) { rope.sortingLayerID = sr.sortingLayerID; rope.sortingOrder = sr.sortingOrder + 1; }
    }

    void Update()
    {
        if (hauled) return;

        // the rider is inside the ship -> the captive dragon is gone with him
        if (rider == null || !rider.gameObject.activeInHierarchy)
        {
            if (boarding) { onReachedShip.Invoke(); gameObject.SetActive(false); }
            else Haul();
            return;
        }

        // the moment the rider starts walking, the dragon cries for help
        if (!saidLine && riderRb != null && Mathf.Abs(riderRb.velocity.x) > 0.5f)
        {
            saidLine = true;
            SoundManager.Play(captiveSound);
            if (freya != null && !string.IsNullOrEmpty(freyaLine)) freya.Say(freyaLine);
        }
    }

    void FixedUpdate()
    {
        if (hauled || rider == null) return;

        // the beast rider sprite faces RIGHT; flipX = looking left
        float facing = (riderSr != null && riderSr.flipX) ? -1f : 1f;
        float size = riderStartScale.x != 0f ? rider.localScale.x / riderStartScale.x : 1f;   // < 1 while boarding

        Vector2 target = (Vector2)rider.position + size * new Vector2(
            -facing * behindDistance,
            heightOffset + Mathf.Sin(Time.time * struggleSpeed) * struggleAmount);

        if (boarding)
        {
            // climbing into the ship together: locked to the rider, same size, same fade
            transform.position = target;
            transform.localScale = myStartScale * size;
            if (sr != null && riderSr != null) { var c = sr.color; c.a = riderSr.color.a; sr.color = c; }
        }
        else
        {
            transform.position = Vector2.MoveTowards(transform.position, target, followSpeed * Time.fixedDeltaTime);
        }
        Face(facing);
    }

    void LateUpdate()
    {
        if (rope == null) return;
        rope.enabled = !hauled && rider != null && rider.gameObject.activeInHierarchy;
        if (!rope.enabled) return;

        float facing = (riderSr != null && riderSr.flipX) ? -1f : 1f;
        float size = riderStartScale.x != 0f ? rider.localScale.x / riderStartScale.x : 1f;
        Vector3 hand = rider.position + (Vector3)(size * new Vector2(ropeHandOffset.x * facing, ropeHandOffset.y));
        rope.SetPosition(0, hand);
        rope.SetPosition(1, transform.position);
        rope.startWidth = rope.endWidth = ropeWidth * size;
        float a = riderSr != null ? riderSr.color.a : 1f;
        rope.startColor = rope.endColor = new Color(ropeColor.r, ropeColor.g, ropeColor.b, a);
    }

    void Face(float dir)
    {
        if (sr != null) sr.flipX = spriteFacesRight ? dir < 0f : dir > 0f;
    }

    // the rider was knocked out: the other hunters haul the dragon onto the ship
    public void Haul()
    {
        if (hauled) return;
        hauled = true;
        SoundManager.Play(captiveSound);
        StartCoroutine(HaulToShip());
    }

    IEnumerator HaulToShip()
    {
        Vector3 start = transform.position;
        Vector3 end = ship != null ? ship.position : start + new Vector3(-8f, 4f, 0f);
        Face(Mathf.Sign(end.x - start.x));

        for (float t = 0f; t < 1f; t += Time.deltaTime / haulTime)
        {
            Vector3 pos = Vector3.Lerp(start, end, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
            transform.position = pos;
            transform.localScale = Vector3.Lerp(myStartScale, myStartScale * endScale, t);
            if (sr != null) { var c = sr.color; c.a = t < 0.6f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.6f) / 0.4f); sr.color = c; }
            yield return null;
        }
        onReachedShip.Invoke();
        gameObject.SetActive(false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        if (rider != null) Gizmos.DrawLine(transform.position, rider.position);
        if (ship != null) Gizmos.DrawWireSphere(ship.position, 0.4f);
    }
}
