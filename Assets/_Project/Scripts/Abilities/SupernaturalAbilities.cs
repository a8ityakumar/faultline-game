using UnityEngine;
using Faultline.Core;
using Faultline.Input;
using Faultline.Player;
using Faultline.CameraSystem;
using Faultline.Combat;
using Faultline.World;

namespace Faultline.Abilities
{
    /// <summary>
    /// Control-inspired supernatural kit:
    /// - Phase Dash (short invulnerable blink forward)
    /// - Kinetic Launch (pull nearby physics debris and hurl at enemies)
    /// - Resonance Pulse (radial shockwave stagger & damage)
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class SupernaturalAbilities : MonoBehaviour
    {
        [Header("Energy")]
        [SerializeField] private float maxEnergy = 100f;
        [SerializeField] private float regenPerSecond = 20f;

        [Header("Costs & Cooldowns")]
        [SerializeField] private float dashCost = 22f;
        [SerializeField] private float dashSpeed = 24f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float kineticCost = 30f;
        [SerializeField] private float kineticRadius = 12f;
        [SerializeField] private float kineticForce = 34f;
        [SerializeField] private float pulseCost = 45f;
        [SerializeField] private float pulseRadius = 7.5f;
        [SerializeField] private float pulseDamage = 35f;
        [SerializeField] private float skybreakCost = 28f;
        [SerializeField] private float skybreakRange = 13.5f;
        [SerializeField] private float skybreakDamage = 65f;
        [SerializeField] private float skybreakCooldown = 1.1f;

        [Header("References")]
        [SerializeField] private FaultlineInputReader input;
        [SerializeField] private FaultlineCameraRig cameraRig;

        public float Energy { get; private set; }
        public float MaxEnergy => maxEnergy;
        public float EnergyNormalized => Energy / maxEnergy;
        public bool IsHoldingDebris => _heldProp != null;

        private PlayerController _player;
        private InteractiveProp _heldProp;
        private float _dashCooldown;
        private float _pulseCooldown;
        private float _skybreakCooldown;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            Energy = maxEnergy;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            Energy = Mathf.Min(maxEnergy, Energy + regenPerSecond * Time.deltaTime);
            _dashCooldown = Mathf.Max(0f, _dashCooldown - Time.deltaTime);
            _pulseCooldown = Mathf.Max(0f, _pulseCooldown - Time.deltaTime);
            _skybreakCooldown = Mathf.Max(0f, _skybreakCooldown - Time.deltaTime);

            if (_heldProp != null)
            {
                Vector3 holdPos = transform.position + transform.forward * 2.1f + Vector3.up * 1.9f;
                _heldProp.MoveToward(holdPos, 18f);
            }

            if (input == null) return;

            if (input.DashPressed) TryPhaseDash();
            if (input.KineticPressed) TryKineticLaunch();
            if (input.PulsePressed) TryResonancePulse();
            if (input.SkybreakPressed) TrySkybreakAntiAir();
        }

        public void TryPhaseDash()
        {
            if (_dashCooldown > 0f || Energy < dashCost) return;
            Energy -= dashCost;
            _dashCooldown = 0.45f;

            Vector3 dir = cameraRig != null && input != null && input.MoveInput.sqrMagnitude > 0.1f
                ? (cameraRig.ForwardFlat * input.MoveInput.y + cameraRig.RightFlat * input.MoveInput.x).normalized
                : transform.forward;

            _player.ApplyVelocityOverride(dir * dashSpeed, dashDuration);
            cameraRig?.AddTrauma(0.28f);
            VfxBurstSystem.Instance?.SpawnImpactFlash(transform.position + Vector3.up * 1.0f, FaultlinePalette.ConduitCyan, 1.4f, 0.2f);
            ProceduralAudio.Instance?.PlayDash();
        }

        public void TryKineticLaunch()
        {
            if (_heldProp != null)
            {
                Vector3 launchDir = cameraRig != null ? cameraRig.transform.forward : transform.forward;
                _heldProp.Launch(launchDir.normalized * kineticForce);
                _heldProp = null;
                cameraRig?.AddTrauma(0.42f);
                ProceduralAudio.Instance?.PlayKineticLaunch();
                return;
            }

            if (Energy < kineticCost) return;

            Collider[] hits = Physics.OverlapSphere(transform.position, kineticRadius);
            InteractiveProp closest = null;
            float bestDist = float.MaxValue;
            foreach (var col in hits)
            {
                var prop = col.GetComponent<InteractiveProp>();
                if (prop == null) continue;
                float d = Vector3.Distance(transform.position, prop.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = prop;
                }
            }

            if (closest != null)
            {
                Energy -= kineticCost;
                _heldProp = closest;
                _heldProp.BeginTelekinesis();
                ProceduralAudio.Instance?.PlayJump();
            }
        }

