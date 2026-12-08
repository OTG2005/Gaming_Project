using System.Collections;
using UnityEngine;
using TMPro; //need to use this namespace to be able to utilise the TextMesh Pro data types and functions

/// <summary>
/// Dialogue Manager (put it on an empty object called "DialogueManager").
///
/// A dialogue box (Panel) at the bottom of the screen with a TextMeshPro text (no Next button), the
/// sentences are typed letter by letter with a Coroutine, and the player is frozen while talking.
///
/// Added for the boss intros:
///  - the voice is ONE audio clip. Every sentence has a start time inside that clip ("Start Times"),
///  - pressing the Next key (Enter / E) skips the rest of the current sentence:
///    the text goes to the next sentence and the audio SEEKS to where that sentence begins,
///  - when the voice reaches the start of the next sentence, the text follows by itself.
/// </summary>
public class Dialogue : MonoBehaviour
{
    public TextMeshProUGUI textDisplay; //a special variable that holds the TextMeshPro - Text for manipulation
    private string[] dialogueSentences; //an array that stores all the sentences to be displayed
    private int index = 0; //a variable that signifies which sentence is being printed or to be printed
    public float typingSpeed = 0.02f; //a variable to control the speed of the typewriter effect
    public GameObject continueButton; //a variable that holds the continue button
    public GameObject dialogueBox; //a variable that holds the panel (dialogue box)
    public Rigidbody2D playerRB; //a variable that holds the player's/character's Rigidbody2D component

    [Header("Voice (one clip, a start time per sentence)")]
    public KeyCode nextKey = KeyCode.Return;   // skips to the next sentence (and seeks the voice)
    public KeyCode nextKey2 = KeyCode.E;
    public bool autoAdvance = true;            // go on by itself when the voice reaches the next sentence
    public float pauseAfterVoice = 0.35f;      // wait after the last sentence before the box closes
    public float readTimeWithoutVoice = 2.5f;  // sentences stay this long when there is no voice clip

    private AudioClip voiceClip;               // the whole recording
    private float[] startTimes;                // startTimes[i] = second of the clip where sentence i begins
    private AudioSource voice;
    private Coroutine typing;
    private float sentenceStart;               // Time.time when the current sentence began (no voice)
    private PlayerHealth playerHealth;
    private RigidbodyConstraints2D savedConstraints;

    /// true while a conversation is on screen
    public bool IsTalking { get; private set; }

    /// called once when the last sentence has been closed
    public System.Action onDialogueFinished;

