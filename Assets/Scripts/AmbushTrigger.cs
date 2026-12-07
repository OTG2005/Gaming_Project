using UnityEngine;

/// Invisible trigger box on the ground behind the crates (Box Collider 2D, Is Trigger ticked).
/// When Erik jumps over the crates and lands in it, the raiders hiding there start attacking.
public class AmbushTrigger : MonoBehaviour
{
    public DaggerRaider[] raiders;   // drag the raiders hiding behind the crates here

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag == "Player")
        {
            foreach (DaggerRaider raider in raiders)
            {
                if (raider != null) raider.WakeUp();
            }
            Destroy(gameObject);   // only once
        }
    }
}
