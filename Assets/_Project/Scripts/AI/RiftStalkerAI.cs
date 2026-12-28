using UnityEngine;
using UnityEngine.AI;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    /// <summary>
    /// Aggressive melee anomaly entity. Uses NavMeshAgent when a baked NavMesh is
    /// present, and seamlessly falls back to direct steering for rapid greybox scenes.
    /// </summary>
    public class RiftStalkerAI : EnemyBase
    {
        [SerializeField] private float chaseSpeed = 2.0f;
        private NavMeshAgent _agent;

        protected override void Awake()
        {
            base.Awake();
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null) _agent.speed = chaseSpeed;
            detectionRange = 16f;
            attackRange = 2.1f;
            attackDamage = 5f;
            attackCooldown = 2.8f;
        }

        private void Update()
        {
            if (PlayerTarget == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing))
                return;

            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            if (dist > detectionRange) return;

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.SetDestination(PlayerTarget.position);
            }
            else
            {
                Vector3 targetPos = new Vector3(PlayerTarget.position.x, transform.position.y, PlayerTarget.position.z);
                transform.position = Vector3.MoveTowards(transform.position, targetPos, chaseSpeed * Time.deltaTime);
                Vector3 dir = (targetPos - transform.position).normalized;
                if (dir.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
                }
            }

            AttackTimer -= Time.deltaTime;
            if (dist <= attackRange && AttackTimer <= 0f)
            {
                AttackTimer = attackCooldown;
                if (PlayerTarget.TryGetComponent<HealthComponent>(out var hp))
                {
                    Vector3 push = (PlayerTarget.position - transform.position).normalized * 6f;
                    hp.ApplyDamage(new DamageInfo(attackDamage, push, transform.position));
                }
            }
        }
    }
}
