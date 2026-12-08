using UnityEngine;

/// Helper used by the new props: makes Freya say a line through YOUR FreyaCallout script
/// (it finds the FreyaCallout in the scene and calls its Say(...) - no matter what her object is called).
public static class FreyaSays
{
    public static void Line(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        var type = System.Type.GetType("FreyaCallout, Assembly-CSharp");
        if (type == null) return;
        var freya = Object.FindObjectOfType(type) as Component;
        if (freya != null) freya.SendMessage("Say", line, SendMessageOptions.DontRequireReceiver);
    }
}
