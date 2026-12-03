using System.Collections;
using UnityEngine;
using TMPro; //need to use this namespace to be able to utilise the TextMesh Pro data types and functions

/// <summary>
/// Lab 9, Exercise #25 - Dialogue Manager (put it on an empty object called "DialogueManager").
///
/// Same as the lab: a dialogue box (Panel) with a TextMeshPro text and a "Next" button, the
/// sentences are typed letter by letter with a Coroutine, and the player is frozen while talking.
///
/// Added for the boss intros:
///  - every sentence can have its own voice clip (the intro recording cut into parts),
///  - pressing the Next button OR the Next key (Enter / E) skips the rest of the current part
///    and goes straight to the next sentence,
///  - when a part has finished playing, the next sentence starts by itself (Auto Advance).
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

    [Header("Voice (one clip per sentence)")]
    public KeyCode nextKey = KeyCode.Return;   // skips to the next sentence (and the next part of the voice)
    public KeyCode nextKey2 = KeyCode.E;
    public bool autoAdvance = true;            // go on by itself when the voice part has finished
    public float pauseAfterVoice = 0.35f;
    public float readTimeWithoutVoice = 2.5f;  // sentences without a voice clip stay this long (auto advance)

    private AudioClip[] voiceParts;            // voiceParts[i] is said with dialogueSentences[i]
    private AudioSource voice;
    private Coroutine typing;
    private float sentenceStart, sentenceLength;
    private PlayerHealth playerHealth;

    /// true while a conversation is on screen
    public bool IsTalking { get; private set; }

    /// called once when the last sentence has been closed
    public System.Action onDialogueFinished;

    void Awake()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
    }

    void Start()
    {
        //Both the dialogue box and the continue button should be disabled when the level begins
        //and no convo has been triggered yet
        dialogueBox.SetActive(false);
        if (continueButton != null) continueButton.SetActive(false);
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
        this.voiceParts = null;
    }

    /// Same as SetSentences, plus the voice part for every sentence.
    public void SetSentences(string[] sentences, AudioClip[] voice)
    {
        this.dialogueSentences = sentences;
        this.voiceParts = voice;
    }

    /// Starts the conversation that was given with SetSentences().
    public void StartDialogue()
    {
        if (dialogueSentences == null || dialogueSentences.Length == 0) return;
        index = 0;
        IsTalking = true;
        textDisplay.text = "";
        playerRB.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY; //freezing the player in place
        if (playerHealth != null) playerHealth.SetMovement(false);
        typing = StartCoroutine(TypeDialogue());
    }

    //IEnumerator is a special type of function where with the help of the StartCoroutine() function, the
    //IEnumerator can be paused and resumed for a specified amount of time without pausing the game itself.
    //The purpose of this function is to display the dialogue with a typewriter effect
    public IEnumerator TypeDialogue()
    {
        dialogueBox.SetActive(true); //enables the dialogue box
        playerRB.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY; //freezing the player in place
        PlayVoicePart();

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

    public void NextSentence() //this function, if able, is used to increment the index which in turn moves the dialogue to the next sentence
    {
        if (!IsTalking) return;
        if (continueButton != null) continueButton.SetActive(false); //disables the continue button to avoid bugs
        if (typing != null) { StopCoroutine(typing); typing = null; }
        voice.Stop(); //cuts the rest of this part of the voice

        if (index < dialogueSentences.Length - 1)  //if there are more sentences then
        {
            index++; //move to the next sentence
            textDisplay.text = ""; //clear the displayed text
            typing = StartCoroutine(TypeDialogue()); //start the coroutine again to display the new sentence
        }
        else
        {
            //this section gets executed when all sentences have been displayed
            textDisplay.text = ""; //clear the displayed text
            dialogueBox.SetActive(false); //disable the dialogue box
            this.dialogueSentences = null; //clear the sentences array
            this.voiceParts = null;
            index = 0; //reset the index
            playerRB.constraints = RigidbodyConstraints2D.None; //unfreeze the player
            playerRB.constraints = RigidbodyConstraints2D.FreezeRotation; //freeze the player's rotation as it was before
            if (playerHealth != null && !playerHealth.IsDead) playerHealth.SetMovement(true);
            IsTalking = false;
            onDialogueFinished?.Invoke();
        }
    }

    void Update()
    {
        if (!IsTalking || PauseMenu.IsPaused) return;

        // the "Next" key skips the rest of this part of the voice
        if (Input.GetKeyDown(nextKey) || Input.GetKeyDown(nextKey2)) { NextSentence(); return; }

        // the voice part has finished (and the sentence is fully typed) -> next sentence by itself
        if (autoAdvance && typing == null && Time.time - sentenceStart >= sentenceLength + pauseAfterVoice)
            NextSentence();
    }

    void PlayVoicePart()
    {
        sentenceStart = Time.time;
        AudioClip part = (voiceParts != null && index < voiceParts.Length) ? voiceParts[index] : null;
        if (part != null)
        {
            voice.clip = part;
            voice.volume = SoundManager.I != null ? SoundManager.I.sfxVolume : 1f;
            voice.Play();
            sentenceLength = part.length;
        }
        else
        {
            sentenceLength = Mathf.Max(readTimeWithoutVoice, dialogueSentences[index].Length * typingSpeed);
        }
    }
}
