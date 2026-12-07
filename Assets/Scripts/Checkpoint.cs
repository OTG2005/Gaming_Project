using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null && !other.CompareTag("Player")) return;

        // levelmanger (used by DeadlyDrop and by PlayerHealth when "Use Level Manager Respawn" is ticked)
        var lm = FindObjectOfType<levelmanger>();
        if (lm != null) lm.currentcheckpoint = gameObject;

        // RespawnManager (used by PlayerHealth when Erik dies, Game Over retry and PitTrap)
        var rm = FindObjectOfType<RespawnManager>();
        if (rm != null) rm.SetCheckpoint(transform);
    }
}
