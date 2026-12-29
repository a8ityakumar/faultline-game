using UnityEngine;
using UnityEngine.SceneManagement;
using Faultline.Core;

namespace Faultline.World
{
    /// <summary>
    /// Sector extraction/transition gate. Unlocks when ALL enemies in the sector are
    /// defeated (or all Fault Anchors are stabilized), pulsing bright cyan.
    /// Walking into it loads Level 2 (ContainmentVault) or triggers final Victory.
    /// </summary>
    public class ConduitGate : MonoBehaviour
    {
        [SerializeField] private Renderer gateRenderer;
        [SerializeField] private float pulseSpeed = 3.2f;
        [SerializeField] private float enterRadius = 5.2f;
        [SerializeField] private int nextSceneBuildIndex = 1; // 1 = ContainmentVault, -1 = Final Victory

        private bool _isOpen;
        private bool _transitioned;
        private Material _runtimeMat;
        private Transform _player;

        private void Awake()
        {
            if (gateRenderer == null) gateRenderer = GetComponent<Renderer>();
            if (gateRenderer != null) _runtimeMat = gateRenderer.material;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) _player = p.transform;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged += HandleAnchorsChanged;
                GameManager.Instance.OnGateUnlocked += UnlockGate;
            }
            UpdateVisual();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnAnchorsChanged -= HandleAnchorsChanged;
                GameManager.Instance.OnGateUnlocked -= UnlockGate;
            }
        }

        private void Update()
        {
            if (_runtimeMat != null)
            {
                float pulse = 0.72f + Mathf.Sin(Time.time * pulseSpeed) * 0.28f;
                Color target = _isOpen ? FaultlinePalette.ConduitCyan : FaultlinePalette.FaultCrimson;
                _runtimeMat.color = target * pulse;
                if (_runtimeMat.HasProperty("_BaseColor")) _runtimeMat.SetColor("_BaseColor", target * pulse);
            }

            if (_isOpen && !_transitioned && _player != null)
            {
                if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
                float dist = Vector3.Distance(transform.position, _player.position);
                if (dist <= enterRadius)
                {
                    EnterGate();
                }
            }
        }

        public void ConfigureTransition(int nextBuildIndex)
        {
            nextSceneBuildIndex = nextBuildIndex;
        }

        private void HandleAnchorsChanged(int current, int required)
        {
            if (current >= required && !_isOpen)
            {
                UnlockGate();
            }
        }

        private void UnlockGate()
        {
            if (_isOpen) return;
            _isOpen = true;
            UpdateVisual();
            VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.ConduitCyan, 12f, 0.75f);
            ProceduralAudio.Instance?.PlayAnchorComplete();
        }

        private void EnterGate()
        {
            _transitioned = true;
            ProceduralAudio.Instance?.PlayAnchorComplete();

            if (nextSceneBuildIndex >= 0 && nextSceneBuildIndex < SceneManager.sceneCountInBuildSettings)
            {
                GameManager.AutoStartNextScene = true;
                Time.timeScale = 1f;
                SceneManager.LoadScene(nextSceneBuildIndex);
            }
            else
            {
                GameManager.Instance?.CompleteFinalLevel();
            }
        }

        private void UpdateVisual()
        {
            if (_runtimeMat == null) return;
            Color c = _isOpen ? FaultlinePalette.ConduitCyan : FaultlinePalette.FaultCrimson;
            _runtimeMat.color = c;
            if (_runtimeMat.HasProperty("_BaseColor")) _runtimeMat.SetColor("_BaseColor", c);
        }
    }
}
