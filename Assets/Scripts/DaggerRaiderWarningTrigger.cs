
using UnityEngine;

public class DaggerRaiderWarningTrigger : MonoBehaviour
{
    public FreyaWarningDialogue freyaDialogue;

    private bool alreadyTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (alreadyTriggered)
            return;

        PlayerHealth player =
            other.GetComponentInParent<PlayerHealth>();

        if (player == null)
            return;

        alreadyTriggered = true;

        if (freyaDialogue != null)
        {
            freyaDialogue.ShowWarning();
        }
        else
        {
            Debug.LogWarning("Freya dialogue is not assigned!");
        }
    }
}
