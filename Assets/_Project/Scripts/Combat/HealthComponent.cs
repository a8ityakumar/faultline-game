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

        public void ApplyDamage(DamageInfo info)
        {
            if (IsDead) return;
            if (Time.time - _lastHitTime < invulnerabilitySeconds) return;

            _lastHitTime = Time.time;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - info.Amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke(info);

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
