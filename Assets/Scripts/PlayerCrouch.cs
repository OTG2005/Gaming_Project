using UnityEngine;

/// <summary>
/// Erik crouches while S / Down Arrow is held (on the ground): he stops, his collider becomes
/// half as tall (crossbow bolts aimed at his chest fly over him) and the Animator's "crouch"
/// bool plays the Crouch animation (axe sheet sprite 22 / crossbow sheet sprite 12).
/// Put it on Erik next to PlayerController. "Dragon Hunt > Build Erik Crouch + Crossbow" adds it.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerCrouch : MonoBehaviour
{
    public KeyCode crouchKey = KeyCode.S;
    public KeyCode crouchKey2 = KeyCode.DownArrow;
    [Range(0.3f, 0.9f)]
    public float crouchHeight = 0.55f;      // collider height while crouching (part of the standing height)
    public LayerMask groundLayer;           // tick "Ground" (only used if Erik has no GroundCheck)

    public bool IsCrouching { get; private set; }

    Rigidbody2D rb; Animator anim; BoxCollider2D box; CapsuleCollider2D capsule;
    PlayerHealth health; GroundCheck groundCheck;
    Vector2 standSize, standOffset;

    void Reset() { groundLayer = LayerMask.GetMask("Ground"); }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        box = GetComponent<BoxCollider2D>();
        capsule = GetComponent<CapsuleCollider2D>();
        health = GetComponent<PlayerHealth>();
        groundCheck = GetComponentInChildren<GroundCheck>();
        if (groundLayer.value == 0) groundLayer = LayerMask.GetMask("Ground");
        if (box != null) { standSize = box.size; standOffset = box.offset; }
        else if (capsule != null) { standSize = capsule.size; standOffset = capsule.offset; }
    }

    void Update()
    {
        bool wants = (Input.GetKey(crouchKey) || Input.GetKey(crouchKey2))
                     && !PauseMenu.IsPaused && (health == null || !health.IsDead) && Grounded();
        if (wants != IsCrouching) SetCrouch(wants);
    }

    void FixedUpdate()
    {
        // no walking while crouched (turning around is still allowed)
        if (IsCrouching) rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    void OnDisable() { if (IsCrouching) SetCrouch(false); }

    void SetCrouch(bool on)
    {
        IsCrouching = on;
        if (anim != null && anim.runtimeAnimatorController != null) anim.SetBool("crouch", on);

        // smaller collider, feet stay on the ground
        Vector2 size = on ? new Vector2(standSize.x, standSize.y * crouchHeight) : standSize;
        Vector2 offset = on ? new Vector2(standOffset.x, standOffset.y - (standSize.y - size.y) * 0.5f) : standOffset;
        if (box != null) { box.size = size; box.offset = offset; }
        else if (capsule != null) { capsule.size = size; capsule.offset = offset; }
    }

    bool Grounded()
    {
        if (groundCheck != null) return groundCheck.IsGrounded;
        Collider2D c = box != null ? (Collider2D)box : capsule;
        if (c == null) return true;
        Bounds b = c.bounds;
        return Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.8f, 0.1f), 0f, groundLayer);
    }
}
