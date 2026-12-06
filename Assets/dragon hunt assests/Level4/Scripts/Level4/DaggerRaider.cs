using System.Collections;
using UnityEngine;
using DragonHunt.Common;

namespace DragonHunt.Level4
{
    /// LEVEL 4 ENEMY - Dagger Raider. "Attacks Erik at close range. Use quick attacks and dodge."
    /// Runs at Erik fast (the cross-over run), stops just in front, raises the dagger (the tell),
    /// stabs, then backs off a step. 2 hits to beat.
    /// PUT ON THE DAGGER RAIDER (dagger_raider_spritesheet_v2.png): Rigidbody2D, CapsuleCollider2D, layer Enemy.
    public class DaggerRaider : EnemyBase
    {
        [Header("Dagger Raider")]
        public float runSpeed = 4.5f;
        public float attackRange = 1.3f;
        public float windUp = 0.35f;           // dagger raised - jump away or hit him first
        public float recover = 0.7f;
        public int damage = 15;
        public string stabSound = "axe_swing";

        bool busy; Coroutine stab;

        void Reset() { maxHealth = 2; hurtSound = "axe_hit"; deathSound = "player_hurt"; detectRange = 9f; }

        void FixedUpdate()
        {
            if (dead || busy) return;
            if (!PlayerNear(detectRange)) { rb.velocity = new Vector2(0, rb.velocity.y); SetSpeedParam(0); return; }
            float dir = DirToPlayer(); Face(dir);
            float dist = Mathf.Abs(player.position.x - transform.position.x);
            if (dist > attackRange) { rb.velocity = new Vector2(dir * runSpeed, rb.velocity.y); SetSpeedParam(runSpeed); }
            else stab = StartCoroutine(Stab());
        }

        IEnumerator Stab()
        {
            busy = true;
            rb.velocity = new Vector2(0, rb.velocity.y); SetSpeedParam(0);
            Trigger("Attack");
            yield return new WaitForSeconds(windUp);
            if (!dead) { DH.Sfx(stabSound); HitPlayerInFront(attackRange + 0.3f, 1.2f, damage); }
            yield return new WaitForSeconds(0.15f);
            if (!dead) rb.velocity = new Vector2(-facing * 2.5f, rb.velocity.y);      // hop back
            yield return new WaitForSeconds(recover);
            busy = false;
        }

        protected override void OnHurt() { if (stab != null) StopCoroutine(stab); StartCoroutine(Stagger()); }
        IEnumerator Stagger() { busy = true; yield return new WaitForSeconds(0.35f); busy = false; }
    }
}
