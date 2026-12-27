using UnityEngine;
using UnityEngine.EventSystems;
using Faultline.Input;

namespace Faultline.UI
{
    /// <summary>
    /// Responsive virtual thumbstick for Android movement control.
    /// Feeds directly into FaultlineInputReader.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float radius = 64f;
        [SerializeField] private FaultlineInputReader input;

        private Vector2 _output;

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 localPos);

            Vector2 clamped = Vector2.ClampMagnitude(localPos / radius, 1f);
            _output = clamped;

            if (handle != null)
            {
                handle.anchoredPosition = clamped * radius;
            }
            input?.SetMobileMove(_output);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _output = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            input?.SetMobileMove(Vector2.zero);
        }

        public void Bind(FaultlineInputReader reader) => input = reader;

        public void ConfigureVisuals(RectTransform bg, RectTransform knob, float joyRadius = 72f)
        {
            background = bg;
            handle = knob;
            radius = joyRadius;
        }
    }
}
