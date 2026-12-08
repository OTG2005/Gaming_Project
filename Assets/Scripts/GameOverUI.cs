using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// GAME OVER. When Erik has no lives left, any level calls GameOverUI.ShowAnywhere():
/// the level's name is remembered and the "Game_Over" scene opens.
/// In the Game_Over scene this script sits on the Canvas and its buttons call:
///  - Retry()    -> restarts the level Erik died in, from its beginning (not the whole game)
///  - MainMenu() -> back to the main menu
///  - Quit()     -> closes the game
public class GameOverUI : MonoBehaviour
{
    public const string GameOverScene = "Game_Over";
    public string mainMenuScene = "Main_Menu";

    /// The level Erik was playing when he lost his last life.
    public static string LastLevel { get; private set; }

    static bool going;

    /// Called by PlayerHealth when the last life is lost (works in every level - nothing to set up).
    public static void ShowAnywhere(float delay = 1.5f)
    {
        if (going) return;
        going = true;
        LastLevel = SceneManager.GetActiveScene().name;
        var runner = new GameObject("GoToGameOver").AddComponent<GameOverUI>();
        runner.StartCoroutine(runner.LoadGameOver(delay));
    }

    IEnumerator LoadGameOver(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);   // the death animation + game_over sound
        ResetTime();
        going = false;
        SceneManager.LoadScene(GameOverScene);
    }

    void OnDestroy() { if (going && name == "GoToGameOver") going = false; }

    public void Retry()                   // Restart Level button -> OnClick
    {
        ResetTime();
        if (!string.IsNullOrEmpty(LastLevel)) SceneManager.LoadScene(LastLevel);
        else SceneManager.LoadScene(1);   // started the Game_Over scene on its own: Level 1
    }

    public void MainMenu()                // Main Menu button -> OnClick
    {
        ResetTime();
        SceneManager.LoadScene(mainMenuScene);
    }

    public void Quit() { MenuActions.QuitGame(); }   // Exit Game button -> OnClick

    /// A pause, slow-motion or muted cutscene must not carry over into the next scene.
    public static void ResetTime()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
