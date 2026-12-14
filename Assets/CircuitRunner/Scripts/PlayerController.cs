using System.Collections.Generic;
using UnityEngine;

namespace CircuitRunner
{
    // The player's bot: run, jump, stomp, zap, plus the ability chosen in the menu.
    // Movement runs in FixedUpdate because it drives a Rigidbody2D.
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public float moveSpeed = 6f;
        public float jumpVelocity = 13f;    // about 2.8 tiles high with gravityScale 3
        public float coyoteTime = 0.1f;     // can still jump this long after walking off a ledge
        public float jumpBuffer = 0.12f;    // a jump pressed this long before landing still counts
        public float maxFallSpeed = 18f;
        public float carryDecay = 1.5f;     // how fast platform momentum fades in the air (tiles/s per second)
        public float fireCooldown = 0.3f;
        public bool inputEnabled;
        public bool hasZap;

        // Abilities
        public const float JetFuelMax = 1.2f, PhaseDuration = 2f, PhaseCooldown = 6f;
        public Ability ability;
        public string botCode = "qe";
        public float JetFuel { get; private set; } = JetFuelMax;
        public bool Phasing => Time.time < phaseUntil;
        public float PhaseReady01 => Mathf.Clamp01(1f - (phaseReadyAt - Time.time) / PhaseCooldown);
        public bool Thrusting { get; private set; }

        public bool Grounded { get; private set; }
        public Vector2 Velocity => rb.linearVelocity;
        public float Facing => sr.flipX ? -1f : 1f;

