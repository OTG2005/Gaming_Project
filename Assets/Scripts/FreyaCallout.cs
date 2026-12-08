using UnityEngine;
using TMPro;

/// <summary>Freya says a short line. Put on Freya.
/// The line is shown in the dialogue box at the bottom of the screen (DialogueBox, same in every level),
/// for a few seconds or until Enter / E. The old speech bubble above her ("Bubble") is kept hidden.</summary>
public class FreyaCallout : MonoBehaviour
{
    public string speakerName = "Freya";
    public GameObject bubble;              // old speech bubble - no longer shown
    public TMP_Text text;
    public float showTime = 2.5f;
    public AudioSource voice;              // optional recorded line

    void Start() { if (bubble != null) bubble.SetActive(false); }

    public void Say(string line) { Say(line, showTime); }

    /// Same, but the line stays for the given number of seconds (for longer lines).
    public void Say(string line, float seconds)
    {
        if (string.IsNullOrEmpty(line)) return;
        DialogueBox.Say(speakerName, line, Mathf.Max(seconds, ReadTime(line)));
        if (voice != null) voice.Play();
    }

    /// Long enough to read the line (about 14 letters a second).
    public static float ReadTime(string line) => 1.2f + line.Length / 14f;
}
