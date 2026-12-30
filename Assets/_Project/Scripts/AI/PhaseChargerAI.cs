using UnityEngine;
using Faultline.Core;
using Faultline.Combat;

namespace Faultline.AI
{
    /// <summary>
    /// Level 2 heavy enemy archetype: slowly stalks, telegraphs a brief crouch wind-up,
    /// then lunges forward in a dodgeable Phase Charge before pausing to recover.
    /// </summary>
    public class PhaseChargerAI : EnemyBase
    {
        [SerializeField] private float stalkSpeed = 1.8f;
        [SerializeField] private float chargeSpeed = 8.5f;
        [SerializeField] private float telegraphDuration = 0.75f;
        [SerializeField] private float chargeDuration = 0.55f;
        [SerializeField] private float recoverDuration = 1.35f;

        private enum ChargerState { Stalk, Telegraph, Charge, Recover }
        private ChargerState _state = ChargerState.Stalk;
        private float _stateTimer;
        private Vector3 _chargeDir;

        protected override void Awake()
        {
            base.Awake();
            detectionRange = 20f;
            attackRange = 10f;
            attackDamage = 7f;
            attackCooldown = 3.6f;
            scoreValue = 250;
        }

        private void Update()
        {
            if (PlayerTarget == null || (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing))
                return;

            float dist = Vector3.Distance(transform.position, PlayerTarget.position);
            Vector3 toPlayer = PlayerTarget.position - transform.position;
            toPlayer.y = 0f;

            switch (_state)
            {
                case ChargerState.Stalk:
                    if (dist > detectionRange) return;
                    if (toPlayer.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * 6f);
                        transform.position = Vector3.MoveTowards(transform.position, new Vector3(PlayerTarget.position.x, transform.position.y, PlayerTarget.position.z), stalkSpeed * Time.deltaTime);
                    }
                    AttackTimer -= Time.deltaTime;
                    if (dist <= attackRange && AttackTimer <= 0f)
                    {
                        _chargeDir = toPlayer.normalized;
                        _state = ChargerState.Telegraph;
                        _stateTimer = telegraphDuration;
                        VfxBurstSystem.Instance?.SpawnImpactFlash(transform.position + Vector3.up * 1.2f, FaultlinePalette.ResonanceAmber, 1.3f, 0.25f);
                    }
                    break;

                case ChargerState.Telegraph:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f)
                    {
                        _state = ChargerState.Charge;
                        _stateTimer = chargeDuration;
                        ProceduralAudio.Instance?.PlayDash();
                    }
                    break;

                case ChargerState.Charge:
                    _stateTimer -= Time.deltaTime;
                    transform.position += _chargeDir * (chargeSpeed * Time.deltaTime);
                    if (dist <= 2.2f && PlayerTarget.TryGetComponent<HealthComponent>(out var hp))
                    {
                        hp.ApplyDamage(new DamageInfo(attackDamage, _chargeDir * 8f, transform.position));
                        _state = ChargerState.Recover;
                        _stateTimer = recoverDuration;
                        AttackTimer = attackCooldown;
                    }
                    else if (_stateTimer <= 0f)
                    {
                        _state = ChargerState.Recover;
                        _stateTimer = recoverDuration;
                        AttackTimer = attackCooldown;
                    }
                    break;

                case ChargerState.Recover:
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f) _state = ChargerState.Stalk;
                    break;
            }
        }
    }
}
