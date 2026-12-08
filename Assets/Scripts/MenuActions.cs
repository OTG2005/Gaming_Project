using UnityEngine;
using UnityEngine.SceneManagement;

/// Buttons of the menu scenes (Main Menu, Game Over, Ending). Put on the Canvas and pick a function in OnClick.
public class MenuActions : MonoBehaviour
{
    public string mainMenuScene = "Main_Menu";

    public void MainMenu()                // Main Menu button -> OnClick
    {
        GameOverUI.ResetTime();
        SceneManager.LoadScene(mainMenuScene);
    }

    public void Exit() { QuitGame(); }    // Exit button -> OnClick

    /// Closes the game (in the Unity editor it stops Play mode instead).
    public static void QuitGame()
    {
        SoundManager.Play("ui_click");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