    // Adds the AudioSource that plays the voice
    void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
    }

    // Hides the box and finds Erik
    void Start()
    {
        //Both the dialogue box and the continue button should be disabled when the level begins
        //and no convo has been triggered yet
        dialogueBox.SetActive(false);
        // no Next button: Enter / E skips (same in every level), so the old button stays hidden
        if (continueButton != null) { continueButton.SetActive(false); continueButton = null; }
        if (playerRB == null)
        {
            var p = FindObjectOfType<PlayerHealth>();
            if (p != null) playerRB = p.GetComponent<Rigidbody2D>();
        }
        if (playerRB != null) playerHealth = playerRB.GetComponent<PlayerHealth>();
    }

    public void SetSentences(string[] sentences) //sets the sentences array to the passed on array
    {
        this.dialogueSentences = sentences;
        this.voiceClip = null;
        this.startTimes = null;
    }

    /// Same as SetSentences, plus the recording and the second where each sentence starts in it.
    public void SetSentences(string[] sentences, AudioClip clip, float[] sentenceStartTimes)
    {
        this.dialogueSentences = sentences;
        this.voiceClip = clip;
        this.startTimes = sentenceStartTimes;
    }

    /// Starts the conversation that was given with SetSentences().
    public void StartDialogue()
    {
        if (IsTalking || dialogueSentences == null || dialogueSentences.Length == 0) return;
        index = 0;
        IsTalking = true;
        textDisplay.text = "";
        if (playerRB != null)
        {
            savedConstraints = playerRB.constraints;
            playerRB.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY; //freezing the player in place
        }
        if (playerHealth != null) playerHealth.SetMovement(false);
        DialogueManager.FreezePlayers(true);
        sentenceStart = Time.time;
        SeekVoice(0); //the recording starts with the first sentence
        typing = StartCoroutine(TypeDialogue());
    }

    //IEnumerator is a special type of function where with the help of the StartCoroutine() function, the
    //IEnumerator can be paused and resumed for a specified amount of time without pausing the game itself.
    //The purpose of this function is to display the dialogue with a typewriter effect
    public IEnumerator TypeDialogue()
    {
        dialogueBox.SetActive(true); //enables the dialogue box
        if (playerRB != null) playerRB.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY; //freezing the player in place

        foreach (char letter in dialogueSentences[index].ToCharArray()) //converting the sentence to an array of char to loop through each char
        {
            textDisplay.text += letter; //adding each char to the displayed text

            yield return new WaitForSeconds(typingSpeed); //this special type of return is used with the IEnumerator and StartCoroutine() function
            //to pause the execution of this function (TypeDialogue) for the specified (typingSpeed) amount of seconds, then after this amount
            //of seconds has passed this function (TypeDialogue) continues its execution

            if (textDisplay.text == dialogueSentences[index]) //checks if the whole sentence has been printed to enable the continue button
            {
                if (continueButton != null) continueButton.SetActive(true);
            }
        }
        typing = null;
    }

    public void NextSentence() { GoToNext(true); } //this function, if able, is used to increment the index which in turn moves the dialogue to the next sentence

    // seek = true: the player skipped, so the voice jumps to the start of the next sentence.
    // seek = false: the voice got there by itself, so it just keeps playing.
    void GoToNext(bool seek)
    {
        if (!IsTalking) return;
        if (continueButton != null) continueButton.SetActive(false); //disables the continue button to avoid bugs
        if (typing != null) { StopCoroutine(typing); typing = null; }

        if (index < dialogueSentences.Length - 1)  //if there are more sentences then
        {
            index++; //move to the next sentence
            textDisplay.text = ""; //clear the displayed text
            sentenceStart = Time.time;
            if (seek) SeekVoice(index);
            typing = StartCoroutine(TypeDialogue()); //start the coroutine again to display the new sentence
        }
        else
        {
            //this section gets executed when all sentences have been displayed
            voice.Stop(); //cuts whatever is left of the recording
            voice.clip = null; //forget it, so the next conversation starts clean
            textDisplay.text = ""; //clear the displayed text
            dialogueBox.SetActive(false); //disable the dialogue box
            this.dialogueSentences = null; //clear the sentences array
            this.voiceClip = null;
            this.startTimes = null;
            index = 0; //reset the index
            DialogueManager.FreezePlayers(false);
            if (playerRB != null) playerRB.constraints = savedConstraints; //unfreeze the player (rotation stays frozen as it was before)
            if (playerHealth != null && !playerHealth.IsDead) playerHealth.SetMovement(true);
            IsTalking = false;
            onDialogueFinished?.Invoke();
        }
    }

    // Next key skips a sentence; the text follows the voice by itself
    void Update()
    {
        if (!IsTalking || PauseMenu.IsPaused) return;

        // the "Next" key skips the rest of this sentence of the voice
        if (Input.GetKeyDown(nextKey) || Input.GetKeyDown(nextKey2)) { NextSentence(); return; }

        if (!autoAdvance) return;
        bool last = index >= dialogueSentences.Length - 1;

        if (HasVoice)
        {
            if (!last)
            {
                // the recording has reached the start of the next sentence -> the text follows
                if (voice.isPlaying && voice.time >= startTimes[index + 1]) GoToNext(false);
            }
            else if (typing == null && !voice.isPlaying && Time.time - sentenceStart > 0.2f)
            {
                StartCoroutine(CloseAfterPause()); //the recording has ended
            }
        }
        else if (typing == null && Time.time - sentenceStart >= Mathf.Max(readTimeWithoutVoice, dialogueSentences[index].Length * typingSpeed))
        {
            GoToNext(false); //no voice: every sentence stays a few seconds, then the next one
        }
    }

    bool closing;
    // Waits a moment after the voice ends, then closes the box
    IEnumerator CloseAfterPause()
    {
        if (closing) yield break;
        closing = true;
        yield return new WaitForSeconds(pauseAfterVoice);
        closing = false;
        if (IsTalking && index >= dialogueSentences.Length - 1) GoToNext(false);
    }

    bool HasVoice { get { return voiceClip != null && startTimes != null && startTimes.Length >= dialogueSentences.Length; } }

    // plays the recording from the start of sentence i (starts it if it is not playing)
    void SeekVoice(int i)
    {
        if (!HasVoice) return;
        float t = Mathf.Clamp(startTimes[i], 0f, Mathf.Max(0f, voiceClip.length - 0.05f));
        if (voice.clip != voiceClip)
        {
            // a new recording: the AudioSource still remembers the last seek of the previous one
            // (e.g. 18.75 s of the 23 s intro). Play() would try to start the new, shorter clip there
            // -> "An invalid seek position was passed to this function". Start it from 0 instead.
            voice.Stop();
            voice.clip = voiceClip;
            voice.timeSamples = 0;
        }
        voice.volume = SoundManager.I != null ? SoundManager.I.sfxVolume : 1f;
        voice.time = t; //seeks to that moment of the recording (before Play, so it starts right there)
        if (!voice.isPlaying) voice.Play();
    }
}
