using System.Collections;
using UnityEngine;

public class DragonCage : MonoBehaviour, IDamageable
{
    public int hitsToBreak = 2;
    public Transform dragon;
    public FreyaCallout freya;
    public string hitSound = "axe_hit";
    public string breakSound = "sfx_cage_break";
    public string freedSound = "sfx_baby_dragon_chirp";
    public string nettedSound = "sfx_baby_dragon_distress";

    public bool IsFreed { get; private set; }
    public bool IsNetted { get; private set; }

    SpriteRenderer bars;
    Vector3 startPosition;
    Color startColor;
    int hits;
    float shakeTime;

    void Start()
    {
        bars = GetComponent<SpriteRenderer>();
        startPosition = transform.position;
        startColor = bars.color;
    }

    void Update()
    {
        if (shakeTime <= 0f) return;
        shakeTime -= Time.deltaTime;
        if (shakeTime > 0f)
        {
            transform.position = startPosition + Vector3.right * Mathf.Sin(Time.time * 70f) * 0.06f;
        }
        else
        {
            transform.position = startPosition;
            bars.color = startColor;
        }
    }

    public void TakeDamage(int amount, Vector2 from)
    {
        if (IsFreed || IsNetted) return;

        hits++;
        shakeTime = 0.2f;
        bars.color = new Color(1f, 0.75f, 0.4f, startColor.a);
        SoundManager.Play(hitSound);
        if (hits >= hitsToBreak) OpenCage();
    }

    void OpenCage()
    {
        IsFreed = true;
        bars.enabled = false;
        GetComponent<Collider2D>().enabled = false;
        SoundManager.Play(breakSound);
        SoundManager.Play(freedSound);
        if (freya != null)
        {
            DragonCage[] cages = FindObjectsOfType<DragonCage>();
            int rescued = 0;
            foreach (DragonCage cage in cages)
            {
                if (cage.IsFreed) rescued++;
            }
            freya.Say("Dragon freed! " + rescued + "/" + cages.Length);
        }
        StartCoroutine(FlyAway());
    }

    public void Net()
    {
        if (IsFreed || IsNetted) return;
        IsNetted = true;
        shakeTime = 0f;
        transform.position = startPosition;
        bars.color = Color.gray;
        GetComponent<Collider2D>().enabled = false;
        SoundManager.Play(nettedSound);
    }

    IEnumerator FlyAway()
    {
        if (dragon == null) yield break;
        SpriteRenderer dragonSprite = dragon.GetComponentInChildren<SpriteRenderer>();
        Color color = dragonSprite.color;
        for (float time = 0f; time < 3f; time += Time.deltaTime)
        {
            dragon.position += new Vector3(4f, 2.8f) * Time.deltaTime;
            color.a = 1f - time / 3f;
            dragonSprite.color = color;
            yield return null;
        }
        dragon.gameObject.SetActive(false);
    }
}
