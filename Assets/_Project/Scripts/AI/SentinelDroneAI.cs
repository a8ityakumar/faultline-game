using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    /// <summary>
    /// Hovering security drone that patrols/orbits around the player and fires
    /// telegraphed crimson energy bolts from medium range.
    /// </summary>
    public class SentinelDroneAI : EnemyBase
    {
        [Header("Drone Flight")]
        [SerializeField] private float hoverHeight = 3.2f;
        [SerializeField] private float orbitDistance = 12.5f;
        [SerializeField] private float moveSpeed = 1.7f;
        [SerializeField] private float strafeSpeed = 0.45f;

        private float _orbitPhase;

        protected override void Awake()
        {
            base.Awake();
            detectionRange = 18f;
            attackRange = 14f;
            attackDamage = 4f;
            attackCooldown = 4.2f;
            _orbitPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (PlayerTarget == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing))
                return;

            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            if (dist > detectionRange) return;

            _orbitPhase += strafeSpeed * Time.deltaTime;
            Vector3 offset = new Vector3(Mathf.Cos(_orbitPhase), 0f, Mathf.Sin(_orbitPhase)) * orbitDistance;
            Vector3 desiredPos = PlayerTarget.position + offset + Vector3.up * (hoverHeight + Mathf.Sin(Time.time * 2.5f) * 0.35f);
            transform.position = Vector3.MoveTowards(transform.position, desiredPos, moveSpeed * Time.deltaTime);

            Vector3 lookDir = (PlayerTarget.position + Vector3.up * 1.1f - transform.position).normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookDir), Time.deltaTime * 6f);

            AttackTimer -= Time.deltaTime;
            if (dist <= attackRange && AttackTimer <= 0f)
            {
                AttackTimer = attackCooldown;
                FireBolt();
            }
        }

        private void FireBolt()
        {
            if (PlayerTarget == null) return;
            if (Physics.Raycast(transform.position, (PlayerTarget.position + Vector3.up * 1.0f - transform.position).normalized, out RaycastHit hit, attackRange))
            {
                if (hit.collider.TryGetComponent<HealthComponent>(out var hp) && hit.collider.CompareTag("Player"))
                {
                    hp.ApplyDamage(new DamageInfo(attackDamage, Vector3.zero, transform.position));
                }
            }
        }
    }
}
