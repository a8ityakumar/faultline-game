using System;
using UnityEngine;

namespace Faultline.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Impulse;
        public readonly Vector3 SourcePosition;

        public DamageInfo(float amount, Vector3 impulse, Vector3 sourcePosition)
        {
            Amount = amount;
            Impulse = impulse;
            SourcePosition = sourcePosition;
        }
    }

    public class HealthComponent : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilitySeconds = 0.1f;
        [SerializeField] private float regenDelaySeconds = 0f;
        [SerializeField] private float regenPerSecond = 0f;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public float Normalized => maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        public bool IsDead { get; private set; }

        public event Action<float, float> OnHealthChanged;
        public event Action<DamageInfo> OnDamaged;
        public event Action OnDied;

        private float _lastHitTime = -99f;

        private void Awake()
        {
            CurrentHealth = maxHealth;
        }

        private void Update()
        {
            if (IsDead || regenPerSecond <= 0f || CurrentHealth >= maxHealth) return;
            if (Time.time - _lastHitTime >= regenDelaySeconds)
            {
                Heal(regenPerSecond * Time.deltaTime);
            }
        }

        public void ConfigurePlayerSurvivability(float hp, float invuln, float regenDelay, float regenRate)
        {
            maxHealth = hp;
            CurrentHealth = hp;
            invulnerabilitySeconds = invuln;
            regenDelaySeconds = regenDelay;
            regenPerSecond = regenRate;
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (IsDead) return;
            if (Time.time - _lastHitTime < invulnerabilitySeconds) return;

            _lastHitTime = Time.time;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - info.Amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(info);
            if (CompareTag("Player"))
            {
                Faultline.Core.ProceduralAudio.Instance?.PlayHurt();
            }

            if (CurrentHealth <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ResetHealth(float newMax = -1f)
        {
            if (newMax > 0f) maxHealth = newMax;
            IsDead = false;
            _lastHitTime = -99f;
            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
