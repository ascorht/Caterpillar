using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerStats stats = new PlayerStats();
        public PlayerStats Stats => stats;
        public Rigidbody2D Body { get; private set; }
        public BoxCollider2D Collider { get; private set; }
        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public bool Grounded { get; private set; }
        public Collider2D Ground { get; private set; }
        public float Horizontal { get; private set; }
        public bool IsPlaying => session != null && session.State == GameState.Playing;
        private GameSession session;
        private SilkController silk;
        private float lastDamageTime = -100f, lastVerticalSpeed;
        private bool jumpRequested;

        public void Initialize(GameSession owner)
        {
            session = owner; Body = GetComponent<Rigidbody2D>(); Collider = GetComponent<BoxCollider2D>();
            Body.gravityScale = Stats.gravity / Mathf.Abs(Physics2D.gravity.y);
            Health = Stats.maxHealth; Stamina = Stats.maxStamina;
        }
        public void SetSilk(SilkController controller) { silk = controller; }
        private void Update()
        {
            if (session.State != GameState.Playing) return;
            var keyboard = Keyboard.current;
            Horizontal = keyboard == null ? 0 : (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) jumpRequested = true;
        }
        private void FixedUpdate()
        {
            if (session.State != GameState.Playing) { Body.linearVelocity = Vector2.zero; return; }
            var bounds = Collider.bounds;
            var hit = Physics2D.BoxCast(new Vector2(bounds.center.x, bounds.min.y + 0.04f), new Vector2(bounds.size.x * 0.85f, 0.08f), 0, Vector2.down, 0.13f, 1 << LevelGenerator.PlatformLayer);
            bool nowGrounded = hit.collider != null && Body.linearVelocity.y <= 0.1f && (silk == null || !silk.Attached);
            if (nowGrounded && !Grounded) HandleLanding(-lastVerticalSpeed);
            Grounded = nowGrounded; Ground = nowGrounded ? hit.collider : null;
            if (silk == null || !silk.Attached)
            {
                Vector2 velocity = Body.linearVelocity; velocity.x = Mathf.MoveTowards(velocity.x, Horizontal * Stats.moveSpeed, (Grounded ? 40f : 4f) * Time.fixedDeltaTime);
                if (jumpRequested && Grounded) { velocity.y = Stats.JumpSpeed; Grounded = false; Ground = null; }
                Body.linearVelocity = velocity;
                if (Grounded) Stamina = Mathf.Min(Stats.maxStamina, Stamina + Stats.staminaRecovery * Time.fixedDeltaTime);
            }
            jumpRequested = false; lastVerticalSpeed = Body.linearVelocity.y;
        }
        public bool ConsumeStamina(float amount)
        {
            Stamina = Mathf.Max(0, Stamina - amount); return Stamina > 0;
        }
        private void HandleLanding(float impactSpeed)
        {
            if (impactSpeed > Stats.safeLandingSpeed) ApplyDamage((impactSpeed - Stats.safeLandingSpeed) * Stats.fallDamagePerSpeed, false);
        }
        public void ApplyDamage(float amount, bool useCooldown = true)
        {
            if (session.State != GameState.Playing || (useCooldown && Time.time - lastDamageTime < Stats.damageCooldown)) return;
            if (useCooldown) lastDamageTime = Time.time;
            Health = Mathf.Max(0, Health - amount);
            if (Health <= 0) session.Lose();
        }
    }
}

