using UnityEngine;

/// <summary>
/// Lab 9, Exercise #27 - Erik shoots bolts with the crossbow (the lab's ABShooting script).
/// Switched on by PlayerWeapon after the Crossbow Hunter is defeated (until then Erik uses his axe).
/// The attack key (X) still triggers the "attack" animation (PlayerAnimatorParams); with the
/// crossbow animator that animation is the shooting one.
/// </summary>
public class PlayerShooting : MonoBehaviour
{
    public KeyCode Return = KeyCode.X;      // the shooting key (same as the axe attack key)
    public Transform shootingPoint;         // empty child near the tip of the crossbow
    public GameObject bullet;               // the ErikBolt prefab
    public SpriteRenderer sr;
    public float cooldown = 0.45f;          // time between two shots
    public float shootDelay = 0.15f;        // the bolt leaves when the shooting animation fires

    float cooldownTimer;
    PlayerHealth health;
    PlayerCrouch crouch;

    public void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<PlayerHealth>();
        crouch = GetComponent<PlayerCrouch>();
    }

    public void Update()
    {
        if (PauseMenu.IsPaused || (health != null && health.IsDead)) return;
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
        if (Input.GetKeyDown(Return) && cooldownTimer <= 0f)
        {
            cooldownTimer = cooldown;
            Invoke(nameof(Shooting), shootDelay); //see function definition below
        }
    }

    public void Shooting()
    {
        if (bullet == null || shootingPoint == null) { Debug.LogWarning("PlayerShooting: drag the ErikBolt prefab and the ShootingPoint in."); return; }

        // the ShootingPoint follows the way Erik is looking
        var p = shootingPoint.localPosition;
        p.x = Mathf.Abs(p.x) * (sr != null && sr.flipX ? -1f : 1f);
        shootingPoint.localPosition = p;

        Vector3 pos = shootingPoint.position;
        if (crouch != null && crouch.IsCrouching) pos.y -= 0.8f;   // shoots lower while crouched

        var b = Instantiate(bullet, pos, shootingPoint.rotation);
        var bolt = b.GetComponent<PlayerBolt>();
        if (bolt != null) bolt.player = this;
    }
}
