using UnityEngine;

namespace Faultline.AI
{
    /// <summary>
    /// Subtle procedural hovering/banking/breathing animation for Sentinel Drones
    /// and Rift Stalkers so enemies feel alive on screen.
    /// </summary>
    public class EnemyVisualAnimator : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.14f;
        [SerializeField] private float bobFrequency = 3.2f;
        [SerializeField] private float swayDegrees = 5.5f;

        private Transform _visual;
        private Vector3 _basePos;
        private Quaternion _baseRot;
        private float _phase;

        private void Start()
        {
            _visual = transform.Find("Visual_Model");
            _phase = Random.Range(0f, Mathf.PI * 2f);
            if (_visual != null)
            {
                _basePos = _visual.localPosition;
                _baseRot = _visual.localRotation;
            }
        }

        private void Update()
        {
            if (_visual == null) return;
            float t = Time.time * bobFrequency + _phase;
            _visual.localPosition = _basePos + Vector3.up * (Mathf.Sin(t) * bobAmplitude);
            _visual.localRotation = _baseRot * Quaternion.Euler(Mathf.Sin(t * 0.7f) * swayDegrees, 0f, Mathf.Cos(t * 0.9f) * swayDegrees);
        }
    }
}
