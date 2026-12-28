using UnityEngine;
using Faultline.Core;
using Faultline.Input;

namespace Faultline.World
{
    /// <summary>
    /// Sector objective obelisk. Stand inside its radius and hold Interact (or tap
    /// the mobile Stabilize button) to purge the Fault anomaly.
    /// </summary>
    public class FaultAnchor : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 4.2f;
        [SerializeField] private float stabilizeDuration = 2.6f;

        public float Progress { get; private set; }
        public bool IsStabilized { get; private set; }
        public bool IsPlayerInRange { get; private set; }

        private Transform _player;
        private FaultlineInputReader _input;

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                _player = p.transform;
                _input = p.GetComponent<FaultlineInputReader>();
            }
        }

        private void Update()
        {
            if (IsStabilized || _player == null) return;
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

            float dist = Vector3.Distance(transform.position, _player.position);
            IsPlayerInRange = dist <= interactRadius;

            if (IsPlayerInRange && (_input == null || _input.InteractHeld))
            {
                Progress += Time.deltaTime / stabilizeDuration;
                if (Progress >= 1f)
                {
                    Progress = 1f;
                    IsStabilized = true;
                    VfxBurstSystem.Instance?.SpawnShockwave(transform.position, FaultlinePalette.ResonanceAmber, 10f, 0.55f);
                    ProceduralAudio.Instance?.PlayAnchorComplete();
                    GameManager.Instance?.RegisterAnchorStabilized();
                }
            }
            else if (!IsPlayerInRange && Progress > 0f)
            {
                Progress = Mathf.Max(0f, Progress - Time.deltaTime * 0.25f);
            }
        }
    }
}
