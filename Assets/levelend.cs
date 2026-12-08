using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class levelend : MonoBehaviour
{
    public BeastRider escortRider;
    public string nextLevel = "Level_4";
    public float delay = 2f;

    bool done;

    // Finds the escort Beast Rider if none was set in the Inspector
    void Start()
    {
        if (escortRider == null)
        {
            foreach (BeastRider rider in FindObjectsOfType<BeastRider>())
            {
                if (rider.escortMode) escortRider = rider;
            }
        }
    }

    // Erik reached the last checkpoint: start the ending (once)
    void OnTriggerEnter2D(Collider2D other)
    {
        if (done || other.GetComponentInParent<PlayerHealth>() == null) return;
        done = true;
        StartCoroutine(EndLevel());
    }

    // Farewell, wait until the rider is on the ship, wait a bit, load the next level
    IEnumerator EndLevel()
    {
        if (escortRider != null)
        {
            escortRider.StartFarewell();
            while (escortRider.gameObject.activeSelf)
                yield return null;
        }
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(nextLevel);
    }
}
