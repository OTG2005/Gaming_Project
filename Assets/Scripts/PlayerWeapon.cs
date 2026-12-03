using UnityEngine;

/// <summary>
/// Erik's weapon. He starts with his AXE (PlayerAttack, axe sprite sheet). When the Crossbow Hunter
/// is defeated he gives Erik his crossbow (BossScenario "Give Erik Crossbow" calls UnlockCrossbow):
///   - the Animator switches to the crossbow sprite sheet (erik_crossbow override controller),
///   - the axe attack (PlayerAttack) is switched off and the crossbow (PlayerShooting, Lab 9) on.
/// "Dragon Hunt > Setup Level 5" adds this to Erik and fills it in.
/// </summary>
public class PlayerWeapon : MonoBehaviour
{
    public RuntimeAnimatorController axeController;        // erik_spritesheet_v2_0
    public RuntimeAnimatorController crossbowController;   // erik_crossbow.overrideController
    public bool startWithCrossbow = false;
    public string pickupLine = "Take his crossbow, Erik!"; // Astrid says it (optional)

    public bool HasCrossbow { get; private set; }

    Animator anim; PlayerAttack axe; PlayerShooting shooting;

    void Awake()
    {
        anim = GetComponent<Animator>();
        axe = GetComponent<PlayerAttack>();
        shooting = GetComponent<PlayerShooting>();
        if (anim != null && axeController == null) axeController = anim.runtimeAnimatorController;
        Apply(startWithCrossbow, false);
    }

    public void UnlockCrossbow() { Apply(true, true); }

    void Apply(bool crossbow, bool announce)
    {
        HasCrossbow = crossbow;
        if (axe != null) axe.enabled = !crossbow;
        if (shooting != null) shooting.enabled = crossbow;

        var ctrl = crossbow ? crossbowController : axeController;
        if (anim != null && ctrl != null && anim.runtimeAnimatorController != ctrl)
        {
            anim.runtimeAnimatorController = ctrl;
            var crouch = GetComponent<PlayerCrouch>();
            if (crouch != null && crouch.IsCrouching) anim.SetBool("crouch", true);
        }

        if (announce && crossbow)
        {
            var astrid = FindObjectOfType<FreyaCallout>();
            if (astrid != null && !string.IsNullOrEmpty(pickupLine)) astrid.Say(pickupLine);
        }
    }
}
