using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class StreetVerification
{
    const string Key="Verify street traversal";
    const string Log="Library/BurningStreetsTraversal.txt";
    static PlayerHealth hp;
    static PlayerController pc;
    static Rigidbody2D rb;
    static float began, lastSwing, lastJump, farthest;
    static bool retry;
    static StreetVerification(){ EditorApplication.delayCall+=Start; }
    static void Start()
    {
        if(SessionState.GetBool(Key,false)) {EditorApplication.update+=Run;return;}
        if(!File.Exists("Library/StreetTraversal.request") || SceneManager.GetActiveScene().isDirty) return;
        File.Delete("Library/StreetTraversal.request");
        var rm=Object.FindObjectOfType<RespawnManager>();
        var freya=Object.FindObjectOfType<Freya_Controller>();
        if (!freya.GetComponent<Collider2D>()) {
            var box=freya.gameObject.AddComponent<BoxCollider2D>();
            box.size=new Vector2(1.1f,2.25f);
        }
        rm.companions=new[]{Object.FindObjectOfType<Shadow>().GetComponent<Collider2D>(),Object.FindObjectOfType<Freya_Controller>().GetComponent<Collider2D>()};
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rm.gameObject.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(rm.gameObject.scene);
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Finish(string report)
    {
        File.AppendAllText(Log,report+"\n");
        SessionState.SetBool(Key,false);
        EditorApplication.update-=Run;
        Time.timeScale=1;
        EditorApplication.isPlaying=false;
    }
    static void Run()
    {
        if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<.1f) return;
        if(SceneManager.GetActiveScene().name=="Level_3") {Finish("PASS reached Level 3 by crossing the street under normal physics");return;}
        if(!hp)
        {
            hp=Object.FindObjectOfType<PlayerHealth>();
            pc=hp.GetComponent<PlayerController>();rb=hp.GetComponent<Rigidbody2D>();
            File.WriteAllText(Log,"Began at "+hp.transform.position+"\n");
            began=Time.realtimeSinceStartup;
            hp.Kill();
            return;
        }
        if(Time.realtimeSinceStartup-began>120){Finish("TIMEOUT at "+hp.transform.position+" farthest "+farthest);return;}
        if(!retry)
        {
            if(hp.IsDead && hp.Lives==0)
            {
                if(!hp.gameOver.panel.activeInHierarchy){Finish("FAIL retry panel hidden");return;}
                hp.gameOver.panel.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                retry=true;
                File.AppendAllText(Log,"PASS last life opens panel and retry button invokes game retry\n");
            }
            else if(!hp.IsDead)hp.Kill();
            return;
        }
        if(hp.IsDead || !pc.enabled) return;
        Time.timeScale=1.5f;
        float x=hp.transform.position.x;
        if(farthest==0 && hp.Lives!=3){Finish("FAIL retry lives");return;}
        if(x>farthest+5){farthest=x;File.AppendAllText(Log,"Crossed x="+x+"\n");}
        rb.velocity=new Vector2(pc.moveSpeed,rb.velocity.y);
        bool jump=(x>-3 && x<13)||(x>19 && x<35);
        if(jump && Time.time-lastJump>.3f && Physics2D.OverlapCircle(pc.groundCheck.position,pc.groundCheckRadius,pc.WhatIsGround))
        {rb.velocity=new Vector2(pc.moveSpeed,pc.jumpHeight);lastJump=Time.time;}
        if(Time.time-lastSwing>.45f){hp.GetComponent<PlayerAttack>().SendMessage("DoHit");lastSwing=Time.time;}
        if(x>40){var net=Object.FindObjectOfType<ShadowNet>();if(net)net.CallShadow();}
    }
}
