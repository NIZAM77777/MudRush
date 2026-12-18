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
        [SerializeField] private float cruiseSpeed = 12.5f;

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

            // Pitch target is relative to the ground slope: on a climb the bike naturally sits at the slope angle,
            // and leaning forward there only unloads the rear wheel (which then spins and hops instead of driving).
            float slope = 0f;
            var contactWheel = _bike.RearWheel.IsGrounded ? _bike.RearWheel : (_bike.FrontWheel.IsGrounded ? _bike.FrontWheel : null);
            if (contactWheel != null)
            {
                Vector2 n = contactWheel.ContactNormal;
                if (n.sqrMagnitude > 0.5f) slope = Mathf.Atan2(-n.x, n.y) * Mathf.Rad2Deg;
            }
            float av = _bike.Chassis.angularVelocity; // +ve = nose rising (counter-clockwise)
            _brake = 0f;
            if (grounded)
            {
                float desired = slope + targetPitch;
                // Positive lean = lean forward = nose down. Nose too low -> negative lean (lean back) raises it.
                float error = desired - angle;
                if (Mathf.Abs(error) < 6f) error = 0f; // dead band: don't fight small pitch changes
                _lean = Mathf.Clamp(-error * leanGain, -1f, 1f);
                if (angle > 45f) _lean = 1f;           // looping over backwards: lean forward hard
                else if (angle < -35f) _lean = -1f;    // nose diving: lean back hard

                // Throttle: full until cruise, then feather. Ease off on steep climbs to avoid looping over.
                _throttle = speed < cruiseSpeed ? 1f : (speed < cruiseSpeed + 4f ? 0.6f : 0.2f);
                if (angle > 60f) { _throttle = 0f; _brake = 0.5f; } // backflipping: kill power, dab brake
            }
            else
            {
                // Airborne: align the bike with its flight path so it lands wheels-first, and coast so the
                // spinning rear wheel does not torque the chassis into a backflip. PD control on pitch error.
                Vector2 v = _bike.Chassis.linearVelocity;
                float flightAngle = v.sqrMagnitude > 1f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg : 0f;
                float desiredAir = Mathf.Clamp(flightAngle, -45f, 18f);
                float error = desiredAir - angle;
                _lean = Mathf.Clamp(-error * 0.05f + av * 0.012f, -1f, 1f);
                if (angle > 55f) _lean = 1f;
                else if (angle < -55f) _lean = -1f;
                // Light throttle keeps the engine note alive without destabilising the pitch.
                _throttle = speed < cruiseSpeed ? 0.3f : 0f;
            }

            // Stuck detection: reverse briefly then go again.
            float x = _bike.transform.position.x;
            // "Stuck" means no forward progress (under 0.25 m/s), not merely slow: a slow climb must keep the throttle on.
            bool noProgress = (x - _lastX) < 0.25f * Time.deltaTime;
            if (noProgress && grounded) _stuckTimer += Time.deltaTime; else _stuckTimer = 0f;
            _lastX = x;
            if (_stuckTimer > 1.0f && _stuckTimer < 3.0f)
            {
                // First try to drive out: full throttle, no extra lean (leaning forward unloads the rear wheel).
                _throttle = 1f;
            }
            else if (_stuckTimer >= 3.0f && _stuckTimer < 4.0f)
            {
                _throttle = 0f;
                _brake = 1f; // reverse creep to back off the obstacle
                _lean = 1f;
            }
            else if (_stuckTimer >= 4.0f)
            {
                _stuckTimer = 0f;
            }
        }
    }
}
