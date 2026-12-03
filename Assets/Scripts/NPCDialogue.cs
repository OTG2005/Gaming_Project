using UnityEngine;

/// <summary>
/// Lab 9, Exercise #26 - the character's dialogue (here: the Crossbow Hunter's and the Warlord's intro).
///
/// Holds the sentences (and the voice part said with each sentence) and gives them to the
/// Dialogue Manager. The conversation is played ONLY ONCE.
///
/// Two ways to start it:
///  - the BossScenario calls StartDialogue() when Erik meets the boss (Trigger On Enter OFF), or
///  - like in the lab: a trigger Collider2D on this object + "Trigger On Enter" ON -> starts when
///    the player walks into it.
/// </summary>
public class NPCDialogue : MonoBehaviour
{
    public Dialogue dialogueManager; //a variable that stores the Dialogue script that is attached to the Dialogue Manager gameObject
    //This can be used as a more elegant alternative to FindObjectOfType<Dialogue>()

    [TextArea(1, 3)]
    public string[] dialogue;               // "Name: sentence" - one entry per part of the voice
    public AudioClip[] voiceParts;          // voiceParts[i] is played with dialogue[i]
    public bool triggerOnEnter = false;     // lab version: start when the player enters the trigger

    public bool HasPlayed { get; private set; }
    public bool IsPlaying { get { return dialogueManager != null && dialogueManager.IsTalking && playing; } }
    bool playing;

    void Start()
    {
        if (dialogueManager == null) dialogueManager = FindObjectOfType<Dialogue>();
    }

    /// Starts the conversation (only the first time). Returns false if it can't / already played.
    public bool StartDialogue()
    {
        if (HasPlayed || dialogueManager == null || dialogue == null || dialogue.Length == 0) return false;
        HasPlayed = true;
        playing = true;
        dialogueManager.SetSentences(dialogue, voiceParts); //set the sentences array in the Dialogue script to above array
        dialogueManager.onDialogueFinished = () => playing = false;
        dialogueManager.StartDialogue(); //starts the TypeDialogue() coroutine, which types the dialogue
        return true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggerOnEnter) return;
        if (other.tag == "Player" || other.GetComponentInParent<PlayerHealth>() != null) //if the player is the one that triggers the collider, then
        {
            if (StartDialogue())
            {
                var box = GetComponent<BoxCollider2D>();
                if (box != null && box.isTrigger) Destroy(box, 5f); //destroys the NPC's triggered box collider so
                                                                    //the player doesn't accidentally re-trigger the conversation
            }
        }
    }
}
