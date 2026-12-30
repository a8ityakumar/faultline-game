using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    /// <summary>
    /// Level 3 Final Boss: APEX OVERLORD.
    /// Stands dormant atop the elevated parkour arena until the player climbs up,
    /// then alternates between slow pursuit, jumpable Shockwave Slams, and telegraphed bolts.
    /// </summary>
    public class ApexOverlordBossAI : EnemyBase
    {
        [SerializeField] private float wakeDistance = 21f;
        [SerializeField] private float moveSpeed = 1.95f;
        [SerializeField] private float slamCooldown = 5.0f;
        [SerializeField] private float slamRadius = 9.0f;
        [SerializeField] private float slamDamage = 10f;

        private float _slamTimer = 3.0f;
        private bool _awake;

        public float HealthNormalized => Health != null ? Health.Normalized : 0f;
        public bool IsAwake => _awake;

        protected override void Awake()
        {
            base.Awake();
            detectionRange = 26f;
            attackRange = 18f;
            attackDamage = 7f;
            attackCooldown = 3.8f;
            scoreValue = 2000;
            Health.ResetHealth(1680f); // +300% health increase (420 -> 1,680 HP)
        }

        public float CurrentHealth => Health != null ? Health.CurrentHealth : 0f;
        public float MaxHealth => Health != null ? Health.MaxHealth : 1680f;

        private void Update()
        {
            if (PlayerTarget == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing))
                return;

            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            if (!_awake)
            {
                if (dist <= wakeDistance && Mathf.Abs(PlayerTarget.position.y - transform.position.y) < 5.5f)
                {
                    _awake = true;
                    VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.FaultCrimson, 12f, 0.7f);
                    ProceduralAudio.Instance?.PlayResonancePulse();
                }
                return;
            }

            Vector3 flatTarget = new Vector3(PlayerTarget.position.x, transform.position.y, PlayerTarget.position.z);
            Vector3 dir = (flatTarget - transform.position);
            if (dir.sqrMagnitude > 0.04f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 4f);
                if (dir.magnitude > 4.2f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, flatTarget, moveSpeed * Time.deltaTime);
                }
            }

            _slamTimer -= Time.deltaTime;
            if (_slamTimer <= 0f && dist <= slamRadius + 3f)
            {
                _slamTimer = slamCooldown;
                PerformShockwaveSlam();
            }

            AttackTimer -= Time.deltaTime;
            if (AttackTimer <= 0f && dist <= attackRange)
            {
                AttackTimer = attackCooldown;
                if (PlayerTarget.TryGetComponent<HealthComponent>(out var hp))
                {
                    VfxBurstSystem.Instance?.SpawnImpactFlash(transform.position + Vector3.up * 2.6f, FaultlinePalette.ResonanceAmber, 1.8f, 0.25f);
                    hp.ApplyDamage(new DamageInfo(attackDamage, dir.normalized * 6f, transform.position));
                }
            }
        }

        private void PerformShockwaveSlam()
        {
            VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.FaultCrimson, slamRadius, 0.6f);
            ProceduralAudio.Instance?.PlayResonancePulse();
            if (PlayerTarget == null) return;
            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            bool playerLow = PlayerTarget.position.y < transform.position.y + 1.8f;
            if (dist <= slamRadius && playerLow && PlayerTarget.TryGetComponent<HealthComponent>(out var hp))
            {
                Vector3 push = (PlayerTarget.position - transform.position).normalized * 9f;
                hp.ApplyDamage(new DamageInfo(slamDamage, push, transform.position));
            }
        }

        protected override void HandleDeath()
        {
            VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.ConduitCyan, 16f, 0.85f);
            ProceduralAudio.Instance?.PlayAnchorComplete();
            base.HandleDeath();
            GameManager.Instance?.CompleteFinalLevel();
        }
    }
}
