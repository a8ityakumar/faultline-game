using UnityEngine;
using Faultline.Core;
using Faultline.Input;
using Faultline.CameraSystem;
using Faultline.Player;

namespace Faultline.Combat
{
    /// <summary>
    /// Responsive 3-hit melee combo with forward lunge, overlap hit detection,
    /// hitstop freeze frames, and camera trauma feedback.
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Melee Combo")]
        [SerializeField] private float attackRange = 2.6f;
        [SerializeField] private float attackRadius = 1.6f;
        [SerializeField] private float comboResetTime = 0.85f;
        [SerializeField] private float attackCooldown = 0.28f;
        [SerializeField] private float[] comboDamage = { 22f, 28f, 42f };

        [Header("References")]
        [SerializeField] private FaultlineInputReader input;
        [SerializeField] private FaultlineCameraRig cameraRig;

        private PlayerController _player;
        private ProceduralCharacterAnimator _anim;
        private HealthComponent _health;
        private int _comboStep;
        private float _cooldownTimer;
        private float _comboTimer;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _anim = GetComponent<ProceduralCharacterAnimator>();
            _health = GetComponent<HealthComponent>();
            _health.OnDied += HandlePlayerDeath;
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnDied -= HandlePlayerDeath;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            if (_comboTimer > 0f)
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0f) _comboStep = 0;
            }

            if (input != null && input.MeleePressed && _cooldownTimer <= 0f)
            {
                ExecuteMeleeStrike();
            }
        }

        private void ExecuteMeleeStrike()
        {
            float dmg = comboDamage[Mathf.Clamp(_comboStep, 0, comboDamage.Length - 1)];
            _cooldownTimer = attackCooldown;
            _comboTimer = comboResetTime;
            _comboStep = (_comboStep + 1) % comboDamage.Length;

            if (_player != null)
            {
                _player.ApplyVelocityOverride(transform.forward * 5.2f, 0.08f);
            }
            _anim?.TriggerAttackAnim();
            ProceduralAudio.Instance?.PlaySwing();

            Vector3 hitCenter = transform.position + transform.forward * (attackRange * 0.65f) + Vector3.up * 1.1f;
            Collider[] hits = Physics.OverlapSphere(hitCenter, attackRadius);
            bool landed = false;

            foreach (var col in hits)
            {
                if (col.transform == transform) continue;
                if (col.TryGetComponent<HealthComponent>(out var targetHp) && !col.CompareTag("Player"))
                {
                    Vector3 push = (col.transform.position - transform.position).normalized * 9f;
                    targetHp.ApplyDamage(new DamageInfo(dmg, push, transform.position));
                    landed = true;
                }
            }

            if (landed)
            {
                GameManager.Instance?.TriggerHitstop(0.04f, 0.1f);
                cameraRig?.AddTrauma(0.32f);
                VfxBurstSystem.Instance?.SpawnImpactFlash(hitCenter, FaultlinePalette.ResonanceAmber, 1.1f, 0.14f);
                ProceduralAudio.Instance?.PlayHit();
            }
        }

        private void HandlePlayerDeath()
        {
            GameManager.Instance?.TriggerPlayerDefeated();
        }

        public void Configure(FaultlineInputReader inputReader, FaultlineCameraRig rig)
        {
            input = inputReader;
            cameraRig = rig;
        }
    }
}
