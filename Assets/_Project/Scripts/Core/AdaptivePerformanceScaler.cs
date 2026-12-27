using UnityEngine;
using Faultline.Core;

namespace Faultline.Core
{
    /// <summary>
    /// Dynamically adjusts render scale on Android devices to maintain the target
    /// frame rate (60 FPS default) without thermal throttling or jarring drops.
    /// </summary>
    public class AdaptivePerformanceScaler : MonoBehaviour
    {
        [SerializeField] private float targetFps = 60f;
        [SerializeField] private float minScale = 0.72f;
        [SerializeField] private float maxScale = 1.0f;
        [SerializeField] private float sampleInterval = 1.5f;

        private int _frames;
        private float _elapsed;
        private float _currentScale = 1.0f;

        public float CurrentScale => _currentScale;

        private void Update()
        {
            _frames++;
            _elapsed += Time.unscaledDeltaTime;

            if (_elapsed < sampleInterval) return;

            float fps = _frames / _elapsed;
            _frames = 0;
            _elapsed = 0f;

            if (fps < targetFps - 6f)
            {
                _currentScale = Mathf.Max(minScale, _currentScale - 0.06f);
                ApplyScale(_currentScale);
            }
            else if (fps > targetFps - 1f && _currentScale < maxScale)
            {
                _currentScale = Mathf.Min(maxScale, _currentScale + 0.04f);
                ApplyScale(_currentScale);
            }
        }

        private void ApplyScale(float scale)
        {
            ScalableBufferManager.ResizeBuffers(scale, scale);
        }
    }
}