        Rigidbody2D rb;
        Collider2D body;
        SpriteRenderer sr, flame;
        MovingPlatform platform;
        Vector2 carry;                       // momentum kept from the last moving platform
        float lastGroundedTime = -1f, lastJumpPressTime = -1f, animTime, stepTimer, lastFireTime = -1f, lastFallSpeed;
        float phaseUntil = -1f, phaseReadyAt;
        int airJumps;
        bool wasGrounded = true;
        readonly List<Collider2D> hits = new List<Collider2D>();
        ContactFilter2D solidOnly;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<Collider2D>();
            sr = GetComponent<SpriteRenderer>();
            solidOnly = new ContactFilter2D { useTriggers = false };
        }

        public void Setup(Ability chosen, string code, bool zap)
        {
            ability = chosen;
            botCode = code;
            hasZap = zap || chosen == Ability.MultiBolt;
            if (chosen == Ability.Overclock) moveSpeed *= 1.25f;
            if (chosen == Ability.Jetpack)
            {
                var f = new GameObject("Jetpack flame");
                f.transform.SetParent(transform, false);
                f.transform.localPosition = new Vector3(0f, -0.6f, 0f);
                flame = f.AddComponent<SpriteRenderer>();
                flame.sprite = Game.I.GetSprite("flame");
                flame.sortingOrder = 9;
                flame.enabled = false;
            }
        }

        void Update()
        {
            if (inputEnabled && Controls.JumpPressed()) lastJumpPressTime = Time.time;
            if (inputEnabled && hasZap && Controls.Fire() && Time.time - lastFireTime >= fireCooldown)
            {
                lastFireTime = Time.time;
                Vector3 muzzle = transform.position + new Vector3(Facing * 0.5f, -0.05f, 0f);
                if (ability == Ability.MultiBolt)
                {
                    Game.I.FireBolt(muzzle, Facing, 0.3f);
                    Game.I.FireBolt(muzzle, Facing, 0f);
                    Game.I.FireBolt(muzzle, Facing, -0.3f);
                }
                else Game.I.FireBolt(muzzle, Facing, 0f);
            }
            if (inputEnabled && ability == Ability.PhaseShift && Controls.UseAbility() && Time.time >= phaseReadyAt)
            {
                phaseUntil = Time.time + PhaseDuration;
                phaseReadyAt = Time.time + PhaseCooldown;
                Game.I.PlaySfx("powerup");
            }
            Animate();
        }

        void FixedUpdate()
        {
            CheckGround();
            float x = inputEnabled ? Controls.Horizontal() : 0f;
            Vector2 v = rb.linearVelocity;
            float dt = Time.fixedDeltaTime;

            // Momentum: on a platform, match its speed. In the air, keep it and let it fade slowly.
            if (platform) carry = new Vector2(platform.Velocity.x, Mathf.Max(0f, platform.Velocity.y));
            else if (Grounded) carry = Vector2.zero;
            else carry.x = Mathf.MoveTowards(carry.x, 0f, carryDecay * dt);
            v.x = x * moveSpeed + carry.x;

            if (Grounded)
            {
                airJumps = ability == Ability.DoubleJump ? 1 : 0;
                JetFuel = Mathf.MoveTowards(JetFuel, JetFuelMax, dt * 2f);
            }

            bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
            bool canJump = Time.time - lastGroundedTime <= coyoteTime;
            if (inputEnabled && wantsJump && canJump)
            {
                v.y = jumpVelocity + carry.y; // jumping off a rising lift goes higher
                carry.y = 0f;
                lastJumpPressTime = lastGroundedTime = -1f;
                Grounded = false;
                Game.I.PlaySfx("jump");
            }
            else if (inputEnabled && wantsJump && airJumps > 0)
            {
                v.y = jumpVelocity * 0.9f; // double jump
                airJumps--;
                lastJumpPressTime = -1f;
                Game.I.PlaySfx("jump");
            }

            // Jetpack: hold jump while falling.
            Thrusting = ability == Ability.Jetpack && inputEnabled && !Grounded && Controls.JumpHeld() && v.y <= 0.5f && JetFuel > 0f;
            if (Thrusting)
            {
                v.y = Mathf.MoveTowards(v.y, 4f, 70f * dt);
                JetFuel = Mathf.Max(0f, JetFuel - dt);
            }
            if (flame) flame.enabled = Thrusting && Time.frameCount % 4 != 0;

            // Short hop: letting go of jump early cuts the rise.
            if (!Grounded && v.y > 0f && !Controls.JumpHeld() && !Thrusting) v.y *= 0.5f;
            if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
            rb.linearVelocity = v;

            if (Grounded && !wasGrounded && lastFallSpeed < -6f) Game.I.PlaySfx("land");
            wasGrounded = Grounded;
            lastFallSpeed = v.y;

            if (transform.position.y < -3f) Game.I.PlayerDied(this, "Fell into a pit");
        }

        void CheckGround()
        {
            Bounds b = body.bounds;
            hits.Clear();
            Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y - 0.05f), new Vector2(b.size.x * 0.9f, 0.1f), 0f, solidOnly, hits);
            Grounded = false;
            platform = null;
            if (rb.linearVelocity.y > 0.1f && !IsOnLift()) return; // rising from a jump: not grounded yet
            foreach (var h in hits)
            {
                if (h == body) continue;
                Grounded = true;
                var mp = h.GetComponentInParent<MovingPlatform>();
                if (mp) platform = mp;
            }
            if (Grounded) lastGroundedTime = Time.time;
        }

        // A rising lift pushes the player up, which looks like a jump to the velocity check above.
        bool IsOnLift()
        {
            foreach (var h in hits)
            {
                var mp = h.GetComponentInParent<MovingPlatform>();
                if (mp && mp.Velocity.y > 0f) return true;
            }
            return false;
        }

        void Animate()
        {
            float x = inputEnabled ? Controls.Horizontal() : 0f;
            if (x != 0f) sr.flipX = x < 0f;
            string pose = "idle";
            if (!Grounded) pose = "jump";
            else if (x != 0f)
            {
                animTime += Time.deltaTime;
                pose = ((int)(animTime / 0.12f)) % 2 == 0 ? "walk" : "idle";
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f) { Game.I.PlaySfx("step"); stepTimer = 0.24f; }
            }
            else stepTimer = 0f;
            sr.sprite = Game.I.GetSprite($"player_{pose}_{botCode}{(hasZap ? "_zap" : "")}");

            // Phase Shift: see-through and bluish, flickering in the last half second.
            if (Phasing)
            {
                bool ending = phaseUntil - Time.time < 0.5f && Time.frameCount % 6 < 3;
                sr.color = ending ? new Color(1f, 1f, 1f, 0.8f) : new Color(0.6f, 0.75f, 1f, 0.45f);
            }
            else sr.color = Color.white;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out Enemy enemy))
            {
                if (enemy.Dead || Phasing) return;
                // Landing on top of a spark squashes it (and bounces you). Touching it any other way hurts.
                bool stomp = rb.linearVelocity.y < 0f && transform.position.y > other.transform.position.y + 0.3f;
                if (stomp)
                {
                    enemy.Die("Stomped");
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity * 0.7f);
                }
                else Game.I.PlayerDied(this, "Spark enemy");
            }
            else if (other.TryGetComponent(out Hazard hazard)) { if (!Phasing) Game.I.PlayerDied(this, hazard.label); }
            else if (other.TryGetComponent(out Pickup pickup)) Game.I.Collect(pickup);
            else if (other.TryGetComponent(out PowerUp power)) Game.I.CollectPowerUp(this, power);
            else if (other.TryGetComponent(out ExitDoor door) && door.IsOpen) Game.I.LevelComplete(this);
        }

        // Still inside spikes or a spark when Phase Shift runs out? That counts as touching them.
        void OnTriggerStay2D(Collider2D other)
        {
            if (Phasing) return;
            if (other.TryGetComponent(out Hazard hazard)) Game.I.PlayerDied(this, hazard.label);
            else if (other.TryGetComponent(out Enemy enemy) && !enemy.Dead) OnTriggerEnter2D(other);
        }
    }
}
