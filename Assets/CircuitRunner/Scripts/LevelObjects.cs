using System.Collections.Generic;
using UnityEngine;

namespace CircuitRunner
{
    // Anything that kills the player on touch. The label shows up in the death log.
    public class Hazard : MonoBehaviour
    {
        public string label = "Hazard";
    }

    // A circuit component to collect. Bobs up and down so it reads as a pickup.
    public class Pickup : MonoBehaviour
    {
        public string partName;
        public string spriteName;
        Vector3 start;
        void Start() => start = transform.position;
        void Update() => transform.position = start + Vector3.up * (Mathf.Sin(Time.time * 4f + start.x) * 0.08f);
    }

    // Zap Coil power-up: lets BOLT fire energy bolts until it dies.
    public class PowerUp : MonoBehaviour
    {
        Vector3 start;
        void Start() => start = transform.position;
        void Update() => transform.position = start + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.12f);
    }

    // Locked until every part in the level is collected.
    public class ExitDoor : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public void Open()
        {
            IsOpen = true;
            GetComponent<SpriteRenderer>().sprite = Game.I.GetSprite("door_open");
        }
    }

    // Kinematic platform that eases back and forth along `travel`. Velocity is exposed so the
    // player can ride it, and keep its momentum when jumping off.
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        public Vector2 travel = new Vector2(5f, 0f);
        public float period = 4f;
        public Vector2 Velocity { get; private set; }

        Rigidbody2D rb;
        Vector2 start, last;
        float t;

        void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            start = last = rb.position;
        }

        void FixedUpdate()
        {
            t += Time.fixedDeltaTime;
            float k = 0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI / period);
            Vector2 p = start + travel * k;
            Velocity = (p - last) / Time.fixedDeltaTime;
            last = p;
            rb.MovePosition(p);
        }
    }

    // Electric spark that patrols left and right. Stomp on it or zap it.
    public class Enemy : MonoBehaviour
    {
        public float range = 2f, speed = 2f;
        public bool Dead { get; private set; }
        Vector3 start;
        float dir = 1f, anim;
        SpriteRenderer sr;

        void Start()
        {
            start = transform.position;
            sr = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (Dead) return;
            transform.position += Vector3.right * (dir * speed * Time.deltaTime);
            if (transform.position.x > start.x + range) dir = -1f;
            else if (transform.position.x < start.x - range) dir = 1f;
            anim += Time.deltaTime;
            sr.sprite = Game.I.GetSprite(((int)(anim * 8f)) % 2 == 0 ? "enemy_a" : "enemy_b");
        }

        public void Die(string how)
        {
            if (Dead) return;
            Dead = true;
            foreach (var col in GetComponents<Collider2D>()) col.enabled = false;
            Game.I.EnemyDefeated(how);
            gameObject.AddComponent<Pop>();
        }
    }

    // Quick "pop" when an enemy is defeated: swell up, fade out, disappear.
    public class Pop : MonoBehaviour
    {
        float t;
        SpriteRenderer sr;
        void Start() => sr = GetComponent<SpriteRenderer>();
        void Update()
        {
            t += Time.deltaTime / 0.25f;
            transform.localScale = Vector3.one * (1f + t);
            sr.color = new Color(1f, 1f, 1f, 1f - t);
            if (t >= 1f) Destroy(gameObject);
        }
    }

    // Energy bolt fired with the Zap Coil. Kills the first enemy it touches; stops at walls.
    public class Bolt : MonoBehaviour
    {
        public float speed = 14f, life = 1.2f;
        public float direction = 1f;
        public float rise;                 // vertical drift, for Multi-Bolt's spread
        readonly List<Collider2D> hits = new List<Collider2D>();
        ContactFilter2D all;

        void Start()
        {
            all = new ContactFilter2D { useTriggers = true };
            GetComponent<SpriteRenderer>().flipX = direction < 0f;
        }

        void Update()
        {
            transform.position += new Vector3(direction, rise, 0f) * (speed * Time.deltaTime);
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }

            hits.Clear();
            Physics2D.OverlapCircle(transform.position, 0.2f, all, hits);
            foreach (var h in hits)
            {
                if (h.TryGetComponent(out Enemy enemy) && !enemy.Dead)
                {
                    enemy.Die("Zapped");
                    Destroy(gameObject);
                    return;
                }
                bool solid = !h.isTrigger && h.GetComponentInParent<PlayerController>() == null;
                if (solid) { Destroy(gameObject); return; }
            }
        }
    }
}
