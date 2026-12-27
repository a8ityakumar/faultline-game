using UnityEngine;

namespace Faultline.World
{
    /// <summary>
    /// Subtle levitation + slow axial drift for fractured brutalist monoliths and anchor cores.
    /// </summary>
    public class AnomalyFloat : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.35f;
        [SerializeField] private float frequency = 1.1f;
        [SerializeField] private Vector3 rotationSpeed = new Vector3(0f, 12f, 0f);

        private Vector3 _origin;
        private float _phase;

        private void Awake()
        {
            _origin = transform.position;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            float y = Mathf.Sin(Time.time * frequency + _phase) * amplitude;
            transform.position = _origin + Vector3.up * y;
            transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
        }
    }
}
