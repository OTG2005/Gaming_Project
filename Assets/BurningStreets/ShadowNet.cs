using System.Collections;
using UnityEngine;

// The tall net at the harbour is a solid collider until Erik calls Shadow.
public class ShadowNet : MonoBehaviour
{
    public Shadow shadow;
    public FreyaCallout freya;
    public float callRange = 5f;
    bool burning;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.K)) CallShadow();
    }

    public void CallShadow()
    {
        if (burning || Time.timeScale == 0f || shadow == null) return;
        var erik = FindObjectOfType<PlayerHealth>();
        if (erik == null || erik.IsDead) return;
        if (Vector2.Distance(erik.transform.position, transform.position) > callRange) return;

        burning = true;
        shadow.transform.position = erik.transform.position + Vector3.left * 2f;
        shadow.GetComponent<SpriteRenderer>().flipX = false;
        shadow.GetComponent<Animator>().SetTrigger("Breath");
        StartCoroutine(Burn());
    }

    IEnumerator Burn()
    {
        GetComponent<SpriteRenderer>().color = new Color(1f, .55f, .15f);
        yield return new WaitForSeconds(.6f);
        if (freya != null) freya.Say("The way to the harbour is clear!");
        gameObject.SetActive(false);
    }
}
