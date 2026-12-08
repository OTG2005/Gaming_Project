using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// Voiced conversations of the enemies (Trap Engineer, Dagger Raider, Beast Rider...).
/// The lines are shown in the dialogue box at the bottom of the screen (DialogueBox - the same box in
/// every level), typed letter by letter and following the voice clip. Enter / E skips to the next line.
/// The old speech bubble ("Dialogue Box" below) is kept hidden.
public class DialogueManager : MonoBehaviour
{
    public TextMeshProUGUI textDisplay;     // old bubble text - not used any more
    private string[] dialoguesentences;
    private int index = 0;
    public float typingSpeed;
    public GameObject dialogueBox;          // old bubble - kept hidden
    public KeyCode nextSentenceKey;         // extra skip key (Enter and E always work)
    public Rigidbody2D playerRb;
    [Range(0, 1)] public float bubbleTailX = 0.18f;
    private AudioSource voiceSource;
    private TextMeshProUGUI shownText;      // the text of the bottom box while talking
    private bool open;

    public static bool IsTalking { get; private set; }

    // True if this dialogue or the boss dialogue is on screen
    public static bool SomeoneIsTalking(Dialogue bossDialogue)
    {
        return IsTalking || (bossDialogue != null && bossDialogue.IsTalking);
    }

    // Resets the talking flag when the level closes
    void OnDisable() { IsTalking = false; }

    // Freezes (or unfreezes) Erik, Freya and Shadow
    public static void FreezePlayers(bool freeze)
    {
        foreach (GameObject p in GameObject.FindGameObjectsWithTag("Player"))
        {
            Rigidbody2D body = p.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                if (freeze)
                {
                    body.velocity = Vector2.zero;
                    body.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
                }
                else body.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
            PlayerHealth hp = p.GetComponent<PlayerHealth>();
            if (hp != null && !hp.IsDead) hp.SetMovement(!freeze);
        }
    }
    // Start is called before the first frame update
    void Start()
    {
        if (dialogueBox != null) dialogueBox.SetActive(false);
    }

    // Stores the sentences to show
    public void SetSentences(string[] sentences)
    {
        this.dialoguesentences = sentences;
    }

    // Opens the box and types the sentence letter by letter
    public IEnumerator TypeDialogue()
    {
        if (!open) { shownText = DialogueBox.Get().Open(); open = true; }
        shownText.text = "";
        IsTalking = true;
        FreezePlayers(true);
        foreach (char letter in dialoguesentences[index].ToCharArray()) 
        {
            shownText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }
    }

    // Shows the next sentence, or closes the box after the last one
    public void NextSentence()
    {
        if (dialoguesentences == null) return;
        if (index < dialoguesentences.Length - 1)
        {
            index++;
            StopAllCoroutines();
            StartCoroutine(TypeDialogue());
        }
        else
        {
            StopAllCoroutines();
            if (open) { DialogueBox.Get().Close(); open = false; }
            IsTalking = false;
            if (voiceSource != null) Destroy(voiceSource.gameObject);
            this.dialoguesentences = null;
            index = 0;
            FreezePlayers(false);
        }
    }

    // A voiced conversation in the bottom box, with the text following the voice clip
    public IEnumerator Say(Transform speaker, string[] sentences, AudioClip voice, float[] startTimes, Vector2 bubbleOffset)
    {
        voiceSource = ClipPlayer.PlayStoryVoice(voice);
        SetSentences(sentences);
        index = 0;
        StartCoroutine(TypeDialogue());

        float total = voice != null ? voice.length : 3f * sentences.Length;
        bool useStartTimes = startTimes != null && startTimes.Length == sentences.Length;
        float timer = 0f;
        int shown = 0;

        while (IsTalking && dialoguesentences != null)
        {
            if (index != shown)
            {
                shown = index;
                timer = StartTime(shown, sentences.Length, total, startTimes, useStartTimes);
                if (voiceSource != null) voiceSource.time = Mathf.Min(timer, voice.length - 0.05f);
            }

            if (timer >= StartTime(shown + 1, sentences.Length, total, startTimes, useStartTimes))
            {
                NextSentence();
                shown = index;
            }

            timer += Time.deltaTime;
            yield return null;
        }
    }

    // Second of the voice clip where sentence i starts
    float StartTime(int i, int count, float total, float[] startTimes, bool useStartTimes)
    {
        if (i >= count) return total;
        if (useStartTimes) return startTimes[i];
        return total * i / count;
    }

    // Update is called once per frame
    void Update()
    {
        if (!IsTalking || PauseMenu.IsPaused) return;
        if (DialogueBox.SkipPressed() || (nextSentenceKey != KeyCode.None && Input.GetKeyDown(nextSentenceKey)))
        {
            NextSentence();
        }
    }
}
