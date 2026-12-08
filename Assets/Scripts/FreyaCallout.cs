using UnityEngine;
using TMPro;

/// <summary>Freya says a short line: the text appears above her head for a few seconds (no box),
/// and her voice line plays if one is given. Put on Freya.
/// The label is made by code, so it looks the same in every level. An old "Bubble" object is kept hidden.</summary>
public class FreyaCallout : MonoBehaviour
{
    public string speakerName = "Freya";
    public GameObject bubble;              // old speech bubble / label - kept hidden (the new label is made by code)
    public TMP_Text text;
    public float showTime = 2.5f;
    public AudioSource voice;              // optional recorded line

    [Header("Text above her head")]
    public float heightAboveHead = 0.35f;
    public float fontSize = 3.5f;
    public Color color = new Color(1f, 0.95f, 0.7f, 1f);
    public int sortingOrder = 500;          // drawn on the top sorting layer, above signs and props

    TextMeshPro label;
    Renderer body;
    float timer;

    void Start()
    {
        if (bubble != null) bubble.SetActive(false);
        body = GetComponentInChildren<SpriteRenderer>();
    }

    public void Say(string line) { Say(line, showTime); }

    /// Same, but the line stays for the given number of seconds (for longer lines).
    public void Say(string line, float seconds)
    {
        if (string.IsNullOrEmpty(line)) return;
        if (label == null) label = MakeLabel();
        label.text = line;
        label.gameObject.SetActive(true);
        timer = Mathf.Max(seconds, ReadTime(line));
        Follow();
        if (voice != null) voice.Play();
    }

    /// Long enough to read the line (about 14 letters a second).
    public static float ReadTime(string line) => 1.2f + line.Length / 14f;

    void LateUpdate()
    {
        if (label == null || !label.gameObject.activeSelf) return;
        Follow();
        timer -= Time.deltaTime;
        if (timer <= 0f || !gameObject.activeInHierarchy) label.gameObject.SetActive(false);
    }

    void OnDisable() { if (label != null) label.gameObject.SetActive(false); }
    void OnDestroy() { if (label != null) Destroy(label.gameObject); }

    // keeps the text just above her head (a separate object, so it never flips or scales with her)
    void Follow()
    {
        float top = body != null ? body.bounds.max.y : transform.position.y + 1f;
        float x = transform.position.x;

        // near the edge of the screen? slide the text in so it can be read
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float halfView = cam.orthographicSize * cam.aspect;
            float halfText = Mathf.Min(label.preferredWidth, label.rectTransform.sizeDelta.x) * 0.5f + 0.2f;
            float left = cam.transform.position.x - halfView + halfText;
            float right = cam.transform.position.x + halfView - halfText;
            if (left < right) x = Mathf.Clamp(x, left, right);
        }
        label.transform.position = new Vector3(x, top + heightAboveHead + label.rectTransform.sizeDelta.y * 0.5f, 0f);
    }

    TextMeshPro MakeLabel()
    {
        var go = new GameObject(name + "_Line");
        var t = go.AddComponent<TextMeshPro>();
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.rectTransform.sizeDelta = new Vector2(7f, 1.5f);
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = TextAlignmentOptions.Bottom;
        t.enableWordWrapping = true;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        SortingLayer[] layers = SortingLayer.layers;
        if (layers.Length > 0) t.sortingLayerID = layers[layers.Length - 1].id;
        t.sortingOrder = Mathf.Max(sortingOrder, 500);
        go.SetActive(false);
        return t;
    }
}
