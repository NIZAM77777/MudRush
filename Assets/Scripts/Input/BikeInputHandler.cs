using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MudRider.Input
{
    /// <summary>
    /// Combines on-screen touch buttons with keyboard input (for the editor and desktop testing).
    /// Touch buttons call the Set* methods while they are held.
    /// </summary>
    public class BikeInputHandler : MonoBehaviour, IBikeInput
    {
        [SerializeField] private bool keyboardEnabled = true;
        [SerializeField] private float leanSmoothing = 18f;

        private bool _touchThrottle;
        private bool _touchBrake;
        private bool _touchLeanBack;
        private bool _touchLeanForward;
        private float _smoothedLean;

        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float Lean => _smoothedLean;
        public bool Enabled { get; set; } = true;

        /// <summary>Raw lean before smoothing, used by visuals.</summary>
        public float RawLean { get; private set; }

        public bool AnyInputHeld => Throttle > 0.01f || Brake > 0.01f || Mathf.Abs(RawLean) > 0.01f;

        public void SetThrottle(bool held) => _touchThrottle = held;
        public void SetBrake(bool held) => _touchBrake = held;
        public void SetLeanBack(bool held) => _touchLeanBack = held;
        public void SetLeanForward(bool held) => _touchLeanForward = held;

        public void ClearAll()
        {
            _touchThrottle = _touchBrake = _touchLeanBack = _touchLeanForward = false;
            Throttle = Brake = RawLean = _smoothedLean = 0f;
        }

        private void Update()
        {
            if (!Enabled)
            {
                Throttle = Brake = RawLean = 0f;
                _smoothedLean = Mathf.Lerp(_smoothedLean, 0f, Time.deltaTime * leanSmoothing);
                return;
            }

            bool throttle = _touchThrottle;
            bool brake = _touchBrake;
            bool leanBack = _touchLeanBack;
            bool leanForward = _touchLeanForward;

            if (keyboardEnabled)
            {
                ReadKeyboard(ref throttle, ref brake, ref leanBack, ref leanForward);
            }

            Throttle = throttle ? 1f : 0f;
            Brake = brake ? 1f : 0f;
            RawLean = (leanForward ? 1f : 0f) - (leanBack ? 1f : 0f);
            _smoothedLean = Mathf.Lerp(_smoothedLean, RawLean, Time.deltaTime * leanSmoothing);
        }

        private static void ReadKeyboard(ref bool throttle, ref bool brake, ref bool leanBack, ref bool leanForward)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle = true;
            if (kb.leftArrowKey.isPressed || kb.sKey.isPressed || kb.downArrowKey.isPressed) brake = true;
            if (kb.qKey.isPressed || kb.commaKey.isPressed) leanBack = true;
            if (kb.eKey.isPressed || kb.periodKey.isPressed) leanForward = true;
            if (kb.aKey.isPressed) leanBack = true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKey(KeyCode.RightArrow) || UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.W)) throttle = true;
            if (UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.S)) brake = true;
            if (UnityEngine.Input.GetKey(KeyCode.Q) || UnityEngine.Input.GetKey(KeyCode.A)) leanBack = true;
            if (UnityEngine.Input.GetKey(KeyCode.E)) leanForward = true;
#endif
        }
    }
}
