using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The story of one boss in Level 5 (one BossScenario for the Crossbow Hunter, one for the Warlord).
///
///  1. MEET     Erik reaches the "meet" checkpoint -> the boss comes into view and says his intro
///              (ONLY ONCE - meeting him again later never repeats it). The intro is a Lab 9
///              dialogue (NPCDialogue on the boss): text box + the voice cut into parts, Enter / E skips.
///  2. LEAVE    The boss walks away to his waiting spot (he can't be hit and doesn't fight yet).
///  3. ARMY     His army (SpawnPoint) appears: all soldiers at once, and they fight Erik.
///  4. FIGHT    The army is beaten and Erik SEES the boss again (he is on screen, or Erik reached the
///              "fight" checkpoint) -> "after army" voice line, then the boss fight starts.
///  5. VOICES   Damage done to the boss: 25% -> attack line, 50% -> taunt line, 75% -> damage line.
///  6. DEFEAT   Defeat line, then onBossDefeated (hook the cutscene here) / the cutscene object is switched on.
///              Crossbow Hunter: he gives Erik his crossbow (Give Erik Crossbow).
///
/// Put it on an empty object (e.g. "CrossbowScenario"). "Dragon Hunt > Setup Level 5" fills it in.
/// Checkpoint 0 is where Erik starts; the Crossbow uses checkpoints 1 and 2, the Warlord 3 and 4.
/// </summary>
public class BossScenario : MonoBehaviour
{
    [Header("Who")]
    public EnemyController boss;            // the Crossbow Hunter or the Warlord (tick "Wait For Scenario" on him)
    public SpawnPoint army;                 // his army (trigger point + spawn point)

    [Header("Where")]
    public Transform meetCheckpoint;        // checkpoint where Erik meets the boss
    public Transform fightCheckpoint;       // checkpoint where the boss fight starts
    public Transform waitPoint;             // where the boss waits after leaving (empty = a bit past the fight checkpoint)
    public float waitOffset = 5f;           // used when Wait Point is empty
    public float reachDistance = 1f;        // Erik counts as "at the checkpoint" this close to it (on X)

    [Header("Meeting")]
    public float meetDistance = 6f;         // the boss stops this far in front of Erik to talk
    public float appearDistance = 11f;      // if he is far away he appears here (just off screen) and walks in
    public float armyDelay = 0.6f;          // after he starts leaving, the army comes
    public bool requireArmyCleared = true;  // the fight only starts when the whole army is defeated
    public float seeDistance = 14f;         // Erik "sees" the boss when he is on screen and this close

    [Header("Voice lines")]
    public NPCDialogue introDialogue;       // Lab 9 dialogue for the intro (if empty, Intro Clip is played)
    public AudioClip introClip;             // at the meet checkpoint (once)
    public AudioClip afterArmyClip;         // at the fight checkpoint
    public AudioClip damage25Clip;          // 25% of his health gone  (attack voice)
    public AudioClip damage50Clip;          // 50% gone                (taunt voice)
    public AudioClip damage75Clip;          // 75% gone                (damage voice)
    public AudioClip defeatClip;            // when he is defeated

    [Header("Astrid's hints (optional)")]
    public FreyaCallout astrid;
    public string astridOnMeet = "";
    public string astridOnFight = "";

    [Header("When the boss is defeated")]
    public GameObject cutscene;             // switched ON after the defeat line (leave empty for now)
    public float cutsceneDelay = 1.5f;
    public bool giveErikCrossbow = false;   // Crossbow Hunter: Erik gets his crossbow when he is defeated
    public UnityEvent onBossDefeated = new UnityEvent();

    public enum Stage { WaitingForMeet, Meeting, ArmyFight, WaitingForFight, Fight, Defeated }
    public Stage CurrentStage { get; private set; }

    Transform player;
    bool introPlayed, said25, said50, said75;

    void Start()
    {
        var p = FindObjectOfType<PlayerHealth>();
        if (p != null) player = p.transform;
        if (astrid == null) astrid = FindObjectOfType<FreyaCallout>();
        if (army != null) army.spawnOnPlayerEnter = false;       // we decide when the army comes
        if (cutscene != null) cutscene.SetActive(false);

        if (boss == null) { Debug.LogError(name + ": no boss assigned."); enabled = false; return; }
        boss.HoldForScenario();
        boss.onDamaged += OnBossDamaged;
        boss.onDied += OnBossDied;
        StartCoroutine(Run());
    }

    /// The boss is on the screen and not too far from Erik.
    bool ErikSeesBoss()
    {
        if (player == null || !player.gameObject.activeInHierarchy || boss == null) return false;
        if (Vector2.Distance(player.position, boss.transform.position) > seeDistance) return false;
        var cam = Camera.main;
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(boss.transform.position);
        return v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0f && v.y < 1f;
    }

    bool ErikAt(Transform checkpoint)
    {
        if (player == null || checkpoint == null || !player.gameObject.activeInHierarchy) return false;
        return player.position.x >= checkpoint.position.x - reachDistance;
    }

