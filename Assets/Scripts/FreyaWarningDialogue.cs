
using System.Collections;
using UnityEngine;
using TMPro;

public class FreyaWarningDialogue : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;

    [TextArea(2, 4)]
    public string warningMessage =
        "WATCH OUT, ERIK! He's blocking from the front. Try to get behind him!";

    public float displayDuration = 4f;

    private Coroutine dialogueCoroutine;

    void Awake()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    public void ShowWarning()
    {
        if (dialoguePanel == null || dialogueText == null)
        {
            Debug.LogError("Freya dialogue references are missing!");
            return;
        }

        dialogueText.text = warningMessage;
        dialoguePanel.SetActive(true);

        if (dialogueCoroutine != null)
            StopCoroutine(dialogueCoroutine);

        dialogueCoroutine = StartCoroutine(HideDialogue());
    }

    IEnumerator HideDialogue()
    {
        yield return new WaitForSeconds(displayDuration);

        dialoguePanel.SetActive(false);
        dialogueCoroutine = null;
    }
}