        public void TryResonancePulse()
        {
            if (_pulseCooldown > 0f || Energy < pulseCost) return;
            Energy -= pulseCost;
            _pulseCooldown = 1.8f;

            Collider[] hits = Physics.OverlapSphere(transform.position + Vector3.up * 1f, pulseRadius);
            foreach (var col in hits)
            {
                if (col.transform == transform) continue;
                if (col.TryGetComponent<HealthComponent>(out var hp) && !col.CompareTag("Player"))
                {
                    Vector3 push = (col.transform.position - transform.position).normalized;
                    hp.ApplyDamage(new DamageInfo(pulseDamage, push * 14f, transform.position));
                }
                if (col.TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
                {
                    rb.AddExplosionForce(18f, transform.position, pulseRadius, 0.8f, ForceMode.Impulse);
                }
            }

            cameraRig?.AddTrauma(0.65f);
            VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.ConduitCyan, pulseRadius, 0.38f);
            GameManager.Instance?.TriggerHitstop(0.05f, 0.1f);
            ProceduralAudio.Instance?.PlayResonancePulse();
        }

        /// <summary>
        /// Anti-air special attack: auto-locks onto the nearest flying enemy
        /// (Sentinel Drone or Void Orbiter) within 30m and strikes it with a homing EMP bolt.
        /// </summary>
        public void TrySkybreakAntiAir()
        {
            if (_skybreakCooldown > 0f || Energy < skybreakCost) return;

            HealthComponent bestFlyer = null;
            float bestFlyerDist = skybreakRange;
            HealthComponent bestFallback = null;
            float bestFallbackDist = skybreakRange * 0.8f;

            foreach (var col in Physics.OverlapSphere(transform.position + Vector3.up * 2f, skybreakRange))
            {
                if (col.transform == transform || col.CompareTag("Player")) continue;
                if (!col.TryGetComponent<HealthComponent>(out var hp) || hp.IsDead) continue;

                float d = Vector3.Distance(transform.position, col.transform.position);
                bool isFlying = col.GetComponent<Faultline.AI.SentinelDroneAI>() != null
                             || col.GetComponent<Faultline.AI.VoidOrbiterAI>() != null
                             || (col.transform.position.y - transform.position.y) > 2.2f;

                if (isFlying && d < bestFlyerDist)
                {
                    bestFlyerDist = d;
                    bestFlyer = hp;
                }
                else if (d < bestFallbackDist)
                {
                    bestFallbackDist = d;
                    bestFallback = hp;
                }
            }

            HealthComponent target = bestFlyer ?? bestFallback;
            if (target == null)
            {
                // Subtle feedback pulse showing no target is inside Skybreak's 13.5m range
                VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.BrutalistSlate, 3.0f, 0.22f);
                return;
            }

            Energy -= skybreakCost;
            _skybreakCooldown = skybreakCooldown;

            Vector3 startPos = transform.position + Vector3.up * 1.8f;
            Vector3 hitPos = target.transform.position;
            target.ApplyDamage(new DamageInfo(skybreakDamage, (hitPos - startPos).normalized * 6f, transform.position));

            // Visual EMP arc segments + aerial shockwave
            SpawnSkybreakBeam(startPos, hitPos);
            VfxBurstSystem.Instance?.SpawnImpactFlash(hitPos, FaultlinePalette.ConduitCyan, 2.2f, 0.25f);
            VfxBurstSystem.Instance?.SpawnShockwave(hitPos, FaultlinePalette.ResonanceAmber, 3.2f, 0.3f);
            cameraRig?.AddTrauma(0.35f);
            GameManager.Instance?.TriggerHitstop(0.035f, 0.14f);
            ProceduralAudio.Instance?.PlayKineticLaunch();
        }

        private static void SpawnSkybreakBeam(Vector3 from, Vector3 to)
        {
            const int segments = 4;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)(segments + 1);
                Vector3 p = Vector3.Lerp(from, to, t);
                VfxBurstSystem.Instance?.SpawnImpactFlash(p, FaultlinePalette.ConduitCyan, 0.55f, 0.16f);
            }
        }

        public void Configure(FaultlineInputReader inputReader, FaultlineCameraRig rig)
        {
            input = inputReader;
            cameraRig = rig;
        }
    }
}
