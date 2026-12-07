using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Game Over screen with Retry and Main Menu. Put on the Canvas. Drag "GameOverPanel" in.
/// Levels without a Game Over canvas get one built by code (GameOverUI.ShowAnywhere).
public class GameOverUI : MonoBehaviour
{
    public GameObject panel;
    public string mainMenuScene = "Main_Menu";

    bool shown;

    void Start() { if (panel != null && !shown) panel.SetActive(false); }

    public void Show()
    {
        shown = true;
        if (panel != null) panel.SetActive(true);
        Time.timeScale = 0f;              // the game_over sound comes from PlayerSounds
    }

    public void Retry()                   // Retry button -> OnClick
    {
        shown = false;
        Time.timeScale = 1f;
        if (panel != null) panel.SetActive(false);
        var hp = FindObjectOfType<PlayerHealth>(true);
        if (hp != null) hp.RetryFromCheckpoint();            // lives back to full, back to the last checkpoint
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void MainMenu()                // Main Menu button -> OnClick
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    /// Shows the Game Over screen of this level, or builds a simple one if the level has none.
    public static GameOverUI ShowAnywhere()
    {
        var ui = FindObjectOfType<GameOverUI>(true);
        if (ui == null) ui = Build();
        ui.Show();
        return ui;
    }

    static GameOverUI Build()
    {
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var canvasGO = new GameObject("GameOverCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var ui = canvasGO.AddComponent<GameOverUI>();

        var panel = new GameObject("GameOverPanel", typeof(Image));
        panel.transform.SetParent(canvasGO.transform, false);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
        Stretch(panel.GetComponent<RectTransform>());
        ui.panel = panel;

        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        Label(panel.transform, font, "GAME OVER", 110, new Vector2(0, 160), new Vector2(1200, 160), new Color(0.85f, 0.15f, 0.1f));
        MakeButton(panel.transform, font, "Retry", new Vector2(0, -20), ui.Retry);
        MakeButton(panel.transform, font, "Main Menu", new Vector2(0, -150), ui.MainMenu);
        return ui;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Text Label(Transform parent, Font font, string text, int size, Vector2 pos, Vector2 box, Color color)
    {
        var go = new GameObject(text, typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text; t.font = font; t.fontSize = size; t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        var rt = t.rectTransform; rt.anchoredPosition = pos; rt.sizeDelta = box;
        return t;
    }

    static void MakeButton(Transform parent, Font font, string text, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(text + "Button", typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.25f, 0.18f, 0.12f, 0.95f);
        var rt = go.GetComponent<RectTransform>(); rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(420, 100);
        var b = go.GetComponent<Button>();
        b.onClick.AddListener(() => SoundManager.Play("ui_click"));
        b.onClick.AddListener(onClick);
        var label = Label(go.transform, font, text, 52, Vector2.zero, Vector2.zero, Color.white);
        Stretch(label.rectTransform);
    }
}
