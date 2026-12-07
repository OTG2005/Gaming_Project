using UnityEngine;

public class GuardWall : MonoBehaviour
{
    public TrapEngineer guard;

    // Lets the Beast Riders walk through the wall
    void Start()
    {
        Collider2D wall = GetComponent<Collider2D>();
        foreach (BeastRider rider in FindObjectsOfType<BeastRider>())
        {
            Collider2D riderCol = rider.GetComponent<Collider2D>();
            if (riderCol != null) Physics2D.IgnoreCollision(wall, riderCol);
        }
    }

    // Removes the wall once the Trap Engineer is defeated
    void Update()
    {
        if (guard == null) Destroy(gameObject);
    }

    // Draws the invisible wall in the Scene view
    void OnDrawGizmos()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position + (Vector3)box.offset, box.size);
    }
}
