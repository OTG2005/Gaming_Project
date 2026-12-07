using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    public class ForgeVent : MonoBehaviour
    {
        public HazardZone fire;
        public SpriteRenderer glow;
        public float warnTime = 0.4f;
        public float onTime = 2f;
        public float cooldown = 1f;
        public bool oneShot = false;
        public string fireSound = "amb_fire_loop";

        enum State { Closed, Warning, Firing, Cooldown }
        State state = State.Closed;
        float timer;
        SpriteRenderer fireSr;

        void Awake()
        {
            if (fire == null)
            {
                Debug.LogError("ForgeVent on '" + name + "': Fire slot is EMPTY", this);
                enabled = false;
                return;
            }
            fireSr = fire.GetComponent<SpriteRenderer>();
            if (fireSr == null)
                Debug.LogWarning("ForgeVent on '" + name + "': fire object has no SpriteRenderer", this);
            SetFire(false);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (state == State.Closed && other.CompareTag("Player"))
            {
                state = State.Warning;
                timer = 0f;
            }
        }

        void Update()
        {
            timer += Time.deltaTime;

            switch (state)
            {
                case State.Warning:
                    if (glow != null)
                        glow.color = Color.Lerp(Color.white, new Color(1f, 0.6f, 0.3f), Mathf.PingPong(Time.time * 8f, 1f));
                    if (timer >= warnTime)
                    {
                        state = State.Firing;
                        timer = 0f;
                        if (glow != null) glow.color = Color.white;
                        SetFire(true);
                        DH.Sfx(fireSound, 0.5f);
                    }
                    break;

                case State.Firing:
                    fire.transform.localScale = new Vector3(1f,
                        Mathf.Clamp01(timer / 0.25f) * (0.95f + 0.05f * Mathf.Sin(Time.time * 30f)), 1f);
                    if (timer >= onTime)
                    {
                        SetFire(false);
                        if (oneShot) { enabled = false; return; }
                        state = State.Cooldown;
                        timer = 0f;
                    }
                    break;

                case State.Cooldown:
                    if (timer >= cooldown) state = State.Closed;
                    break;
            }
        }

        void SetFire(bool on)
        {
            if (fire == null) return;
            fire.Active = on;
            if (fireSr != null) fireSr.enabled = on;
            if (!on) fire.transform.localScale = new Vector3(1f, 0f, 1f);
        }
    }
}