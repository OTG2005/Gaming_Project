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
    // Start is called before the first frame update
    void Start()
    {
        dialogueBox.SetActive(false);
    }

    public void SetSentences(string[] sentences)
    {
        this.dialoguesentences = sentences;
    }

    public IEnumerator TypeDialogue()
    {
        dialogueBox.SetActive(true);
        playerRb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY ;
        foreach (char letter in dialoguesentences[index].ToCharArray()) 
        {
            textDisplay.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }
    }

    public void NextSentence()
    {
        Debug.Log("NextSentence called");
        if (index < dialoguesentences.Length - 1)
        {
            index++;
            textDisplay.text = "";
            StartCoroutine(TypeDialogue());
        }
        else
        {
            textDisplay.text = "";
            dialogueBox.SetActive(false);
            this.dialoguesentences = null;
            index = 0;
            playerRb.constraints = RigidbodyConstraints2D.None;
            playerRb.constraints = RigidbodyConstraints2D.FreezeRotation;
        }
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
