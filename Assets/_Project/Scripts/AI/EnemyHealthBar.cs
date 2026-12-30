using UnityEngine;
using UnityEngine.UI;
using Faultline.Combat;
using Faultline.Core;

namespace Faultline.AI
{
    /// <summary>
    /// Lightweight billboarded world-space health bar floating above normal enemies.
    /// Hidden automatically for the final boss (which uses the full-width top Boss Bar).
    /// </summary>
    [RequireComponent(typeof(HealthComponent))]
    public class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private float heightOffset = 2.4f;
        [SerializeField] private float barWidth = 1.6f;
        [SerializeField] private float barHeight = 0.22f;

        private HealthComponent _health;
        private Transform _canvasTr;
        private Image _fillImage;
        private Camera _cam;

        private void Awake()
        {
            _health = GetComponent<HealthComponent>();
            // Skip world bar for Apex Overlord (uses Ender Dragon-style HUD bar)
            if (GetComponent<ApexOverlordBossAI>() != null)
            {
                enabled = false;
                return;
            }
            BuildBar();
        }

        private void Start()
        {
            _cam = Camera.main;
            if (_health != null)
            {
                _health.OnHealthChanged += UpdateBar;
                UpdateBar(_health.CurrentHealth, _health.MaxHealth);
            }
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnHealthChanged -= UpdateBar;
        }

        private void LateUpdate()
        {
            if (_canvasTr == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam != null)
            {
                _canvasTr.rotation = Quaternion.LookRotation(_canvasTr.position - _cam.transform.position);
            }
        }

        private void BuildBar()
        {
            GameObject cGo = new GameObject("Enemy_HP_Bar");
            cGo.transform.SetParent(transform, false);
            cGo.transform.localPosition = Vector3.up * heightOffset;

            // Compensate for parent scale so bars stay uniform
            Vector3 ps = transform.localScale;
            float invX = ps.x > 0.01f ? 1f / ps.x : 1f;
            float invY = ps.y > 0.01f ? 1f / ps.y : 1f;
            float invZ = ps.z > 0.01f ? 1f / ps.z : 1f;
            cGo.transform.localScale = new Vector3(0.01f * invX, 0.01f * invY, 0.01f * invZ);

            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = cGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(barWidth * 100f, barHeight * 100f);

            // Dark backing
            Image bg = cGo.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.1f, 0.13f, 0.88f);
            bg.raycastTarget = false;

            // Fill bar
            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(cGo.transform, false);
            RectTransform fRt = fillGo.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 1f);
            fRt.offsetMin = new Vector2(3f, 3f);
            fRt.offsetMax = new Vector2(-3f, -3f);
            _fillImage = fillGo.AddComponent<Image>();
            _fillImage.color = FaultlinePalette.FaultCrimson;
            _fillImage.raycastTarget = false;

            _canvasTr = cGo.transform;
        }

        private void UpdateBar(float current, float max)
        {
            if (_fillImage == null) return;
            float norm = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            _fillImage.rectTransform.anchorMax = new Vector2(norm, 1f);
            _fillImage.color = norm > 0.45f ? FaultlinePalette.FaultCrimson : FaultlinePalette.ResonanceAmber;
        }

        public void SetHeightOffset(float offset)
        {
            heightOffset = offset;
            if (_canvasTr != null) _canvasTr.localPosition = Vector3.up * heightOffset;
        }
    }
}
