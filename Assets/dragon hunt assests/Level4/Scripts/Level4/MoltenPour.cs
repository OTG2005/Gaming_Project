using System.Collections.Generic;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// LEVEL 4 UNIQUE TRAP - "Molten metal pour" (TOUCH TRIGGERED).
    /// The bucket is hidden. When Erik walks into the Trigger Zone: the bucket appears and shakes (warning),
    /// swaps to the pouring image, pours lava (Stream hitbox hurts), swaps back, cooldown.
    ///
    /// SET UP: crucible sprite (idle image) with PIVOT AT THE TOP + this script.
    /// Child "Stream" = empty object + BoxCollider2D (Is Trigger ON) + HazardZone, covering the falling lava.
    /// Optional child "Puddle" = puddle sprite + HazardZone.
    /// SEPARATE empty object "PourTrigger" (NOT a child of the crucible) with BoxCollider2D (Is Trigger ON).
    public class MoltenPour : MonoBehaviour
    {
        public HazardZone stream;
        public HazardZone puddle;
        public Collider2D triggerZone;          // the spot that sets it off
        public Sprite pouringSprite;            // image shown while pouring (crucible_pouring)
        public bool hideUntilTriggered = true;  // bucket invisible until Erik steps in the zone
        public bool hideAfterPour = false;      // tick to make it disappear again after pouring
        public float uprightAngle = 0f;
        public float pourAngle = 0f;            // 0 if the pouring image is already tilted
        public float warnTime = 0.4f;           // shake before pouring
        public float tiltTime = 0.6f;
        public float pourTime = 2f;
        public float cooldown = 1.5f;           // wait before it can trigger again
        public float puddleHotTime = 0.8f;      // after the pour stops
        public bool oneShot = false;            // true = pours only once ever
        public string pourSound = "amb_fire_loop";

        enum Phase { Idle, Warn, TiltOut, Pouring, TiltBack, Cooldown }
        Phase phase = Phase.Idle;
        float timer, puddleTimer;
        SpriteRenderer streamSr, puddleSr, selfSr;
        Sprite idleSprite;
        ContactFilter2D filter;
        readonly List<Collider2D> hits = new List<Collider2D>();

        void Awake()
        {
            selfSr = GetComponent<SpriteRenderer>();
            if (selfSr != null) idleSprite = selfSr.sprite;

            if (stream != null) streamSr = stream.GetComponent<SpriteRenderer>();
            if (puddle != null) puddleSr = puddle.GetComponent<SpriteRenderer>();

            if (triggerZone == null)
                Debug.LogError("MoltenPour on '" + name + "': Trigger Zone slot is EMPTY", this);
            else
                triggerZone.isTrigger = true;

            filter = new ContactFilter2D();
            filter.NoFilter();
            filter.useTriggers = true;

            SetStream(false);
            SetPuddle(0f);
            Rot(uprightAngle);

            if (hideUntilTriggered && selfSr != null) selfSr.enabled = false;
        }

        void Update()
        {
            timer += Time.deltaTime;

            switch (phase)
            {
                case Phase.Idle:
                    Rot(uprightAngle);
                    if (PlayerInZone())
                    {
                        if (selfSr != null) selfSr.enabled = true;   // bucket appears
                        Go(Phase.Warn);
                    }
                    break;

                case Phase.Warn:
                    Rot(uprightAngle + Mathf.Sin(Time.time * 40f) * 2f);
                    if (timer >= warnTime) Go(Phase.TiltOut);
                    break;

                case Phase.TiltOut:
                    Rot(Mathf.Lerp(uprightAngle, pourAngle, timer / tiltTime));
                    if (timer >= tiltTime)
                    {
                        Go(Phase.Pouring);
                        SetStream(true);
                        DH.Sfx(pourSound, 0.6f);
                    }
                    break;

                case Phase.Pouring:
                    Rot(pourAngle + Mathf.Sin(Time.time * 20f) * 0.6f);
                    puddleTimer = puddleHotTime;
                    SetPuddle(1f);
                    if (timer >= pourTime)
                    {
                        SetStream(false);
                        Go(Phase.TiltBack);
                    }
                    break;

                case Phase.TiltBack:
                    Rot(Mathf.Lerp(pourAngle, uprightAngle, timer / tiltTime));
                    if (timer >= tiltTime)
                    {
                        Rot(uprightAngle);
                        if (hideAfterPour && selfSr != null) selfSr.enabled = false;
                        Go(Phase.Cooldown);
                        if (oneShot) enabled = false;
                    }
                    break;

                case Phase.Cooldown:
                    if (timer >= cooldown) Go(Phase.Idle);
                    break;
            }

            // puddle stays hot for a moment, then fades
            if (phase != Phase.Pouring && puddleTimer > 0f)
            {
                puddleTimer -= Time.deltaTime;
                SetPuddle(Mathf.Clamp01(puddleTimer / puddleHotTime));
            }
        }

        bool PlayerInZone()
        {
            if (triggerZone == null) return false;
            hits.Clear();
            Physics2D.OverlapCollider(triggerZone, filter, hits);
            foreach (var c in hits)
                if (DH.AsPlayer(c) != null) return true;
            return false;
        }

        void Go(Phase p) { phase = p; timer = 0f; }
        void Rot(float a) { transform.localRotation = Quaternion.Euler(0, 0, a); }

        void SetStream(bool on)
        {
            if (selfSr != null && pouringSprite != null)
                selfSr.sprite = on ? pouringSprite : idleSprite;

            if (stream == null) return;
            stream.Active = on;
            if (streamSr != null) streamSr.enabled = on;
            stream.transform.rotation = Quaternion.identity;   // the stream always falls straight down
        }

        void SetPuddle(float k)
        {
            if (puddle == null) return;
            puddle.Active = k > 0.05f;
            if (puddleSr != null) DH.SetAlpha(puddleSr, k);
        }

        void LateUpdate()
        {
            if (stream != null) stream.transform.rotation = Quaternion.identity;
        }
    }
}