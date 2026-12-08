using UnityEngine;

/// Helper used by the props and gates: makes Freya say a line.
/// It goes through the FreyaCallout in the scene (if there is one), otherwise straight to the
/// dialogue box at the bottom of the screen - so the line is shown in every level.
public static class FreyaSays
{
    public static void Line(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        var freya = Object.FindObjectOfType<FreyaCallout>();
        if (freya != null) freya.Say(line);
        else DialogueBox.Say("Freya", line, FreyaCallout.ReadTime(line));
    }
}
