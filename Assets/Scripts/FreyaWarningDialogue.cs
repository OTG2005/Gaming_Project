using UnityEngine;
using TMPro;

/// Freya warns Erik (e.g. about the Shield Bearer). The line appears above Freya's head, like all her
/// other hints (FreyaSays / FreyaCallout). The old panel stays hidden.
public class FreyaWarningDialogue : MonoBehaviour
{
    public GameObject dialoguePanel;       // old panel - no longer shown
    public TMP_Text dialogueText;

    [TextArea(2, 4)]
    public string warningMessage =
        "WATCH OUT, ERIK! He blocks hits from the front. Get behind him!";

    public float displayDuration = 4f;

    void Awake()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    public void ShowWarning()
    {
        FreyaSays.Line(warningMessage, displayDuration);
    }
}
