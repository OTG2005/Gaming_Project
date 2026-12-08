using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuScript : MonoBehaviour
{
    [Tooltip("Video in a Resources folder that plays before Level 1. Empty = start Level 1 straight away.")]
    public string introVideo = "Intro_Cutscene";

    void Start() { GameOverUI.ResetTime(); }

    public void onClickStart()
    {
        if (VideoCutscene.IsPlaying) return;               // already showing the intro
        // Level 1 is scene 1 in the build settings
        string level1 = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(1));
        if (string.IsNullOrEmpty(introVideo)) SceneManager.LoadScene(1);
        else VideoCutscene.Play(introVideo, level1);       // loads Level 1 when it ends or is skipped (or if the video is missing)
    }

    public void onClickExit()                              // Exit button -> OnClick
    {
        if (VideoCutscene.IsPlaying) return;
        MenuActions.QuitGame();
    }
}
