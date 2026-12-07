using UnityEngine;

/// Level 3: the captured rare dragon is dragged behind the escort Beast Rider.
/// Same idea as Lab 6 "enemy that follows the player", but the target is the rider.
/// When the rider climbs into the ship the dragon goes with him (same size, same fade),
/// and when the rider disappears, the dragon disappears too.
public class RareDragonEscort : MonoBehaviour
{
    public Transform rider;               // drag the escort beast rider here
    public float behindDistance = 1.6f;   // how far behind the rider's back
    public float heightOffset = 0.6f;
    public float followSpeed = 12f;

    SpriteRenderer sr;
    SpriteRenderer riderSr;
    Vector3 startScale;
    float riderStartSize;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        riderSr = rider.GetComponent<SpriteRenderer>();
        startScale = transform.localScale;
        riderStartSize = rider.localScale.x;
    }

    void FixedUpdate()
    {
        // the rider is gone (inside the ship) -> so is the dragon
        if (!rider.gameObject.activeSelf)
        {
            gameObject.SetActive(false);
            return;
        }

        // behind his back: the rider looks left when flipX is ticked
        float facing = riderSr.flipX ? -1f : 1f;
        float size = rider.localScale.x / riderStartSize;   // smaller while he climbs into the ship
        Vector2 target = (Vector2)rider.position + new Vector2(-facing * behindDistance, heightOffset) * size;

        transform.position = Vector2.MoveTowards(transform.position, target, followSpeed * Time.fixedDeltaTime);
        transform.localScale = startScale * size;
        sr.flipX = riderSr.flipX;

        Color c = sr.color;
        c.a = riderSr.color.a;   // fades out together with the rider
        sr.color = c;
    }
}
