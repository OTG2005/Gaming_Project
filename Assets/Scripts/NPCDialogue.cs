using UnityEngine;

/// <summary>
/// Lab 9, Exercise #26 - the dialogue of one character (put it on the Crossbow Hunter / the Warlord).
///
/// It holds the sentences, the intro recording (ONE audio clip) and the second of the recording where
/// every sentence begins ("Start Times"). The BossScenario starts it when Erik meets the boss
/// (StartDialogue), or - like the lab - it starts when the player walks into its trigger
/// (tick "Trigger On Enter"). It plays only once.
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    public Dialogue dialogueManager;            // the "DialogueManager" object of the level

    [TextArea] public string[] dialogue;        // the sentences, in the order they are said
    public AudioClip voice;                     // the whole intro recording
    [Tooltip("Second of the recording where each sentence starts (same count as the sentences)")]
    public float[] startTimes;

    [Header("Lab 9 trigger (optional)")]
    public bool triggerOnEnter = false;         // start when the player walks into this object's trigger

    public bool HasPlayed { get; private set; }
    public bool IsPlaying { get; private set; }

    /// Starts the conversation (only once). Returns true if it started.
    public bool StartDialogue()
    {
        if (HasPlayed || dialogueManager == null || dialogue == null || dialogue.Length == 0) return false;
        HasPlayed = true;
        IsPlaying = true;
        dialogueManager.onDialogueFinished += Finished;
        dialogueManager.SetSentences(dialogue, voice, startTimes);
        dialogueManager.StartDialogue();
        return true;
    }

    void Finished()
    {
        IsPlaying = false;
        dialogueManager.onDialogueFinished -= Finished;
    }

    //Lab 9 - the conversation starts when the player enters the trigger, then the trigger is removed
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggerOnEnter || !other.CompareTag("Player")) return;
        if (StartDialogue()) Destroy(GetComponent<BoxCollider2D>(), 5f);
    }
}
