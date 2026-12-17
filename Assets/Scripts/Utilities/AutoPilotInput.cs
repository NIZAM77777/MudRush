using MudRider.Bike;
using MudRider.Input;
using UnityEngine;

namespace MudRider.Utilities
{
    /// <summary>
    /// Scripted rider used by the QA level validator and demo mode: holds the throttle, keeps the bike
    /// level in the air, backs off on steep drops and recovers wheelies. Not used by players.
    /// </summary>
    public class AutoPilotInput : MonoBehaviour, IBikeInput
    {
        [SerializeField] private float targetPitch = 4f;
        [SerializeField] private float leanGain = 0.06f;
        [SerializeField] private float cruiseSpeed = 11f;

        private BikeController _bike;
        private float _throttle;
        private float _brake;
        private float _lean;
        private float _stuckTimer;
        private float _lastX;

        public bool Enabled { get; set; } = true;
        public float Throttle => Enabled ? _throttle : 0f;
        public float Brake => Enabled ? _brake : 0f;
        public float Lean => Enabled ? _lean : 0f;
        public bool AnyInput => Enabled && (_throttle > 0.01f || _brake > 0.01f || Mathf.Abs(_lean) > 0.01f);

        public void Attach(BikeController bike)
        {
            _bike = bike;
            _lastX = bike != null ? bike.transform.position.x : 0f;
        }

        private void Update()
        {
            if (_bike == null || !Enabled)
            {
                _throttle = _brake = _lean = 0f;
                return;
            }

            float angle = MathUtil.NormalizeAngle(_bike.Chassis.rotation);
            float speed = _bike.ForwardSpeed;
            bool grounded = _bike.IsGrounded;

            // Keep the nose slightly up when grounded, level when airborne.
            float desired = grounded ? targetPitch : 2f;
            // Positive lean = lean forward = nose down. Nose too low -> negative lean (lean back) raises it.
            float error = desired - angle;
            _lean = Mathf.Clamp(-error * leanGain, -1f, 1f);
            if (angle > 45f) _lean = 1f;           // looping over backwards: lean forward hard
            else if (angle < -35f) _lean = -1f;    // nose diving: lean back hard

            // Throttle management.
            _throttle = speed < cruiseSpeed ? 1f : (speed < cruiseSpeed + 4f ? 0.6f : 0.2f);
            _brake = 0f;
            if (!grounded && speed > cruiseSpeed + 6f) _throttle = 0f;
            if (angle > 60f && grounded) { _throttle = 0f; _brake = 0.5f; }

            // Stuck detection: reverse briefly then go again.
            float x = _bike.transform.position.x;
            if (Mathf.Abs(x - _lastX) < 0.05f && grounded) _stuckTimer += Time.deltaTime; else _stuckTimer = 0f;
            _lastX = x;
            if (_stuckTimer > 1.2f && _stuckTimer < 2.2f)
            {
                _throttle = 0f;
                _brake = 1f; // reverse creep
                _lean = 1f;
            }
            else if (_stuckTimer >= 2.2f)
            {
                _stuckTimer = 0f;
            }
        }
    }
}
