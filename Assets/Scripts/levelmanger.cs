using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class levelmanger : MonoBehaviour
{
    // Start is called before the first frame update


public GameObject currentcheckpoint;

    void Start()
    {
        currentcheckpoint = null;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
public void Respawnplayer()
    {
        // no checkpoint reached yet: let RespawnManager send Erik back to the start
        if (currentcheckpoint == null)
        {
            var rm = FindObjectOfType<RespawnManager>();
            if (rm != null) rm.Respawn();
            return;
        }
        var player = FindObjectOfType<PlayerController>();
        player.transform.position = currentcheckpoint.transform.position;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

       }



}
