using UnityEngine;
using Faultline.Core;
using Faultline.Input;
using Faultline.CameraSystem;

namespace Faultline.Player
{
    /// <summary>
    /// Momentum-driven third-person CharacterController for Kestrel-04.
    /// Supports coyote time, jump buffering, air control, dash velocity overrides,
    /// and clean hooks for ParkourSystem.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 6.2f;
        [SerializeField] private float sprintSpeed = 10.5f;
        [SerializeField] private float slideSpeed = 13.0f;
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float airAcceleration = 8f;
        [SerializeField] private float turnSpeed = 14f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight = 2.1f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float coyoteTime = 0.16f;
        [SerializeField] private float jumpBufferTime = 0.16f;

        [Header("References")]
        [SerializeField] private FaultlineInputReader input;
        [SerializeField] private FaultlineCameraRig cameraRig;

        private CharacterController _cc;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _isSliding;
        private bool _externalOverride;
        private Vector3 _overrideVelocity;
        private float _overrideTimer;

        public bool IsGrounded => _cc.isGrounded;
        public bool IsSliding => _isSliding;
        public Vector3 HorizontalVelocity => _horizontalVelocity;
        public float SpeedNormalized => _horizontalVelocity.magnitude / sprintSpeed;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            if (_externalOverride)
            {
                _overrideTimer -= Time.deltaTime;
                _cc.Move(_overrideVelocity * Time.deltaTime);
                if (_overrideTimer <= 0f)
                {
                    _externalOverride = false;
                }
                return;
            }

            HandleTimers();
            HandleMovement();
            HandleJumpAndGravity();

            Vector3 motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
            _cc.Move(motion * Time.deltaTime);
        }

        private void HandleTimers()
        {
            if (_cc.isGrounded)
            {
                _coyoteTimer = coyoteTime;
                if (_verticalVelocity < 0f) _verticalVelocity = -2f;
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (input != null && input.JumpPressed)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer -= Time.deltaTime;
            }
        }

        private void HandleMovement()
        {
            Vector2 move = input != null ? input.MoveInput : Vector2.zero;
            Vector3 forward = cameraRig != null ? cameraRig.ForwardFlat : Vector3.forward;
            Vector3 right = cameraRig != null ? cameraRig.RightFlat : Vector3.right;
            Vector3 desiredDir = (forward * move.y + right * move.x);
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            bool wantsSprint = input != null && input.IsSprinting && move.sqrMagnitude > 0.1f;
            _isSliding = _cc.isGrounded && input != null && input.SlideHeld && _horizontalVelocity.magnitude > 4.5f;

            float targetSpeed = _isSliding ? slideSpeed : (wantsSprint ? sprintSpeed : walkSpeed);
            Vector3 targetVel = desiredDir * targetSpeed;

            float accel = _cc.isGrounded ? (_isSliding ? 4.5f : acceleration) : airAcceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVel, accel * Time.deltaTime);

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
            }
        }

        private void HandleJumpAndGravity()
        {
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                ProceduralAudio.Instance?.PlayJump();
            }

            _verticalVelocity += gravity * Time.deltaTime;
        }

        public void ApplyVelocityOverride(Vector3 velocity, float duration)
        {
            _externalOverride = true;
            _overrideVelocity = velocity;
            _overrideTimer = duration;
        }

        public void AddVerticalImpulse(float velocityY)
        {
            _verticalVelocity = velocityY;
        }

        public void Configure(FaultlineInputReader inputReader, FaultlineCameraRig rig)
        {
            input = inputReader;
            cameraRig = rig;
        }
    }
}
