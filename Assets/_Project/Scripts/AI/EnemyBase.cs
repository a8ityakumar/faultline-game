using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    [RequireComponent(typeof(HealthComponent))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [SerializeField] protected float detectionRange = 22f;
        [SerializeField] protected float attackRange = 3f;
        [SerializeField] protected float attackCooldown = 1.6f;
        [SerializeField] protected float attackDamage = 12f;
        [SerializeField] protected int scoreValue = 150;

        protected Transform PlayerTarget;
        protected HealthComponent Health;
        protected float AttackTimer;

        protected virtual void Awake()
        {
            Health = GetComponent<HealthComponent>();
            Health.OnDied += HandleDeath;
        }

        protected virtual void Start()
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) PlayerTarget = playerObj.transform;
            GameManager.Instance?.RegisterEnemySpawned();
            if (GetComponent<ApexOverlordBossAI>() == null && GetComponent<EnemyHealthBar>() == null)
            {
                gameObject.AddComponent<EnemyHealthBar>();
            }
            if (GetComponent<ContactShadow>() == null)
            {
                var ao = gameObject.AddComponent<ContactShadow>();
                ao.SetBaseSize(GetComponent<ApexOverlordBossAI>() != null ? 4.4f : 1.7f);
            }
        }

        protected virtual void OnDestroy()
        {
            if (Health != null) Health.OnDied -= HandleDeath;
        }

        protected virtual void HandleDeath()
        {
            GameManager.Instance?.RegisterEnemyDefeated(scoreValue);
            ProceduralAudio.Instance?.PlayEnemyDefeat();
            Destroy(gameObject);
        }

        public void SetTarget(Transform target) => PlayerTarget = target;
    }
}
