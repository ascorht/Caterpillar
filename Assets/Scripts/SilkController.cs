using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class SilkController : MonoBehaviour
    {
        public bool Attached { get; private set; }
        public bool Retracting { get; private set; }
        public float Length { get; private set; }
        public Vector2 Anchor => anchor;
        [SerializeField] private Transform silkEmissionPoint;
        private PlayerController player;
        private Vector2 anchor;
        private Collider2D source, ignoredSource;
        private LineRenderer line;
        private bool beginRequested, held, retractHeld;

        public void Initialize(PlayerController owner)
        {
            player = owner;
            line = GetComponent<LineRenderer>(); line.positionCount = 2; line.startWidth = line.endWidth = 0.06f;
            line.material = new Material(Shader.Find("Sprites/Default")); line.startColor = line.endColor = Color.white; line.enabled = false;
        }
        private void Update()
        {
            var mouse = Mouse.current;
            held = mouse != null && mouse.leftButton.isPressed;
            retractHeld = mouse != null && mouse.rightButton.isPressed;
            if (!held)
                beginRequested = false;
            else if (!Attached && mouse.leftButton.wasPressedThisFrame)
                beginRequested = true;
        }
        private void LateUpdate()
        {
            if (line == null) return;
            line.enabled = Attached;
            if (!Attached) return;
            Vector3 emission = silkEmissionPoint != null ? silkEmissionPoint.position : transform.position;
            line.SetPosition(0, new Vector3(anchor.x, anchor.y, -0.5f));
            line.SetPosition(1, new Vector3(emission.x, emission.y, -0.5f));
        }
        private void FixedUpdate()
        {
            RestoreIgnoredWhenClear();
            if (!player.IsPlaying)
            {
                beginRequested = false;
                if (Attached) ReleaseSilk();
                return;
            }
            if (!Attached)
            {
                if (!beginRequested || retractHeld) return;
                beginRequested = false;
                if (!held || !player.Grounded || player.Stamina <= 0 || ignoredSource != null) return;
                BeginSilk();
                if (!Attached) return;
            }
            // Releasing the left button or exhausting stamina always detaches, including during retraction.
            if (!held || player.Stamina <= 0f) { ReleaseSilk(); return; }
            if (retractHeld)
            {
                Retracting = true;
                player.Body.gravityScale = 0;
                if (RetractSilk()) return;
                // An obstructed reel behaves like hanging at the current fixed length.
                if (!player.ConsumeStamina(player.Stats.staminaDrain * Time.fixedDeltaTime)) { ReleaseSilk(); return; }
                UpdateSilk();
                return;
            }
            if (Retracting)
            {
                Retracting = false;
                player.Body.gravityScale = player.Stats.gravity / Mathf.Abs(Physics2D.gravity.y);
            }
            if (!player.ConsumeStamina(player.Stats.staminaDrain * Time.fixedDeltaTime)) { ReleaseSilk(); return; }
            UpdateSilk();
        }
        private void BeginSilk()
        {
            source = player.Ground; if (source == null) return;
            anchor = player.Body.position; Length = 0.05f; Attached = true; Retracting = false;
            Physics2D.IgnoreCollision(player.Collider, source, true); ignoredSource = source;
            player.Body.linearVelocity = Vector2.zero;
        }
        private void UpdateSilk()
        {
            var stats = player.Stats; float dt = Time.fixedDeltaTime;
            if (!retractHeld) Length = Mathf.Min(stats.maxSilkLength, Length + stats.silkExtendSpeed * dt);
            Vector2 delta = player.Body.position - anchor;
            if (delta.sqrMagnitude < 0.0001f) delta = Vector2.down * 0.001f;
            Vector2 radial = delta.normalized;
            float angle = Vector2.SignedAngle(Vector2.down, radial);
            if (Mathf.Abs(angle) > stats.maxSwingAngle)
            {
                float clamped = Mathf.Clamp(angle, -stats.maxSwingAngle, stats.maxSwingAngle) * Mathf.Deg2Rad;
                radial = new Vector2(Mathf.Sin(clamped), -Mathf.Cos(clamped));
                player.Body.position = anchor + radial * Mathf.Min(delta.magnitude, Length);
            }
            Vector2 tangent = new Vector2(-radial.y, radial.x);
            Vector2 velocity = player.Body.linearVelocity;
            float tangentSpeed = Vector2.Dot(velocity, tangent);
            tangentSpeed += player.Horizontal * stats.swingAcceleration * dt;
            tangentSpeed = Mathf.Clamp(tangentSpeed * Mathf.Max(0, 1f - stats.swingDamping * dt), -stats.maxSwingSpeed, stats.maxSwingSpeed);
            if (Mathf.Abs(angle) >= stats.maxSwingAngle && Mathf.Sign(tangentSpeed) == Mathf.Sign(angle)) tangentSpeed = 0;
            float outward = Vector2.Dot(velocity, radial);
            if (delta.magnitude >= Length) { player.Body.position = anchor + radial * Length; outward = Mathf.Min(outward, !retractHeld && Length < stats.maxSilkLength ? stats.silkExtendSpeed : 0f); }
            player.Body.linearVelocity = tangent * tangentSpeed + radial * outward;
        }
        private bool RetractSilk()
        {
            Vector2 offset = player.Body.position - anchor;
            float distance = offset.magnitude;
            float nextLength = Mathf.MoveTowards(Length, 0f, player.Stats.silkRetractSpeed * Time.fixedDeltaTime);
            // Slack is reeled in before it pulls the player; length never changes faster than reel speed.
            Vector2 next = distance > nextLength && distance > 0.0001f
                ? anchor + offset / distance * nextLength : player.Body.position;
            Vector2 displacement = next - player.Body.position;
            if (displacement.sqrMagnitude > 0.000001f)
            {
                var bounds = player.Collider.bounds;
                var hits = Physics2D.BoxCastAll(bounds.center, bounds.size * 0.95f, 0, displacement.normalized, displacement.magnitude, 1 << LevelGenerator.PlatformLayer);
                foreach (var hit in hits)
                {
                    if (hit.collider != null && hit.collider != source)
                    {
                        Retracting = false;
                        player.Body.gravityScale = player.Stats.gravity / Mathf.Abs(Physics2D.gravity.y);
                        return false;
                    }
                }
            }
            Length = nextLength;
            if (displacement.sqrMagnitude > 0.000001f)
            {
                player.Body.linearVelocity = Vector2.zero;
                player.Body.position = next;
            }
            else
            {
                player.Body.gravityScale = player.Stats.gravity / Mathf.Abs(Physics2D.gravity.y);
                UpdateSilk();
            }
            if (Length < 0.02f && Vector2.Distance(next, anchor) < 0.02f)
            {
                player.Body.position = anchor + Vector2.up * 0.08f;
                ReleaseSilk();
            }
            return true;
        }
        private void ReleaseSilk() { Attached = false; Retracting = false; source = null; player.Body.gravityScale = player.Stats.gravity / Mathf.Abs(Physics2D.gravity.y); }
        private void RestoreIgnoredWhenClear()
        {
            if (ignoredSource == null) return;
            if (!Attached && !player.Collider.bounds.Intersects(ignoredSource.bounds))
            { Physics2D.IgnoreCollision(player.Collider, ignoredSource, false); ignoredSource = null; }
        }
    }
}





