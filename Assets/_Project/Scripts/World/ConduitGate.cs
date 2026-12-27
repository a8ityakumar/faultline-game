using UnityEngine;
using Faultline.Core;

namespace Faultline.World
{
    /// <summary>
    /// Sector extraction gate that shifts from crimson locked state to cyan active state
    /// once all Fault Anchors are stabilized.
    /// </summary>
    public class ConduitGate : MonoBehaviour
    {
        [SerializeField] private Renderer gateRenderer;
        [SerializeField] private float pulseSpeed = 2.8f;

        private bool _isOpen;
        private Material _runtimeMat;

        private void Awake()
        {
            if (gateRenderer == null) gateRenderer = GetComponent<Renderer>();
            if (gateRenderer != null) _runtimeMat = gateRenderer.material;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged += HandleAnchorsChanged;
            }
            UpdateVisual();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged -= HandleAnchorsChanged;
            }
        }

        private void Update()
        {
            if (_runtimeMat == null) return;
            float pulse = 0.75f + Mathf.Sin(Time.time * pulseSpeed) * 0.25f;
            Color target = _isOpen ? FaultlinePalette.ConduitCyan : FaultlinePalette.FaultCrimson;
            _runtimeMat.color = target * pulse;
        }

        private void HandleAnchorsChanged(int current, int required)
        {
            if (current >= required && !_isOpen)
            {
                _isOpen = true;
                UpdateVisual();
            }
        }

        private void UpdateVisual()
        {
            if (_runtimeMat == null) return;
            _runtimeMat.color = _isOpen ? FaultlinePalette.ConduitCyan : FaultlinePalette.FaultCrimson;
        }
    }
}
