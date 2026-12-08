using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The story of one boss in Level 5 (one BossScenario for the Crossbow Hunter, one for the Warlord).
///
///  1. MEET     Erik reaches the "meet" checkpoint -> the boss comes into view and says his intro
///              (ONLY ONCE - meeting him again later never repeats it).
///  2. LEAVE    The boss walks away to his waiting spot (he can't be hit and doesn't fight yet).
///  3. ARMY     His army (SpawnPoint) appears: all soldiers at once, and they fight Erik.
///  4. FIGHT    Erik reaches the "fight" checkpoint (after beating the army) -> "after army" voice
///              line, then the boss fight starts.
///  5. VOICES   Damage done to the boss: 25% -> attack line, 50% -> taunt line, 75% -> damage line.
///  6. DEFEAT   Defeat line, then onBossDefeated (hook the cutscene here) / the cutscene object is switched on.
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

    [Header("Voice lines")]
    public NPCDialogue introDialogue;       // the intro as a dialogue box + voice. Empty = only introClip
    public AudioClip introClip;             // at the meet checkpoint (once) - used when there is no introDialogue
    public NPCDialogue afterArmyDialogue;   // at the fight checkpoint, as a dialogue box + voice. Empty = only afterArmyClip
    public AudioClip afterArmyClip;         // at the fight checkpoint
    public AudioClip damage25Clip;          // 25% of his health gone  (attack voice)
    public AudioClip damage50Clip;          // 50% gone                (taunt voice)
    public AudioClip damage75Clip;          // 75% gone                (damage voice)
    public AudioClip defeatClip;            // when he is defeated

    [Header("Talk spot: before the boss talks, Erik, Freya and Shadow walk here")]
    [Tooltip("Gap between the edge of the boss's sprite and Erik (Erik stays on his own side of the boss).")]
    public float talkGap = 1.5f;
    [Tooltip("Freya stands this far behind Erik, Shadow twice as far.")]
    public float companionSpacing = 1.6f;
    public float talkWalkSpeed = 4f;
    public float gatherTimeout = 4f;        // never wait longer than this for everyone to arrive

    [Header("Astrid's hints (optional)")]
    public FreyaCallout astrid;
    public string astridOnMeet = "";
    public string astridOnFight = "";

    [Header("When the boss is defeated")]
    [Tooltip("Crossbow Hunter: he gives Erik his crossbow -> Erik switches to the crossbow sprite sheet (PlayerWeapon).")]
    public bool giveErikCrossbow = false;
    public NPCDialogue defeatDialogue;      // what the boss says while he lies there (dialogue box + voice)
    public float fallTime = 1.2f;           // how long he takes to fall over before he starts talking
    [Range(0.2f, 1f)] public float zoomFactor = 0.5f;   // camera zoom on the fallen boss (0.5 = twice as close)
    public float zoomTime = 0.8f;
    public Vector2 zoomOffset = new Vector2(0f, 0.3f);  // look a little above the middle of the boss
    public GameObject cutscene;             // switched ON after the defeat line (leave empty for now)
    public float cutsceneDelay = 1.5f;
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
        boss.SetPassThrough(true);               // no collisions until he reaches his waiting position
        boss.onDamaged += OnBossDamaged;
        boss.onDied += OnBossDied;
        StartCoroutine(Run());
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

            if (!string.IsNullOrEmpty(astridOnMeet) && astrid != null) astrid.Say(astridOnMeet);
            yield return StartCoroutine(GatherForTalk());
            yield return StartCoroutine(Talk(introDialogue, introClip, 1f));
        }

        // ---- 2. he walks away, 3. his army comes
        float waitX = waitPoint != null ? waitPoint.position.x
                    : (fightCheckpoint != null ? fightCheckpoint.position.x + waitOffset : boss.transform.position.x + 15f);
        boss.WalkTo(waitX);
        StartCoroutine(CollideAtWaitPosition());
        CurrentStage = Stage.ArmyFight;
        yield return new WaitForSeconds(armyDelay);
        if (army != null) army.RespawnEnemy();

        // ---- 4. Erik reaches the fight checkpoint (army beaten)
        CurrentStage = Stage.WaitingForFight;
        while (!ErikAt(fightCheckpoint) || (requireArmyCleared && army != null && !army.Cleared))
            yield return null;

        while (boss.IsMoving) yield return null;                   // still walking to his spot? wait
        boss.LookAtPlayer();
        yield return StartCoroutine(GatherForTalk());
        yield return StartCoroutine(Talk(afterArmyDialogue, afterArmyClip, 0.5f));
        if (!string.IsNullOrEmpty(astridOnFight) && astrid != null) astrid.Say(astridOnFight);

        CurrentStage = Stage.Fight;
        boss.SetPassThrough(false);
        boss.StartFight();
    }

    // the boss collides with Erik, Astrid and the others again once he has arrived at his waiting position
    IEnumerator CollideAtWaitPosition()
    {
        yield return null;                                  // let the walk start
        while (boss != null && !boss.IsDead && boss.IsMoving) yield return null;
        if (boss != null) boss.SetPassThrough(false);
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
        // the Crossbow Hunter gives Erik his crossbow: Erik switches to the crossbow sprite sheet right away
        if (giveErikCrossbow)
        {
            var weapon = FindObjectOfType<PlayerWeapon>();
            if (weapon != null) weapon.UnlockCrossbow();
            else Debug.LogWarning(name + ": Give Erik Crossbow is ticked but Erik has no PlayerWeapon (run Dragon Hunt > Setup Level 5).");
        }
        // he falls over (Dying), then lies there and talks while his defeat line plays
        // the camera zooms in on the fallen boss
        // he falls over (Dying) while Erik, Freya and Shadow step back to their talk spots,
        // then he lies there and talks while his defeat dialogue runs (Lab 9 dialogue + voice)
        gathered = false;
        StartCoroutine(GatherForTalk());

        // killed in the air (e.g. during a jump)? he drops to the ground first, so the camera aims at where he lands
        float waited = 0f;
        var bossRb = boss.GetComponent<Rigidbody2D>();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        while (bossRb != null && Mathf.Abs(bossRb.velocity.y) > 0.05f && waited < 2f) { waited += Time.deltaTime; yield return null; }

        var cam = Camera.main;
        var follow = cam != null ? cam.GetComponent<CameraFollow>() : null;
        Vector3 camStartPos = cam != null ? cam.transform.position : Vector3.zero;
        float camStartSize = cam != null && cam.orthographic ? cam.orthographicSize : 0f;
        if (follow != null) follow.enabled = false;
        if (cam != null) StartCoroutine(MoveCamera(cam, FocusPoint(cam), camStartSize * zoomFactor, zoomTime));

        // he falls over (Dying), then lies there and talks while his defeat dialogue runs (dialogue + voice)
        yield return new WaitForSeconds(fallTime);
        if (defeatDialogue != null && defeatDialogue.StartDialogue())
        {
            boss.SetTalking(true);
            while (defeatDialogue.IsPlaying) yield return null;
            boss.SetTalking(false);
        }
        else if (defeatClip != null)                             // no dialogue set: only the voice line
        {
            ClipPlayer.PlayStoryVoice(defeatClip);
            boss.SetTalking(true);
            yield return new WaitForSeconds(Mathf.Max(0f, defeatClip.length - fallTime));
            boss.SetTalking(false);
        }

        // the camera goes back to how it was
        if (cam != null)
        {
            yield return StartCoroutine(MoveCamera(cam, camStartPos, camStartSize, zoomTime));
            if (follow != null) follow.enabled = true;
        }
        yield return new WaitForSeconds(cutsceneDelay);
        if (cutscene != null) cutscene.SetActive(true);
        else Debug.Log(name + ": boss defeated - the cutscene goes here (assign Cutscene or use On Boss Defeated).");
        onBossDefeated.Invoke();
    }

    // ------------------------------------------------------------------ talk spot
    bool gathered;

    /// Erik walks to a spot beside the boss (on his own side, never on top of him), Freya and Shadow
    /// line up behind Erik, and everyone turns to the boss. Erik stays still until the talk is over.
    IEnumerator GatherForTalk()
    {
        gathered = false;
        Vector3 bossPos = boss.transform.position;
        bool erikHere = player != null && player.gameObject.activeInHierarchy;
        float side = erikHere ? Mathf.Sign(player.position.x - bossPos.x) : -1f;
        if (side == 0f) side = -1f;

        float reach = BossHalfWidth() + talkGap;
        float erikX = bossPos.x + side * reach;
        if (!GroundAt(erikX, bossPos.y) && GroundAt(bossPos.x - side * reach, bossPos.y))
        {
            side = -side;                                     // the level ends on Erik's side: use the other side
            erikX = bossPos.x + side * reach;
        }
        else if (erikHere)
        {
            float now = (player.position.x - bossPos.x) * side;   // already a good distance away? stay there
            if (now >= reach && now <= reach + 4f) erikX = player.position.x;
        }

        var freya = FindObjectOfType<Freya_Controller>();
        var shadow = FindObjectOfType<Shadow>();
        if (shadow != null && shadow.team != Shadow.Team.Ally) shadow = null;
        if (freya != null && shadow != null)                  // the allies walk through each other to reach their spots
            foreach (var a in freya.GetComponentsInChildren<Collider2D>())
                foreach (var b in shadow.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(a, b);
        if (freya != null) freya.GoToTalkSpot(erikX + side * companionSpacing, boss.transform);
        if (shadow != null) shadow.GoToTalkSpot(erikX + side * companionSpacing * 2f, boss.transform);

        float t = 0f;
        if (erikHere)
        {
            var hp = player.GetComponent<PlayerHealth>();
            var prb = player.GetComponent<Rigidbody2D>();
            var psr = player.GetComponent<SpriteRenderer>();
            if (hp != null) hp.SetMovement(false);
            while (t < gatherTimeout && player.gameObject.activeInHierarchy)
            {
                float dx = erikX - player.position.x;
                if (Mathf.Abs(dx) < 0.15f) break;
                prb.velocity = new Vector2(Mathf.Sign(dx) * talkWalkSpeed, prb.velocity.y);
                if (psr != null) psr.flipX = dx < 0f;
                t += Time.deltaTime;
                yield return null;
            }
            prb.velocity = new Vector2(0f, prb.velocity.y);
            if (psr != null) psr.flipX = bossPos.x < player.position.x;   // look at the boss
            // land first, so the dialogue doesn't freeze him in the air
            while (t < gatherTimeout && Mathf.Abs(prb.velocity.y) > 0.05f) { t += Time.deltaTime; yield return null; }
        }

        // wait only for a companion who is still between Erik and the boss (or past the boss).
        // Anyone coming from behind Erik just keeps walking to their spot while the boss talks -
        // they never cross the boss, so the talk doesn't have to wait for them.
        float erikSide = (erikX - bossPos.x) * side;
        while (t < gatherTimeout && (InTheWay(freya != null ? freya.transform : null, freya != null && freya.AtTalkSpot, bossPos.x, side, erikSide) ||
                                     InTheWay(shadow != null ? shadow.transform : null, shadow != null && shadow.AtTalkSpot, bossPos.x, side, erikSide)))
        {
            t += Time.deltaTime;
            yield return null;
        }
        gathered = true;
    }

    // true while this companion is not at the spot yet and is not behind Erik (seen from the boss)
    static bool InTheWay(Transform who, bool atSpot, float bossX, float side, float erikSide)
    {
        if (who == null || atSpot) return false;
        return (who.position.x - bossX) * side < erikSide + 0.5f;
    }

    /// The boss talks: the dialogue box + voice, or only the voice clip. Then everyone is free again.
    IEnumerator Talk(NPCDialogue dialogue, AudioClip clip, float minWait)
    {
        if (dialogue != null && dialogue.StartDialogue())
        {
            // Erik is frozen while the boss talks; Enter / E skips to the next part of the voice
            while (dialogue.IsPlaying) yield return null;
        }
        else
        {
            ClipPlayer.PlayStoryVoice(clip);
            yield return new WaitForSeconds(clip != null ? Mathf.Max(minWait, clip.length) : minWait);
        }

        var freya = FindObjectOfType<Freya_Controller>();
        var shadow = FindObjectOfType<Shadow>();
        if (freya != null) freya.ReleaseTalkSpot();
        if (shadow != null) shadow.ReleaseTalkSpot();
        if (player != null)
        {
            var hp = player.GetComponent<PlayerHealth>();
            if (hp != null && !hp.IsDead) hp.SetMovement(true);
        }
    }

    float BossHalfWidth()
    {
        var s = boss.GetComponent<SpriteRenderer>();
        var c = boss.GetComponent<Collider2D>();
        float w = c != null ? c.bounds.extents.x : 0.5f;
        if (s != null) w = Mathf.Max(w, s.bounds.extents.x * 0.8f);   // the lying-down frame is wider
        return w;
    }

    static bool GroundAt(float x, float y)
    {
        return Physics2D.Raycast(new Vector2(x, y + 3f), Vector2.down, 10f, LayerMask.GetMask("Ground"));
    }

    // where the camera looks while the boss talks: the middle of the fallen boss
    Vector3 FocusPoint(Camera cam)
    {
        Vector3 p = boss.transform.position + (Vector3)zoomOffset;
        var c = boss.GetComponent<SpriteRenderer>();
        if (c != null) p.y = c.bounds.center.y + zoomOffset.y;
        return new Vector3(p.x, p.y, cam.transform.position.z);
    }

    // smooth camera move + zoom (orthographic size)
    IEnumerator MoveCamera(Camera cam, Vector3 toPos, float toSize, float time)
    {
        Vector3 fromPos = cam.transform.position;
        float fromSize = cam.orthographic ? cam.orthographicSize : 0f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / time);
            cam.transform.position = Vector3.Lerp(fromPos, toPos, k);
            if (cam.orthographic) cam.orthographicSize = Mathf.Lerp(fromSize, toSize, k);
            yield return null;
        }
        cam.transform.position = toPos;
        if (cam.orthographic) cam.orthographicSize = toSize;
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
