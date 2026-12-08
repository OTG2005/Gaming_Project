using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// The ONE dialogue box every level uses: a dark box at the bottom of the screen (same look as the
/// Level 5 boss dialogue), the line in white, and "Enter / E - skip" in the corner. No Next button.
///
/// It is made by code the first time something talks, so there is nothing to set up in the scenes.
///  - DialogueBox.Say("Freya", "Watch the charge!", 2f)  -> a short line that closes by itself
///    (or straight away with Enter / E). It never freezes anyone.
///  - Open / SetText / Close are used by DialogueManager for the longer, voiced conversations.
/// Short lines are skipped while a conversation is on screen, so they never cover it.
/// </summary>
public class DialogueBox : MonoBehaviour
{
    public const KeyCode SkipKey = KeyCode.Return;
    public const KeyCode SkipKey2 = KeyCode.E;

    static DialogueBox instance;

    GameObject box;
    TextMeshProUGUI text;
    float timer;            // > 0 while a short line is showing
    bool conversation;      // true while DialogueManager is using the box

    /// The box of this level (made the first time it is needed).
    public static DialogueBox Get()
    {
        if (instance == null) instance = Build();
        return instance;
    }

    /// true while the box shows anything
    public static bool IsShowing => instance != null && instance.box.activeSelf;

    /// true if the skip key was pressed this frame
    public static bool SkipPressed() => Input.GetKeyDown(SkipKey) || Input.GetKeyDown(SkipKey2);

    /// A short line that closes by itself after "seconds" (or with Enter / E).
    public static void Say(string speaker, string line, float seconds)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (ConversationRunning()) return;                 // never cover a conversation
        var b = Get();
        b.conversation = false;
        b.text.text = string.IsNullOrEmpty(speaker) ? line : "<b>" + speaker + ":</b> " + line;
        b.box.SetActive(true);
        b.timer = Mathf.Max(0.5f, seconds);
    }

    /// For DialogueManager: opens the box for a conversation and returns the text to type into.
    public TextMeshProUGUI Open()
    {
        conversation = true;
        timer = 0f;
        text.text = "";
        box.SetActive(true);
        return text;
    }

    public void Close()
    {
        conversation = false;
        timer = 0f;
        text.text = "";
        box.SetActive(false);
    }

    static bool ConversationRunning()
    {
        if (DialogueManager.IsTalking) return true;
        if (instance != null && instance.conversation) return true;
        foreach (var d in FindObjectsOfType<Dialogue>()) if (d.IsTalking) return true;
        return false;
    }

    void Update()
    {
        if (conversation || timer <= 0f) return;
        if (PauseMenu.IsPaused) return;
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f || SkipPressed() || ConversationRunning()) Close();
    }

    void OnDestroy() { if (instance == this) instance = null; }

    // ------------------------------------------------------------------ building the box (Level 5 look)
    static DialogueBox Build()
    {
        var canvasGO = new GameObject("DialogueBoxCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;                         // above the HUD, below fades / cutscenes
        canvasGO.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        var db = canvasGO.AddComponent<DialogueBox>();

        // the dark box, bottom centre, 900 x 170
        var box = new GameObject("DialoguePanel", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(canvasGO.transform, false);
        var img = box.GetComponent<Image>();
        img.color = new Color(0.15686275f, 0.15686275f, 0.15686275f, 0.9607843f);
        img.sprite = BuiltinBackground();
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        var rt = (RectTransform)box.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 30f);
        rt.sizeDelta = new Vector2(900f, 170f);

        // the line
        db.text = MakeText(box.transform, "DialogueSentences", 30, new Color(1f, 1f, 1f, 1f), TextAlignmentOptions.TopLeft);
        var trt = db.text.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.anchoredPosition = new Vector2(0f, 21f); trt.sizeDelta = new Vector2(-48f, -70f);

        // the skip hint
        var hint = MakeText(box.transform, "Skip Hint", 16, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.BottomLeft);
        hint.text = "Enter / E - skip";
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = Vector2.zero; hrt.pivot = Vector2.zero;
        hrt.anchoredPosition = new Vector2(24f, 12f); hrt.sizeDelta = new Vector2(240f, 26f);

        db.box = box;
        box.SetActive(false);
        return db;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        return t;
    }

    static Sprite builtin;
    static Sprite BuiltinBackground()
    {
        if (builtin != null) return builtin;
        foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
            if (s.name == "Background") { builtin = s; break; }   // Unity's built-in UI "Background" sprite (rounded box)
        return builtin;
    }
}
