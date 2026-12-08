using UnityEngine;

/// Invisible trigger box on the ground behind the crates (Box Collider 2D, Is Trigger ticked).
public class AmbushTrigger : MonoBehaviour
{
    public DaggerRaider[] raiders;
    public TrapEngineer[] engineers;
    public BeastRider[] escortRiders;

    // Erik walked in: wake the hidden enemies, start the escort, then remove the trigger
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() != null)
        {
            foreach (DaggerRaider raider in raiders)
            {
                if (raider != null) raider.WakeUp();
            }
            foreach (TrapEngineer engineer in engineers)
            {
                if (engineer != null) engineer.WakeUp();
            }
            foreach (BeastRider rider in escortRiders)
            {
                if (rider != null) rider.StartEscort();
            }
            Destroy(gameObject);   // only once
        }
    }
}