    IEnumerator Run()
    {
        // ---- 1. meet
        CurrentStage = Stage.WaitingForMeet;
        while (!ErikAt(meetCheckpoint)) yield return null;
        CurrentStage = Stage.Meeting;

        if (!introPlayed && !boss.IsDead)
        {
            introPlayed = true;
            // bring him into view in front of Erik
            float side = Mathf.Sign(boss.transform.position.x - player.position.x);
            if (side == 0f) side = 1f;
            float standX = player.position.x + side * meetDistance;
            if (Mathf.Abs(boss.transform.position.x - player.position.x) > appearDistance)
                boss.PlaceAt(new Vector2(player.position.x + side * appearDistance, boss.transform.position.y));
            boss.WalkTo(standX);
            for (float t = 0f; t < 4f && boss.IsMoving; t += Time.deltaTime) yield return null;
            boss.LookAtPlayer();

            if (introDialogue != null && introDialogue.StartDialogue())
            {
                // Lab 9 dialogue: wait until the last sentence is closed (Enter / E skips parts)
                while (introDialogue.IsPlaying) yield return null;
                if (!string.IsNullOrEmpty(astridOnMeet) && astrid != null) astrid.Say(astridOnMeet);
            }
            else
            {
                ClipPlayer.PlayStoryVoice(introClip);
                if (!string.IsNullOrEmpty(astridOnMeet) && astrid != null) astrid.Say(astridOnMeet);
                yield return new WaitForSeconds(introClip != null ? introClip.length : 1f);
            }
        }

        // ---- 2. he walks away, 3. his army comes
        float waitX = waitPoint != null ? waitPoint.position.x
                    : (fightCheckpoint != null ? fightCheckpoint.position.x + waitOffset : boss.transform.position.x + 15f);
        boss.WalkTo(waitX);
        CurrentStage = Stage.ArmyFight;
        yield return new WaitForSeconds(armyDelay);
        if (army != null) army.RespawnEnemy();

        // ---- 4. army beaten, then Erik sees the boss again (or reaches the fight checkpoint)
        CurrentStage = Stage.WaitingForFight;
        while (requireArmyCleared && army != null && !army.Cleared) yield return null;
        while (!ErikSeesBoss() && !ErikAt(fightCheckpoint)) yield return null;

        boss.LookAtPlayer();
        ClipPlayer.PlayStoryVoice(afterArmyClip);
        if (!string.IsNullOrEmpty(astridOnFight) && astrid != null) astrid.Say(astridOnFight);
        yield return new WaitForSeconds(afterArmyClip != null ? afterArmyClip.length : 0.5f);

        CurrentStage = Stage.Fight;
        boss.StartFight();
    }

    // ---- 5. voice lines at 25 / 50 / 75 % damage
    void OnBossDamaged(EnemyController e)
    {
        float done = 1f - e.HealthPercent;          // how much of his health Erik took
        if (e.IsDead) return;
        AudioClip line = null;
        if (done >= 0.75f && !said75) { said75 = said50 = said25 = true; line = damage75Clip; }
        else if (done >= 0.5f && !said50) { said50 = said25 = true; line = damage50Clip; }
        else if (done >= 0.25f && !said25) { said25 = true; line = damage25Clip; }
        if (line != null) ClipPlayer.PlayStoryVoice(line);
    }

    // ---- 6. defeat -> cutscene
    void OnBossDied(EnemyController e)
    {
        if (CurrentStage == Stage.Defeated) return;
        CurrentStage = Stage.Defeated;
        StopAllCoroutines();
        StartCoroutine(Defeated());
    }

    IEnumerator Defeated()
    {
        ClipPlayer.PlayStoryVoice(defeatClip);
        yield return new WaitForSeconds((defeatClip != null ? defeatClip.length : 0f) + cutsceneDelay);
        if (giveErikCrossbow)
        {
            var weapon = FindObjectOfType<PlayerWeapon>();
            if (weapon != null) weapon.UnlockCrossbow();
            else Debug.LogWarning(name + ": no PlayerWeapon on Erik - run Dragon Hunt > Setup Level 5.");
        }
        if (cutscene != null) cutscene.SetActive(true);
        else Debug.Log(name + ": boss defeated - the cutscene goes here (assign Cutscene or use On Boss Defeated).");
        onBossDefeated.Invoke();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        if (meetCheckpoint != null)  Gizmos.DrawLine(meetCheckpoint.position + Vector3.up * 3, meetCheckpoint.position - Vector3.up * 3);
        Gizmos.color = Color.red;
        if (fightCheckpoint != null) Gizmos.DrawLine(fightCheckpoint.position + Vector3.up * 3, fightCheckpoint.position - Vector3.up * 3);
        Gizmos.color = Color.yellow;
        if (waitPoint != null) Gizmos.DrawWireSphere(waitPoint.position, 0.5f);
    }
}
