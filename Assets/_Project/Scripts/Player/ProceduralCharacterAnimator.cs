using UnityEngine;
using Faultline.Core;
using Faultline.Player;

namespace Faultline.Player
{
    /// <summary>
    /// Smooth procedural animations for Kestrel-04's Visual_Model child:
    /// idle breathing, run bounce + forward lean, slide crouch, jump stretch,
    /// melee twist, and timed footstep SFX.
    /// </summary>
    public class ProceduralCharacterAnimator : MonoBehaviour
    {
        private PlayerController _player;
        private Transform _visual;
        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;
        private Vector3 _baseLocalScale;
        private float _stepPhase;
        private float _stepSoundTimer;
        private float _actionTimer;
        private float _actionSpin;

        private void Start()
        {
            _player = GetComponent<PlayerController>();
            _visual = transform.Find("Visual_Model");
            if (_visual != null)
            {
                _baseLocalPos = _visual.localPosition;
                _baseLocalRot = _visual.localRotation;
                _baseLocalScale = _visual.localScale;
            }
        }

        private void Update()
        {
            if (_visual == null || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float speedNorm = Mathf.Clamp01(_player.SpeedNormalized);
            bool grounded = _player.IsGrounded;
            bool sliding = _player.IsSliding;

            _stepPhase += Time.deltaTime * Mathf.Lerp(2.2f, 12.5f, speedNorm);

            // Footstep SFX
            if (grounded && !sliding && speedNorm > 0.25f)
            {
                _stepSoundTimer -= Time.deltaTime;
                if (_stepSoundTimer <= 0f)
                {
                    _stepSoundTimer = Mathf.Lerp(0.45f, 0.26f, speedNorm);
                    ProceduralAudio.Instance?.PlayFootstep();
                }
            }

            // Procedural bob & tilt
            float bobY = grounded
                ? Mathf.Abs(Mathf.Sin(_stepPhase)) * Mathf.Lerp(0.03f, 0.14f, speedNorm)
                : 0f;
            float roll = grounded ? Mathf.Sin(_stepPhase) * 4.5f * speedNorm : 0f;
            float pitch = sliding ? 24f : (grounded ? speedNorm * 10f : 6f);

            if (_actionTimer > 0f)
            {
                _actionTimer -= Time.deltaTime;
                _actionSpin = Mathf.Lerp(0f, 32f, _actionTimer / 0.18f);
            }
            else
            {
                _actionSpin = 0f;
            }

            Vector3 targetScale = _baseLocalScale;
            if (sliding) targetScale = new Vector3(_baseLocalScale.x * 1.12f, _baseLocalScale.y * 0.72f, _baseLocalScale.z * 1.12f);
            else if (!grounded) targetScale = new Vector3(_baseLocalScale.x * 0.94f, _baseLocalScale.y * 1.08f, _baseLocalScale.z * 0.94f);

            _visual.localPosition = Vector3.Lerp(_visual.localPosition, _baseLocalPos + Vector3.up * bobY, Time.deltaTime * 16f);
            _visual.localScale = Vector3.Lerp(_visual.localScale, targetScale, Time.deltaTime * 12f);
            _visual.localRotation = Quaternion.Slerp(
                _visual.localRotation,
                _baseLocalRot * Quaternion.Euler(pitch, _actionSpin, roll),
                Time.deltaTime * 16f);
        }

        public void TriggerAttackAnim()
        {
            _actionTimer = 0.18f;
        }
    }
}
