using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public TextMeshProUGUI textDisplay;
    private string[] dialoguesentences;
    private int index = 0;
    public float typingSpeed;
    public GameObject dialogueBox;
    public KeyCode nextSentenceKey;
    public Rigidbody2D playerRb;
    [Range(0, 1)] public float bubbleTailX = 0.18f;
    private AudioSource voiceSource;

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
        dialogueBox.SetActive(false);
    }

    // Stores the sentences to show
    public void SetSentences(string[] sentences)
    {
        this.dialoguesentences = sentences;
    }

    // Opens the box and types the sentence letter by letter
    public IEnumerator TypeDialogue()
    {
        dialogueBox.SetActive(true);
        IsTalking = true;
        FreezePlayers(true);
        foreach (char letter in dialoguesentences[index].ToCharArray()) 
        {
            textDisplay.text += letter;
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
            textDisplay.text = "";
            StopAllCoroutines();
            StartCoroutine(TypeDialogue());
        }
        else
        {
            textDisplay.text = "";
            dialogueBox.SetActive(false);
            IsTalking = false;
            if (voiceSource != null) Destroy(voiceSource.gameObject);
            this.dialoguesentences = null;
            index = 0;
            FreezePlayers(false);
        }
    }

    // Speech bubble above the speaker, with the text following the voice clip
    public IEnumerator Say(Transform speaker, string[] sentences, AudioClip voice, float[] startTimes, Vector2 bubbleOffset)
    {
        voiceSource = ClipPlayer.PlayStoryVoice(voice);
        SetSentences(sentences);
        textDisplay.text = "";
        StartCoroutine(TypeDialogue());

        float total = voice != null ? voice.length : 3f * sentences.Length;
        bool useStartTimes = startTimes != null && startTimes.Length == sentences.Length;
        float timer = 0f;
        int shown = 0;

        while (dialogueBox.activeSelf)
        {
            PlaceBubble(speaker.position + (Vector3)bubbleOffset);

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

    // Puts the bubble above the speaker's head and keeps it on screen
    void PlaceBubble(Vector3 aboveHead)
    {
        RectTransform box = dialogueBox.GetComponent<RectTransform>();
        Vector3 tip = Camera.main.WorldToScreenPoint(aboveHead);
        float width = box.rect.width * box.lossyScale.x;
        float height = box.rect.height * box.lossyScale.y;
        Vector3 pos = tip + new Vector3(width * (0.5f - bubbleTailX), height * 0.5f, 0f);

        pos.x = Mathf.Clamp(pos.x, width * 0.5f, Screen.width - width * 0.5f);
        pos.y = Mathf.Clamp(pos.y, height * 0.5f, Screen.height - height * 0.5f);
        box.position = pos;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(nextSentenceKey))
        {
            NextSentence();
        }
    }
}
