using UnityEngine;
using Faultline.Combat;

namespace Faultline.World
{
    /// <summary>
    /// Physics-driven debris/core cube that Kestrel-04 can lift and hurl via Kinetic Launch.
    /// Deals velocity-scaled impact damage to enemies on collision.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class InteractiveProp : MonoBehaviour
    {
        [SerializeField] private float baseImpactDamage = 45f;
        [SerializeField] private float lethalSpeedThreshold = 8f;

        private Rigidbody _rb;
        private bool _isLaunched;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
        }

        public void BeginTelekinesis()
        {
            _isLaunched = false;
            _rb.useGravity = false;
            _rb.linearDamping = 6f;
        }

        public void MoveToward(Vector3 worldPos, float followSpeed)
        {
            Vector3 toTarget = worldPos - transform.position;
            _rb.linearVelocity = toTarget * followSpeed;
            _rb.angularVelocity = new Vector3(1.5f, 2.2f, 0.8f);
        }

        public void Launch(Vector3 velocity)
        {
            _rb.useGravity = true;
            _rb.linearDamping = 0.05f;
            _rb.linearVelocity = velocity;
            _isLaunched = true;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_isLaunched) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed >= lethalSpeedThreshold && collision.collider.TryGetComponent<HealthComponent>(out var hp))
            {
                if (!collision.collider.CompareTag("Player"))
                {
                    hp.ApplyDamage(new DamageInfo(baseImpactDamage, collision.relativeVelocity * 0.4f, transform.position));
                }
            }

            if (speed < 3f) _isLaunched = false;
        }
    }
}
