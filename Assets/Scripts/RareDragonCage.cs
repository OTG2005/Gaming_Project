using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Level 5: the cage holding the rare dragon (rare_dragon_in_cage_spritesheet, 8 pictures).
/// Every AXE hit shows the next picture: picture 1 (intact) -> ... -> picture 8 (empty, broken cage).
/// The 7th hit reaches the last picture and frees the dragon. Crossbow bolts don't break it.
/// When Erik comes close, Freya tells him to use his axe (and to switch to it if he holds the crossbow).
///
/// Put it on the cage object, with a BoxCollider2D (Is Trigger ON) around the cage, and drag
/// the 8 sprites of the sheet into Frames in order (Dragon Hunt > Build Rare Dragon Animations does it).
/// </summary>
public class RareDragonCage : MonoBehaviour
{
    [Header("Pictures (in order: intact ... empty broken cage)")]
    public Sprite[] frames = new Sprite[0];

    [Header("Freya")]
    public FreyaCallout freya;                 // found automatically if empty
    public float hintRange = 7f;               // Freya speaks when Erik is this close
    public float hintShowTime = 3.5f;
    public string hintLine = "The rare dragon! Use your axe, Erik - break the cage and free it!";
    public string switchLine = "Press 1 to switch to your axe - only the axe can break that cage!";
    public string freedLine = "You freed it! Fly, little one!";
    public string freedVoice = "freya_dragon_freed";

    [Header("Sounds")]
    public string hitSound = "axe_hit";
    public string breakSound = "dummy_hit_wood";

    [Header("Feel")]
    public float shakeTime = 0.2f;
    public float shakeAmount = 0.06f;

    [Header("When the dragon is free")]
    [Tooltip("The rare dragon (switched off at the start). It appears where the cage stood and plays its idle animation.")]
    public GameObject freedDragon;
    [Tooltip("Seconds the freed dragon stays on screen before the outro cutscene starts.")]
    public float outroDelay = 5f;
    [Tooltip("Video in a Resources folder. Empty = no cutscene.")]
    public string outroVideo = "Outro_Cutscene";
    [Tooltip("Scene loaded when the cutscene ends (or is skipped).")]
    public string sceneAfterOutro = "Ending_Menu";
    public UnityEvent onFreed = new UnityEvent();

    public int Hits { get; private set; }
    public bool IsFreed { get; private set; }
    public int HitsToFree { get { return Mathf.Max(1, frames.Length - 1); } }

    SpriteRenderer sr;
    PlayerHealth erik;
    PlayerWeapon weapon;
    Vector3 startPos;
    float shake, nextSwitchHint;
    bool hinted;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        startPos = transform.position;
        if (frames.Length > 0) sr.sprite = frames[0];
        if (freedDragon != null) freedDragon.SetActive(false);
        if (freya == null) freya = FindObjectOfType<FreyaCallout>();
        erik = FindObjectOfType<PlayerHealth>();
        if (erik != null) weapon = erik.GetComponent<PlayerWeapon>();
    }

    void Update()
    {
        if (shake > 0f)
        {
            shake -= Time.deltaTime;
            transform.position = shake > 0f ? startPos + Vector3.right * Mathf.Sin(Time.time * 70f) * shakeAmount : startPos;
        }
        if (IsFreed || erik == null || !erik.gameObject.activeInHierarchy) return;

        bool near = Mathf.Abs(erik.transform.position.x - transform.position.x) <= hintRange;
        bool crossbow = weapon != null && weapon.CrossbowEquipped;
        if (near && !hinted)
        {
            hinted = true;
            Say(crossbow ? hintLine + " " + switchLine : hintLine);
            nextSwitchHint = Time.time + hintShowTime;
        }
        // shooting at the cage does nothing - remind him to switch to the axe
        if (near && crossbow && Input.GetKeyDown(KeyCode.X) && Time.time >= nextSwitchHint)
        {
            Say(switchLine);
            nextSwitchHint = Time.time + hintShowTime;
        }
    }

    /// Called by Erik's axe (PlayerAttack) when the swing reaches the cage.
    public void OnAxeHit()
    {
        if (IsFreed || frames.Length == 0) return;
        Hits++;
        sr.sprite = frames[Mathf.Min(Hits, frames.Length - 1)];   // the next picture
        shake = shakeTime;
        SoundManager.Play(hitSound);
        if (Hits >= HitsToFree) Free();
    }

    void Free()
    {
        IsFreed = true;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        SoundManager.Play(breakSound);
        if (!string.IsNullOrEmpty(freedVoice)) SoundManager.Play(freedVoice);
        Say(freedLine);
        ShowDragon();
        onFreed.Invoke();
        if (!string.IsNullOrEmpty(outroVideo)) StartCoroutine(OutroAfterDelay());
    }

    // the rare dragon stands where the cage was (feet on the ground), idle, facing Erik
    void ShowDragon()
    {
        if (freedDragon == null) return;
        freedDragon.transform.position = new Vector3(transform.position.x, transform.position.y, freedDragon.transform.position.z);
        freedDragon.SetActive(true);
        var dsr = freedDragon.GetComponent<SpriteRenderer>();
        var ground = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 2f, Vector2.down, 12f, LayerMask.GetMask("Ground"));
        if (dsr != null && ground.collider != null)
            freedDragon.transform.position += Vector3.up * (ground.point.y - dsr.bounds.min.y);
        if (dsr != null && erik != null) dsr.flipX = erik.transform.position.x < freedDragon.transform.position.x;
    }

    System.Collections.IEnumerator OutroAfterDelay()
    {
        yield return new WaitForSeconds(outroDelay);
        VideoCutscene.Play(outroVideo, sceneAfterOutro);
    }

    void Say(string line)
    {
        if (freya == null || string.IsNullOrEmpty(line)) return;
        freya.Say(line, hintShowTime);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.8f, 1f);
        Gizmos.DrawWireCube(transform.position, new Vector3(hintRange * 2f, 4f, 0f));
    }
}
