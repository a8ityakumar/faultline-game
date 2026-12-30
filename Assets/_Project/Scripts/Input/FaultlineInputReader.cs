using UnityEngine;
using UnityEngine.InputSystem;

namespace Faultline.Input
{
    /// <summary>
    /// Unified input bridge supporting Unity Input System (desktop WASD/Mouse/Gamepad)
    /// and Android touch controls (virtual joystick, drag camera, action buttons).
    /// </summary>
    public class FaultlineInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool IsSprinting { get; private set; }

        public bool JumpPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool MeleePressed { get; private set; }
        public bool KineticPressed { get; private set; }
        public bool PulsePressed { get; private set; }
        public bool SkybreakPressed { get; private set; }
        public bool SlideHeld { get; private set; }
        public bool InteractHeld { get; private set; }

        private Vector2 _mobileMove;
        private Vector2 _mobileLook;
        private bool _mobileSprint;
        private bool _mobileJumpQueued;
        private bool _mobileDashQueued;
        private bool _mobileMeleeQueued;
        private bool _mobileKineticQueued;
        private bool _mobilePulseQueued;
        private bool _mobileSkybreakQueued;
        private bool _mobileSlide;
        private bool _mobileInteract;

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            Vector2 kbMove = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbMove.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbMove.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbMove.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbMove.x -= 1f;
            }
            if (kbMove.sqrMagnitude > 1f) kbMove.Normalize();

            MoveInput = _mobileMove.sqrMagnitude > 0.01f ? _mobileMove : kbMove;

            Vector2 mouseLook = Vector2.zero;
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                mouseLook = mouse.delta.ReadValue() * 0.12f;
            }
            LookInput = _mobileLook + mouseLook;
            _mobileLook = Vector2.zero;

            IsSprinting = _mobileSprint || (kb != null && kb.leftShiftKey.isPressed);
            SlideHeld = _mobileSlide || (kb != null && (kb.cKey.isPressed || kb.leftCtrlKey.isPressed));
            InteractHeld = _mobileInteract || (kb != null && kb.eKey.isPressed);

            JumpPressed = _mobileJumpQueued || (kb != null && kb.spaceKey.wasPressedThisFrame);
            DashPressed = _mobileDashQueued || (kb != null && kb.qKey.wasPressedThisFrame);
            MeleePressed = _mobileMeleeQueued || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            KineticPressed = _mobileKineticQueued || (mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame);
            PulsePressed = _mobilePulseQueued || (kb != null && kb.rKey.wasPressedThisFrame);
            SkybreakPressed = _mobileSkybreakQueued || (kb != null && kb.gKey.wasPressedThisFrame);

            _mobileJumpQueued = false;
            _mobileDashQueued = false;
            _mobileMeleeQueued = false;
            _mobileKineticQueued = false;
            _mobilePulseQueued = false;
            _mobileSkybreakQueued = false;
        }

        // Mobile UI callbacks
        public void SetMobileMove(Vector2 value) => _mobileMove = Vector2.ClampMagnitude(value, 1f);
        public void AddMobileLook(Vector2 delta) => _mobileLook += delta;
        public void SetMobileSprint(bool held) => _mobileSprint = held;
        public void SetMobileSlide(bool held) => _mobileSlide = held;
        public void SetMobileInteract(bool held) => _mobileInteract = held;
        public void QueueJump() => _mobileJumpQueued = true;
        public void QueueDash() => _mobileDashQueued = true;
        public void QueueMelee() => _mobileMeleeQueued = true;
        public void QueueKinetic() => _mobileKineticQueued = true;
        public void QueuePulse() => _mobilePulseQueued = true;
        public void QueueSkybreak() => _mobileSkybreakQueued = true;
    }
}
