using UnityEngine;

namespace DragonHunt.Common
{
    /// PUT ON A VILLAGER SPRITE. Call Run() (from ArenaLock / ShadowBurnable "On ..." events)
    /// or tick Run On Start. The villager runs away and disappears.
    public class VillagerRun : MonoBehaviour
    {
        public bool runOnStart = false;
        public float speed = 4f;
        public float direction = 1f;          // 1 = right (towards the exit), -1 = left
        public float runDistance = 14f;
        public float bobAmount = 0.06f;

        bool running; float startX; Vector3 basePos; SpriteRenderer sr;

        void Start() { sr = GetComponentInChildren<SpriteRenderer>(); basePos = transform.position; if (runOnStart) Run(); }

        public void Run()
        {
            running = true; startX = transform.position.x; basePos = transform.position;
            if (sr != null) sr.flipX = direction < 0;
        }

        void Update()
        {
            if (!running) return;
            basePos += Vector3.right * direction * speed * Time.deltaTime;
            transform.position = basePos + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 12f)) * bobAmount;
            float d = Mathf.Abs(transform.position.x - startX);
            if (d > runDistance * 0.7f && sr != null) DH.SetAlpha(sr, 1f - (d - runDistance * 0.7f) / (runDistance * 0.3f));
            if (d > runDistance) gameObject.SetActive(false);
        }
    }
}
