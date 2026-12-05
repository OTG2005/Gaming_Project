using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelExit : MonoBehaviour
{
    public string nextSceneName = "Level_3";
    public GameObject requiredClearedObstacle;
    public CanvasGroup fade;
    public float fadeTime = 0.65f;

    bool loading;

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player.IsDead) return;

        if (requiredClearedObstacle == null || !requiredClearedObstacle.activeInHierarchy)
        {
            LoadNextLevel();
        }
    }

    public void LoadNextLevel()
    {
        if (loading) return;
        loading = true;
        StartCoroutine(FadeAndLoad());
    }

    IEnumerator FadeAndLoad()
    {
        if (fade != null && fadeTime > 0f)
        {
            while (fade.alpha < 1f)
            {
                fade.alpha = Mathf.MoveTowards(fade.alpha, 1f, Time.unscaledDeltaTime / fadeTime);
                yield return null;
            }
        }
        SceneManager.LoadScene(nextSceneName);
    }
}
