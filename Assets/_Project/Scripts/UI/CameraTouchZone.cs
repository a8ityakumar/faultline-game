using UnityEngine;
using UnityEngine.EventSystems;
using Faultline.Input;

namespace Faultline.UI
{
    /// <summary>
    /// Right-screen touch drag zone for smooth third-person camera orbit on Android.
    /// </summary>
    public class CameraTouchZone : MonoBehaviour, IDragHandler
    {
        [SerializeField] private float sensitivity = 0.25f;
        [SerializeField] private FaultlineInputReader input;

        public void OnDrag(PointerEventData eventData)
        {
            input?.AddMobileLook(eventData.delta * sensitivity);
        }

        public void Bind(FaultlineInputReader reader) => input = reader;
    }
}
