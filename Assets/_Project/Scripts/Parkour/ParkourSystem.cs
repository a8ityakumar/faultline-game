using UnityEngine;
using Faultline.Core;
using Faultline.Input;
using Faultline.Player;

namespace Faultline.Parkour
{
    /// <summary>
    /// Dying Light-inspired parkour suite: auto-vault over waist-high obstacles,
    /// ledge mantle checks, and lateral wall-running with forward impulse.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class ParkourSystem : MonoBehaviour
    {
        [Header("Detection")]
        [SerializeField] private LayerMask parkourMask = ~0;
        [SerializeField] private float vaultCheckDistance = 1.15f;
        [SerializeField] private float wallCheckDistance = 0.85f;
        [SerializeField] private float wallRunDuration = 1.35f;
        [SerializeField] private float wallRunSpeed = 11.2f;

        [Header("References")]
        [SerializeField] private FaultlineInputReader input;

        private PlayerController _player;
        private float _wallRunTimer;
        private bool _isWallRunning;
        private float _vaultCooldown;

        public bool IsWallRunning => _isWallRunning;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
                return;

            _vaultCooldown = Mathf.Max(0f, _vaultCooldown - Time.deltaTime);

            if (TryVaultOrMantle()) return;
            HandleWallRun();
        }

        private bool TryVaultOrMantle()
        {
            if (_vaultCooldown > 0f || input == null || input.MoveInput.y < 0.2f) return false;
            if (!input.JumpPressed) return false;

            Vector3 lowOrigin = transform.position + Vector3.up * 0.65f;
            Vector3 highOrigin = transform.position + Vector3.up * 1.95f;

            bool hitLow = Physics.Raycast(lowOrigin, transform.forward, out RaycastHit lowHit, vaultCheckDistance, parkourMask, QueryTriggerInteraction.Ignore);
            bool hitHigh = Physics.Raycast(highOrigin, transform.forward, vaultCheckDistance, parkourMask, QueryTriggerInteraction.Ignore);

            if (hitLow && !hitHigh)
            {
                Vector3 vaultDir = transform.forward * 7.5f + Vector3.up * 6.8f;
                _player.ApplyVelocityOverride(vaultDir, 0.22f);
                _vaultCooldown = 0.45f;
                ProceduralAudio.Instance?.PlayVault();
                return true;
            }
            return false;
        }

        private void HandleWallRun()
        {
            if (_player.IsGrounded)
            {
                _isWallRunning = false;
                _wallRunTimer = 0f;
                return;
            }

            bool hitLeft = Physics.Raycast(transform.position + Vector3.up * 1.0f, -transform.right, out RaycastHit leftHit, wallCheckDistance, parkourMask, QueryTriggerInteraction.Ignore);
            bool hitRight = Physics.Raycast(transform.position + Vector3.up * 1.0f, transform.right, out RaycastHit rightHit, wallCheckDistance, parkourMask, QueryTriggerInteraction.Ignore);

            if ((hitLeft || hitRight) && input != null && input.MoveInput.y > 0.2f && _wallRunTimer < wallRunDuration)
            {
                _isWallRunning = true;
                _wallRunTimer += Time.deltaTime;
                Vector3 wallNormal = hitLeft ? leftHit.normal : rightHit.normal;
                Vector3 along = Vector3.Cross(wallNormal, Vector3.up);
                if (Vector3.Dot(along, transform.forward) < 0f) along = -along;

                _player.ApplyVelocityOverride(along.normalized * wallRunSpeed + Vector3.up * 0.65f, 0.08f);

                if (input.JumpPressed)
                {
                    Vector3 kick = (wallNormal * 8.5f) + (transform.forward * 6.5f) + (Vector3.up * 7.8f);
                    _player.ApplyVelocityOverride(kick, 0.22f);
                    _isWallRunning = false;
                    _wallRunTimer = wallRunDuration;
                    ProceduralAudio.Instance?.PlayJump();
                }
            }
            else
            {
                _isWallRunning = false;
            }
        }

        public void Configure(FaultlineInputReader inputReader) => input = inputReader;
    }
}
