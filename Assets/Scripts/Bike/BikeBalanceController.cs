using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Lean control. On the ground, leaning shifts weight (wheelies, nose-downs). In the air it
    /// rotates the bike more freely, with a gentle auto-level when the player lets go and a hard
    /// angular velocity cap so the bike never spins out of control.
    /// </summary>
    public class BikeBalanceController : MonoBehaviour
    {
        private Rigidbody2D _chassis;
        private BikeRuntimeStats _stats;

        [Tooltip("Extra damping applied to chassis rotation while both wheels are grounded.")]
        [SerializeField] private float groundedAngularDamping = 2.5f;
        [SerializeField] private float airborneAngularDamping = 0.35f;
        [Tooltip("Target pitch in degrees the bike levels towards in the air (slightly nose-up lands better).")]
        [SerializeField] private float airTargetAngle = 8f;
        [Tooltip("Maximum lean input torque multiplier while a wheelie is already steep, to stop loop-outs.")]
        [SerializeField] private float wheelieLimitAngle = 55f;

        public float Lean { get; private set; }
        public bool AirControlActive { get; private set; }

        public void Configure(Rigidbody2D chassis, BikeRuntimeStats stats)
        {
            _chassis = chassis;
            _stats = stats;
        }

        /// <summary>Called from BikeController.FixedUpdate.</summary>
        public void Step(float leanInput, bool rearGrounded, bool frontGrounded, bool inputEnabled)
        {
            if (_chassis == null || _stats == null) return;

            Lean = inputEnabled ? Mathf.Clamp(leanInput, -1f, 1f) : 0f;
            bool grounded = rearGrounded || frontGrounded;
            bool bothGrounded = rearGrounded && frontGrounded;
            AirControlActive = !grounded;

            _chassis.angularDamping = bothGrounded ? groundedAngularDamping : airborneAngularDamping;

            float angle = MathUtil.NormalizeAngle(_chassis.rotation);
            // Positive lean = lean forward = nose down = clockwise = negative torque in Unity 2D.
            float torque = 0f;

            if (grounded)
            {
                float t = _stats.groundLeanTorque * -Lean;
                // Soften wheelie torque once the bike is already steep to avoid flipping over backwards.
                if (Lean < 0f && angle > wheelieLimitAngle * 0.6f)
                {
                    float k = Mathf.InverseLerp(wheelieLimitAngle, wheelieLimitAngle * 0.6f, angle);
                    t *= k;
                }
                torque = t;
            }
            else
            {
                torque = _stats.airControlTorque * -Lean;

                if (Mathf.Abs(Lean) < 0.05f && _stats.airAutoLevelStrength > 0f)
                {
                    // Spring towards the target angle, damped by current angular velocity.
                    float error = MathUtil.NormalizeAngle(airTargetAngle - angle);
                    float spring = error * 0.9f - _chassis.angularVelocity * 0.25f;
                    torque += spring * _stats.airAutoLevelStrength * _chassis.mass * 0.12f;
                }
            }

            if (Mathf.Abs(torque) > 0.001f)
            {
                _chassis.AddTorque(torque, ForceMode2D.Force);
            }

            float maxAv = _stats.maxAngularVelocity;
            if (Mathf.Abs(_chassis.angularVelocity) > maxAv)
            {
                _chassis.angularVelocity = Mathf.Sign(_chassis.angularVelocity) * maxAv;
            }
        }
    }
}
