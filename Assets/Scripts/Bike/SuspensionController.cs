using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Reads suspension travel for both wheels (for visuals and landing detection) and lets the
    /// frequency/damping be tuned at runtime.
    /// </summary>
    public class SuspensionController : MonoBehaviour
    {
        [Tooltip("Approximate usable suspension travel in metres, used to normalise compression.")]
        [SerializeField] private float travel = 0.28f;

        private Rigidbody2D _chassis;
        private WheelController _front;
        private WheelController _rear;
        private float _prevFront;
        private float _prevRear;

        /// <summary>0 = fully extended, 1 = fully compressed.</summary>
        public float FrontCompression { get; private set; }
        public float RearCompression { get; private set; }
        public float FrontCompressionVelocity { get; private set; }
        public float RearCompressionVelocity { get; private set; }
        public float MaxCompressionVelocity => Mathf.Max(FrontCompressionVelocity, RearCompressionVelocity);

        public void Configure(Rigidbody2D chassis, WheelController front, WheelController rear, BikeRuntimeStats stats)
        {
            _chassis = chassis;
            _front = front;
            _rear = rear;
            ApplySettings(stats.suspensionFrequency, stats.suspensionDamping);
        }

        public void ApplySettings(float frequency, float damping)
        {
            Apply(_front, frequency, damping);
            Apply(_rear, frequency, damping);
        }

        private static void Apply(WheelController wheel, float frequency, float damping)
        {
            if (wheel == null || wheel.Joint == null) return;
            var s = wheel.Joint.suspension;
            s.frequency = frequency;
            s.dampingRatio = damping;
            wheel.Joint.suspension = s;
        }

        private void FixedUpdate()
        {
            if (_chassis == null || _front == null || _rear == null) return;

            FrontCompression = Compute(_front);
            RearCompression = Compute(_rear);

            FrontCompressionVelocity = (FrontCompression - _prevFront) / Time.fixedDeltaTime;
            RearCompressionVelocity = (RearCompression - _prevRear) / Time.fixedDeltaTime;
            _prevFront = FrontCompression;
            _prevRear = RearCompression;
        }

        /// <summary>
        /// At rest the wheel centre sits on the joint anchor. Load pushes the wheel up along the chassis'
        /// up axis, so the signed offset along that axis is the compression distance.
        /// </summary>
        private float Compute(WheelController wheel)
        {
            Vector2 anchorWorld = _chassis.transform.TransformPoint(wheel.Joint.connectedAnchor);
            Vector2 up = _chassis.transform.up;
            float offset = Vector2.Dot((Vector2)wheel.transform.position - anchorWorld, up);
            return Mathf.Clamp01(offset / Mathf.Max(0.05f, travel));
        }

        /// <summary>World offset of a wheel from its rest anchor along the chassis up axis, in metres.</summary>
        public float GetWheelOffset(bool front)
        {
            var wheel = front ? _front : _rear;
            if (_chassis == null || wheel == null) return 0f;
            Vector2 anchorWorld = _chassis.transform.TransformPoint(wheel.Joint.connectedAnchor);
            return Vector2.Dot((Vector2)wheel.transform.position - anchorWorld, (Vector2)_chassis.transform.up);
        }
    }
}
