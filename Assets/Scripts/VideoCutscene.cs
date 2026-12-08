using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Plays a full-screen video cutscene that sits in a Resources folder (e.g. Assets/Resources/Outro_Cutscene.mp4),
/// then loads the next scene. Used after the rare dragon is freed:  VideoCutscene.Play("Outro_Cutscene", "Main_Menu");
///
///  - the screen fades to black, the level's sounds and music stop, Erik can't move,
///  - the video plays with its own sound (on top of everything, any screen size, black bars if needed),
///  - Enter, Space or Escape skips it,
///  - at the end the next scene is loaded.
/// </summary>
public class VideoCutscene : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    public float fadeTime = 0.8f;
    public KeyCode[] skipKeys = { KeyCode.Return, KeyCode.Space, KeyCode.Escape };

    VideoPlayer player;
    string nextScene;

    /// Starts the cutscene. nextScene empty = stay in this scene when it ends.
    public static VideoCutscene Play(string clipName, string nextScene)
    {
        if (IsPlaying) return null;
        var clip = Resources.Load<VideoClip>(clipName);
        if (clip == null)
        {
            Debug.LogError("VideoCutscene: no video called \"" + clipName + "\" in a Resources folder.");
            if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
            return null;
        }
        var cutscene = new GameObject("VideoCutscene").AddComponent<VideoCutscene>();
        cutscene.nextScene = nextScene;
        cutscene.StartCoroutine(cutscene.Run(clip));
        return cutscene;
    }

    IEnumerator Run(VideoClip clip)
    {
        IsPlaying = true;
        var erik = FindObjectOfType<PlayerHealth>();
        if (erik != null) erik.SetMovement(false);

        // a canvas above everything: black background + the video picture
        var canvasGo = new GameObject("CutsceneCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var group = canvasGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        Stretch(NewChild<Image>(canvasGo.transform, "Black")).color = Color.black;

        var texture = new RenderTexture((int)clip.width, (int)clip.height, 0);
        var picture = Stretch(NewChild<RawImage>(canvasGo.transform, "Video"));
        picture.texture = texture;
        picture.enabled = false;
        var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = (float)clip.width / clip.height;

        // the video and its sound (the sound ignores AudioListener.pause, which silences the level)
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.clip = clip;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = texture;
        var sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        sound.ignoreListenerPause = true;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        if (clip.audioTrackCount > 0)
        {
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, sound);
        }
        bool ended = false;
        player.loopPointReached += p => ended = true;
        player.errorReceived += (p, message) => { Debug.LogError("VideoCutscene: " + clip.name + ": " + message); ended = true; };
        player.Prepare();

        // fade to black
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / fadeTime;
            yield return null;
        }
        group.alpha = 1f;
        AudioListener.pause = true;                       // the level's music and sounds stop

        for (float t = 0f; !player.isPrepared && t < 10f; t += Time.unscaledDeltaTime) yield return null;
        player.Play();
        for (float t = 0f; player.frame < 1 && t < 2f; t += Time.unscaledDeltaTime) yield return null;
        picture.enabled = true;                           // only once the first frame is drawn

        while (!ended && !SkipPressed()) yield return null;
        Finish();
    }

    bool SkipPressed()
    {
        foreach (var k in skipKeys) if (Input.GetKeyDown(k)) return true;
        return false;
    }

    void Finish()
    {
        if (player != null) player.Stop();
        AudioListener.pause = false;
        Time.timeScale = 1f;
        // IsPlaying stays true until this object is gone, so the same Escape press can't open the pause menu
        if (!string.IsNullOrEmpty(nextScene)) SceneManager.LoadScene(nextScene);
        else
        {
            IsPlaying = false;
            var erik = FindObjectOfType<PlayerHealth>();
            if (erik != null && !erik.IsDead) erik.SetMovement(true);
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (!IsPlaying) return;                           // the scene changed while it played
        IsPlaying = false;
        AudioListener.pause = false;
    }

    static T NewChild<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.AddComponent<T>();
    }

    static T Stretch<T>(T g) where T : Graphic
    {
        var rt = g.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return g;
    }
}
