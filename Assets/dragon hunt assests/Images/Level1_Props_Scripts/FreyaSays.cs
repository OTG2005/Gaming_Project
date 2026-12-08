using UnityEngine;

/// Helper used by the props, gates and warnings: makes Freya say a line.
/// The text appears above Freya's head (FreyaCallout). If her object has no FreyaCallout yet,
/// one is added to her; if there is no Freya in the level at all, the line goes to the dialogue box.
public static class FreyaSays
{
    public static void Line(string line) { Line(line, 0f); }

    public static void Line(string line, float seconds)
    {
        if (string.IsNullOrEmpty(line)) return;
        var freya = Find();
        if (freya != null) freya.Say(line, Mathf.Max(seconds, freya.showTime));
        else DialogueBox.Say("Freya", line, Mathf.Max(seconds, FreyaCallout.ReadTime(line)));
    }

    static FreyaCallout Find()
    {
        var callout = Object.FindObjectOfType<FreyaCallout>();
        if (callout != null) return callout;
        var controller = Object.FindObjectOfType<Freya_Controller>();
        GameObject freya = controller != null ? controller.gameObject : GameObject.Find("Freya");
        return freya != null ? freya.AddComponent<FreyaCallout>() : null;
    }
}
