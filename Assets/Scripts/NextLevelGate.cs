using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// GO TO THE NEXT LEVEL when Erik walks into this area (e.g. the burning gate at the end of Level 1).
/// - The screen fades to black, a sound plays, then the next scene loads.
/// - Optional: the gate stays closed until all enemies in "Must Be Defeated" are beaten.
///
/// SET UP: Create Empty "NextLevelGate" at the end of the level -> BoxCollider2D (Is Trigger ON, about 2 x 6) -> this script.
/// IMPORTANT: File > Build Settings -> "Add Open Scenes" for Level 1, then open Level 2 and add it too.
public class NextLevelGate : MonoBehaviour
{
    [Header("Where to go")]
    [Tooltip("Exact scene name, e.g. Level2. Leave EMPTY to load the next scene in Build Settings.")]
    public string nextSceneName = "";

    [Header("Optional: must beat these first")]
    public List<GameObject> mustBeDefeated = new List<GameObject>();
    public string lockedLine = "We can't leave yet - the hunters are still here!";

    [Header("Feel")]
    public float fadeTime = 1.2f;
    public string sound = "level_complete";
    public string freyaLine = "";
    public string freyaVoice = "";

    bool going; float nextLockedMsg;

    void Reset() { var c = GetComponent<Collider2D>(); if (c != null) c.isTrigger = true; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (going) return;
        var hp = other.GetComponentInParent<PlayerHealth>();
        if (hp == null) return;

        foreach (var e in mustBeDefeated)
            if (e != null && e.activeInHierarchy)
            {
                if (Time.time > nextLockedMsg) { FreyaSays.Line(lockedLine); nextLockedMsg = Time.time + 3f; }
                return;
            }

        going = true;
        StartCoroutine(Go(hp));
    }

    IEnumerator Go(PlayerHealth hp)
    {
        hp.SetMovement(false);
        var rb = hp.GetComponent<Rigidbody2D>(); if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
        if (!string.IsNullOrEmpty(sound)) SoundManager.Play(sound);
        FreyaSays.Line(freyaLine);
        if (!string.IsNullOrEmpty(freyaVoice)) SoundManager.Play(freyaVoice);

        string scene = nextSceneName;
        if (string.IsNullOrEmpty(scene))
        {
            int next = SceneManager.GetActiveScene().buildIndex + 1;
            if (next < SceneManager.sceneCountInBuildSettings)
                scene = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(next));
            else { Debug.LogError("NextLevelGate: there is no next scene in File > Build Settings. Add Level 2 there, or type its name in Next Scene Name."); yield break; }
        }
        yield return FadeAndLoad(scene, fadeTime);
    }

    /// Fades the screen to black, then loads the scene (also used by the Level 4 cage reveal).
    public static IEnumerator FadeAndLoad(string scene, float fadeTime)
    {
        // black screen fade (made by code - nothing to set up)
        var canvasGO = new GameObject("FadeCanvas");
        var canvas = canvasGO.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 999;
        var imgGO = new GameObject("Fade"); imgGO.transform.SetParent(canvasGO.transform, false);
        var img = imgGO.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0);
        var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        for (float t = 0; t < fadeTime; t += Time.unscaledDeltaTime) { img.color = new Color(0, 0, 0, t / fadeTime); yield return null; }
        img.color = Color.black;
        SceneManager.LoadScene(scene);
    }

    void OnDrawGizmos()
    {
        var c = GetComponent<BoxCollider2D>(); if (c == null) return;
        Gizmos.color = new Color(0.3f, 1f, 0.4f, 0.35f);
        Gizmos.DrawCube(transform.position + (Vector3)c.offset, c.size);
    }
}
