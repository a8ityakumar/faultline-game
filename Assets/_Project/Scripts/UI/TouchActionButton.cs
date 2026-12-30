using UnityEngine;
using UnityEngine.EventSystems;
using Faultline.Input;

namespace Faultline.UI
{
    public enum TouchActionType
    {
        Jump,
        Slide,
        Melee,
        Dash,
        Kinetic,
        Pulse,
        Skybreak,
        Interact,
        Sprint
    }

    /// <summary>
    /// Multi-touch safe pointer button bridge that feeds tap and hold actions
    /// straight into FaultlineInputReader.
    /// </summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private FaultlineInputReader input;
        [SerializeField] private TouchActionType action;

        public void Bind(FaultlineInputReader reader, TouchActionType actionType)
        {
            input = reader;
            action = actionType;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (input == null) return;
            switch (action)
            {
                case TouchActionType.Jump: input.QueueJump(); break;
                case TouchActionType.Melee: input.QueueMelee(); break;
                case TouchActionType.Dash: input.QueueDash(); break;
                case TouchActionType.Kinetic: input.QueueKinetic(); break;
                case TouchActionType.Pulse: input.QueuePulse(); break;
                case TouchActionType.Skybreak: input.QueueSkybreak(); break;
                case TouchActionType.Slide: input.SetMobileSlide(true); break;
                case TouchActionType.Interact: input.SetMobileInteract(true); break;
                case TouchActionType.Sprint: input.SetMobileSprint(true); break;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (input == null) return;
            switch (action)
            {
                case TouchActionType.Slide: input.SetMobileSlide(false); break;
                case TouchActionType.Interact: input.SetMobileInteract(false); break;
                case TouchActionType.Sprint: input.SetMobileSprint(false); break;
            }
        }
    }
}
