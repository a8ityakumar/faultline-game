using UnityEngine;
using Faultline.Input;

namespace Faultline.CameraSystem
{
    /// <summary>
    /// Responsive third-person orbit camera with obstacle collision avoidance,
    /// dynamic sprint FOV kick, and trauma-based camera shake. Designed to pair with
    /// Cinemachine 3 or operate standalone during rapid prototyping.
    /// </summary>
    public class FaultlineCameraRig : MonoBehaviour
    {
        [Header("Target & Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField] private float distance = 5.2f;
        [SerializeField] private float shoulderOffset = 0.55f;
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 68f;

        [Header("Sensitivity & Feel")]
        [SerializeField] private float lookSensitivity = 1.6f;
        [SerializeField] private float followSharpness = 14f;
        [SerializeField] private float baseFov = 62f;
        [SerializeField] private float sprintFovBoost = 10f;
        [SerializeField] private LayerMask collisionLayers = ~0;

        [Header("References")]
        [SerializeField] private FaultlineInputReader input;
        [SerializeField] private Camera targetCamera;

        private float _yaw;
        private float _pitch = 16f;
        private float _trauma;
        private float _currentFov;

        public float Yaw => _yaw;
        public Vector3 ForwardFlat
        {
            get
            {
                Vector3 f = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                return f.normalized;
            }
        }

        public Vector3 RightFlat
        {
            get
            {
                Vector3 r = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;
                return r.normalized;
            }
        }

        private void Start()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            _currentFov = baseFov;
            if (target != null) _yaw = target.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (input != null)
            {
                _yaw += input.LookInput.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - input.LookInput.y * lookSensitivity, minPitch, maxPitch);
            }

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = target.position + pivotOffset;
            Vector3 desiredOffset = rot * new Vector3(shoulderOffset, 0f, -distance);
            Vector3 desiredPos = pivot + desiredOffset;

            if (Physics.SphereCast(pivot, 0.25f, desiredOffset.normalized, out RaycastHit hit, desiredOffset.magnitude, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                desiredPos = pivot + desiredOffset.normalized * Mathf.Max(1.0f, hit.distance - 0.2f);
            }

            float shakeX = 0f;
            float shakeY = 0f;
            if (_trauma > 0.001f)
            {
                float power = _trauma * _trauma;
                shakeX = (Mathf.PerlinNoise(Time.unscaledTime * 28f, 0f) * 2f - 1f) * power * 0.35f;
                shakeY = (Mathf.PerlinNoise(0f, Time.unscaledTime * 28f) * 2f - 1f) * power * 0.35f;
                _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 2.2f);
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos + transform.right * shakeX + transform.up * shakeY, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.rotation = rot;

            if (targetCamera != null)
            {
                bool sprinting = input != null && input.IsSprinting && input.MoveInput.sqrMagnitude > 0.1f;
                float targetFov = sprinting ? baseFov + sprintFovBoost : baseFov;
                _currentFov = Mathf.Lerp(_currentFov, targetFov, Time.deltaTime * 6f);
                targetCamera.fieldOfView = _currentFov;
            }
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void Configure(Transform followTarget, FaultlineInputReader inputReader, Camera cam)
        {
            target = followTarget;
            input = inputReader;
            targetCamera = cam;
        }
    }
}
