using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class daggerspawn : MonoBehaviour
{
    
    public DaggerRaider raider;
    void Start() { raider.waitForPlayer = true; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) { raider.WakeUp(); Destroy(gameObject); }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
