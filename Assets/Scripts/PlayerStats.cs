using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    [Serializable]
    public sealed class PlayerStats
    {
        public float maxHealth = 100f, maxStamina = 100f;
        public float moveSpeed = 5f, jumpHeight = 2.5f, gravity = 20f;
        public float safeLandingSpeed = 12f, fallDamagePerSpeed = 5f;
        public float maxSilkLength = 18f, silkExtendSpeed = 4f, silkRetractSpeed = 12f;
        public float maxSwingAngle = 75f, swingAcceleration = 15f, swingDamping = 0.15f;
        public float maxSwingSpeed = 12f, staminaDrain = 8f, staminaRecovery = 15f;
        public float hazardDamage = 20f, damageCooldown = 1f;
        public float JumpSpeed => Mathf.Sqrt(2f * gravity * jumpHeight);
    }
}
