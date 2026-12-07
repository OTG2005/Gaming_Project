using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON ERIK (once). Lets him climb anything that has a ClimbZone (ladders, rock walls).
    /// Report: "Climb - W or Up arrow - climb ladders, ledges and walls".
    [RequireComponent(typeof(Rigidbody2D))]
    public class ErikClimb : MonoBehaviour
    {
        public float climbSpeed = 3.5f;
        public KeyCode upKey = KeyCode.W, upKey2 = KeyCode.UpArrow;
        public KeyCode downKey = KeyCode.S, downKey2 = KeyCode.DownArrow;
        public KeyCode jumpKey = KeyCode.Space;
        public Animator animator;               // optional: bool "Climbing"

        public bool IsClimbing { get; private set; }
        Rigidbody2D rb; float normalGravity; int zones;

        void Awake() { rb = GetComponent<Rigidbody2D>(); normalGravity = rb.gravityScale; if (animator == null) animator = GetComponentInChildren<Animator>(); }

        void Update()
        {
            bool up = Input.GetKey(upKey) || Input.GetKey(upKey2);
            bool down = Input.GetKey(downKey) || Input.GetKey(downKey2);
            if (zones > 0 && !IsClimbing && (up || down)) StartClimb();
            if (IsClimbing && (zones == 0 || Input.GetKeyDown(jumpKey))) StopClimb();
        }

        void FixedUpdate()
        {
            if (!IsClimbing) return;
            float v = 0f;
            if (Input.GetKey(upKey) || Input.GetKey(upKey2)) v = climbSpeed;
            else if (Input.GetKey(downKey) || Input.GetKey(downKey2)) v = -climbSpeed;
            rb.velocity = new Vector2(rb.velocity.x * 0.5f, v);
        }

        void StartClimb()
        {
            IsClimbing = true; rb.gravityScale = 0f; rb.velocity = Vector2.zero;
            if (DH.HasParam(animator, "Climbing")) animator.SetBool("Climbing", true);
        }

        void StopClimb()
        {
            IsClimbing = false; rb.gravityScale = normalGravity;
            if (DH.HasParam(animator, "Climbing")) animator.SetBool("Climbing", false);
        }

        void OnTriggerEnter2D(Collider2D c) { if (c.GetComponent<ClimbZone>() != null) zones++; }
        void OnTriggerExit2D(Collider2D c)
        {
            if (c.GetComponent<ClimbZone>() != null) zones = Mathf.Max(0, zones - 1);
        }
    }
}
