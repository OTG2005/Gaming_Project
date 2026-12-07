using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Erik's weapons: the AXE (PlayerAttack, axe sprite sheet) and - after the Crossbow Hunter has
/// been defeated and gave him his crossbow - the CROSSBOW (PlayerShooting, crossbow sprite sheet).
///
///   - BossScenario "Give Erik Crossbow" calls UnlockCrossbow(): Erik takes the crossbow and
///     switches to the crossbow sprite sheet.
///   - From then on Q (or 1 = axe, 2 = crossbow) switches between the two. X attacks with the
///     weapon in his hands (swings the axe / shoots a bolt).
///   - Switching swaps the animation clips of Erik's Animator (every clip has an axe and a crossbow
///     version), so the sprite sheet changes without restarting the animation.
///
/// "Dragon Hunt > Setup Level 5" adds this to Erik and fills it in.
/// </summary>
public class PlayerWeapon : MonoBehaviour
{
    public RuntimeAnimatorController axeController;                  // erik_spritesheet_v2_0
    public AnimatorOverrideController crossbowOverrides;             // erik_crossbow.overrideController (crossbow clips)
    public bool startWithCrossbow = false;
    public KeyCode switchKey = KeyCode.Q;
    public KeyCode axeKey = KeyCode.Alpha1;
    public KeyCode crossbowKey = KeyCode.Alpha2;
    public string pickupLine = "Take his crossbow, Erik!";           // Astrid says it (optional)

    public bool HasCrossbow { get; private set; }        // Erik owns the crossbow
    public bool CrossbowEquipped { get; private set; }   // he holds it right now

    Animator anim; PlayerAttack axe; PlayerShooting shooting; PlayerHealth health;
    AnimatorOverrideController live;                      // the controller Erik's Animator really uses
    Dictionary<AnimationClip, AnimationClip> crossbowClips = new Dictionary<AnimationClip, AnimationClip>();

    void Awake()
    {
        anim = GetComponent<Animator>();
        axe = GetComponent<PlayerAttack>();
        shooting = GetComponent<PlayerShooting>();
        health = GetComponent<PlayerHealth>();
        if (anim != null && axeController == null) axeController = anim.runtimeAnimatorController;

        if (anim != null && axeController != null)
        {
            // the base controller, wrapped so the clips can be swapped while the game runs
            live = new AnimatorOverrideController(axeController);
            anim.runtimeAnimatorController = live;
        }
        if (crossbowOverrides != null)
        {
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            crossbowOverrides.GetOverrides(pairs);
            foreach (var p in pairs) if (p.Value != null) crossbowClips[p.Key] = p.Value;
        }

        HasCrossbow = startWithCrossbow;
        Equip(startWithCrossbow, false);
    }

    /// Erik takes the crossbow (the Crossbow Hunter gives it to him) and holds it.
    public void UnlockCrossbow()
    {
        HasCrossbow = true;
        Equip(true, true);
    }

    void Update()
    {
        if (!HasCrossbow || PauseMenu.IsPaused || (health != null && health.IsDead)) return;
        if (Input.GetKeyDown(switchKey)) Equip(!CrossbowEquipped, false);
        else if (Input.GetKeyDown(axeKey)) Equip(false, false);
        else if (Input.GetKeyDown(crossbowKey)) Equip(true, false);
    }

    void Equip(bool crossbow, bool announce)
    {
        if (crossbow && !HasCrossbow) return;
        CrossbowEquipped = crossbow;
        if (axe != null) axe.enabled = !crossbow;
        if (shooting != null) shooting.enabled = crossbow;

        // swap the animation clips: crossbow version or the original axe one
        if (live != null)
        {
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            live.GetOverrides(pairs);
            for (int i = 0; i < pairs.Count; i++)
            {
                AnimationClip clip = null;
                if (crossbow) crossbowClips.TryGetValue(pairs[i].Key, out clip);
                pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, clip);
            }
            live.ApplyOverrides(pairs);
        }

        if (announce && crossbow)
        {
            var astrid = FindObjectOfType<FreyaCallout>();
            if (astrid != null && !string.IsNullOrEmpty(pickupLine)) astrid.Say(pickupLine);
        }
    }
}
