using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    /// <summary>
    /// Level 2 high-altitude sniper unit: glides in wide figure-8 arcs and fires
    /// slower, telegraphed crimson bursts with longer cooldowns.
    /// </summary>
    public class VoidOrbiterAI : EnemyBase
    {
        [SerializeField] private float hoverHeight = 5.4f;
        [SerializeField] private float orbitRadius = 14.5f;
        [SerializeField] private float glideSpeed = 2.0f;
        private float _phase;

        protected override void Awake()
        {
            base.Awake();
            detectionRange = 24f;
            attackRange = 19f;
            attackDamage = 6f;
            attackCooldown = 4.6f;
            scoreValue = 300;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (PlayerTarget == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing))
                return;

            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            if (dist > detectionRange) return;

            _phase += Time.deltaTime * 0.4f;
            Vector3 offset = new Vector3(Mathf.Sin(_phase) * orbitRadius, 0f, Mathf.Sin(_phase * 2f) * (orbitRadius * 0.6f));
            Vector3 goal = PlayerTarget.position + offset + Vector3.up * hoverHeight;
            transform.position = Vector3.MoveTowards(transform.position, goal, glideSpeed * Time.deltaTime);

            Vector3 look = (PlayerTarget.position + Vector3.up * 1.1f - transform.position).normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 5f);

            AttackTimer -= Time.deltaTime;
            if (dist <= attackRange && AttackTimer <= 0f)
            {
                AttackTimer = attackCooldown;
                VfxBurstSystem.Instance?.SpawnImpactFlash(transform.position + transform.forward * 1.0f, FaultlinePalette.ConduitCyan, 1.0f, 0.18f);
                if (Physics.Raycast(transform.position, look, out RaycastHit hit, attackRange))
                {
                    if (hit.collider.TryGetComponent<HealthComponent>(out var hp) && hit.collider.CompareTag("Player"))
                    {
                        hp.ApplyDamage(new DamageInfo(attackDamage, Vector3.zero, transform.position));
                    }
                }
            }
        }
    }
}
