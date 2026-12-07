using System.Collections;
using UnityEngine;

public class ShadowNet : MonoBehaviour
{
    public Shadow shadow;
    public FreyaCallout freya;
    public LevelExit exit;
    public float callRange = 5f;
    public float transitionDelay = 0.45f;
    bool burning;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.K)) CallShadow();
    }

    public void CallShadow()
    {
        if (burning || Time.timeScale == 0f || shadow == null) return;
        PlayerHealth erik = FindObjectOfType<PlayerHealth>();
        if (erik == null || erik.IsDead) return;

        Vector2 distance = erik.transform.position - transform.position;
        if (distance.magnitude > callRange) return;

        Vector2 castPosition = new Vector2(transform.position.x + Mathf.Sign(distance.x) * 3.2f, erik.transform.position.y);
        if (!shadow.BreatheAtNet(transform, castPosition)) return;

        burning = true;
        if (exit != null)
        {
            erik.SetMovement(false);
            erik.GetComponent<PlayerAttack>().enabled = false;
            Rigidbody2D body = erik.GetComponent<Rigidbody2D>();
            body.velocity = Vector2.zero;
            body.simulated = false;
        }
        StartCoroutine(Burn());
    }

    IEnumerator Burn()
    {
        yield return new WaitForSeconds(shadow.breathWindup);
        SpriteRenderer netSprite = GetComponent<SpriteRenderer>();
        Color embers = new Color(1f, 0.55f, 0.15f);
        float duration = Mathf.Max(0.01f, shadow.breathDuration);
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            embers.a = 1f - time / duration;
            netSprite.color = embers;
            yield return null;
        }

        netSprite.enabled = false;
        GetComponent<Collider2D>().enabled = false;
        if (freya != null) freya.Say("The way to the harbour is clear!");

        if (exit != null)
        {
            yield return new WaitForSeconds(transitionDelay);
            exit.LoadNextLevel();
        }
        gameObject.SetActive(false);
    }
}
