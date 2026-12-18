using System;
using MudRider.Input;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// The bike's brain. Reads input, drives the wheels, runs balance and crash logic, and raises
    /// gameplay events (jump, land, crash). Attach to the chassis root of the bike prefab.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BikeController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private WheelController frontWheel;
        [SerializeField] private WheelController rearWheel;
        [SerializeField] private BikeBalanceController balance;
        [SerializeField] private BikeCrashController crash;
        [SerializeField] private BikePhysics physics;
        [SerializeField] private SuspensionController suspension;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform riderRoot;
        [SerializeField] private RiderHeadTrigger headTrigger;

        [Header("Behaviour")]
        [Tooltip("Minimum airtime before a landing counts as a jump landing (for effects/audio).")]
        [SerializeField] private float minAirTimeForLanding = 0.25f;
        [SerializeField] private bool allowReverseWithBrake = true;

        private Rigidbody2D _chassis;
        private IBikeInput _input;
        private BikeRuntimeStats _stats;
        private float _airTime;
        private bool _wasGrounded = true;
        private float _lastVerticalSpeed;
        private bool _active;
        private float _airRotation;
        private float _prevRotation;

        public Rigidbody2D Chassis => _chassis;
        public WheelController FrontWheel => frontWheel;
        public WheelController RearWheel => rearWheel;
        public BikeBalanceController Balance => balance;
        public BikeCrashController Crash => crash;
        public BikePhysics Physics => physics;
        public SuspensionController Suspension => suspension;
        public Transform VisualRoot => visualRoot;
        public Transform RiderRoot => riderRoot;
        public BikeRuntimeStats Stats => _stats;
        public IBikeInput Input => _input;

        public bool IsActive => _active;
        public bool IsGrounded => frontWheel.IsGrounded || rearWheel.IsGrounded;
        public bool BothWheelsGrounded => frontWheel.IsGrounded && rearWheel.IsGrounded;
        public float AirTime => _airTime;
        public float Speed => _chassis != null ? _chassis.linearVelocity.magnitude : 0f;
        public float ForwardSpeed => _chassis != null ? _chassis.linearVelocity.x : 0f;
        public float Throttle { get; private set; }
        public float BrakeInput { get; private set; }
        /// <summary>Normalised engine load for audio: throttle blended with rear wheel speed.</summary>
        public float EngineLoad { get; private set; }
        public float NormalizedSpeed => _stats != null ? Mathf.Clamp01(Speed / Mathf.Max(1f, _stats.TopSpeedMetersPerSecond)) : 0f;

        public event Action OnJump;
        public event Action<float> OnLand;          // impact strength 0..1+
        public event Action<CrashReason, Vector2> OnCrashed;
        /// <summary>Raised on a clean landing after one or more full mid-air rotations: (fullFlips, isBackflip).</summary>
        public event Action<int, bool> OnFlip;

        private void Awake()
        {
            _chassis = GetComponent<Rigidbody2D>();
            if (balance == null) balance = GetComponent<BikeBalanceController>();
            if (balance == null) balance = gameObject.AddComponent<BikeBalanceController>();
            if (crash == null) crash = GetComponent<BikeCrashController>();
            if (crash == null) crash = gameObject.AddComponent<BikeCrashController>();
            if (physics == null) physics = GetComponent<BikePhysics>();
            if (physics == null) physics = gameObject.AddComponent<BikePhysics>();
            if (suspension == null) suspension = GetComponent<SuspensionController>();
            if (suspension == null) suspension = gameObject.AddComponent<SuspensionController>();
            crash.OnCrash += HandleCrash;
        }

        private void OnDestroy()
        {
            if (crash != null) crash.OnCrash -= HandleCrash;
        }

        /// <summary>Wires up references created by the prefab builder (also usable at runtime).</summary>
        public void SetReferences(WheelController front, WheelController rear, Transform visuals, Transform rider, RiderHeadTrigger head)
        {
            frontWheel = front;
            rearWheel = rear;
            visualRoot = visuals;
            riderRoot = rider;
            headTrigger = head;
        }

        /// <summary>Applies stats and input. Must be called before the bike is used.</summary>
        public void Initialize(BikeRuntimeStats stats, IBikeInput input)
        {
            _stats = stats;
            _input = input;
            if (_chassis == null) _chassis = GetComponent<Rigidbody2D>();

            physics.Apply(_chassis, frontWheel, rearWheel, suspension, stats);
            balance.Configure(_chassis, stats);
            crash.Configure(_chassis, stats);
            if (headTrigger != null) headTrigger.Configure(crash);
            _active = true;
            _wasGrounded = true;
            _airTime = 0f;
            _airRotation = 0f;
        }

        /// <summary>Swaps the input source at runtime (used by the QA autopilot and demo mode).</summary>
        public void SetInput(IBikeInput input)
        {
            _input = input;
            if (_input != null) _input.Enabled = _active;
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (_input != null) _input.Enabled = active;
            if (!active)
            {
                Throttle = 0f;
                BrakeInput = 0f;
            }
        }

        /// <summary>Respawn: move the bike, clear velocities and re-arm crash detection.</summary>
        public void ResetTo(Vector2 position, float rotation)
        {
            physics.FreezeAll(false);
            physics.Teleport(position, rotation);
            crash.ResetCrash();
            _airTime = 0f;
            _airRotation = 0f;
            _wasGrounded = true;
            SetActive(true);
        }

        private void FixedUpdate()
        {
            if (_stats == null || _chassis == null) return;

            float throttle = _active && _input != null && _input.Enabled ? _input.Throttle : 0f;
            float brake = _active && _input != null && _input.Enabled ? _input.Brake : 0f;
            float lean = _active && _input != null && _input.Enabled ? _input.Lean : 0f;
            Throttle = throttle;
            BrakeInput = brake;

            rearWheel.Drive(throttle, brake, allowReverseWithBrake);
            frontWheel.Drive(0f, brake, false);
            balance.Step(lean, rearWheel.IsGrounded, frontWheel.IsGrounded, _active);

            // Small extra forward push when leaning forward on the ground helps climbing feel responsive.
            if (_active && rearWheel.IsGrounded && throttle > 0.5f && lean > 0.3f)
            {
                _chassis.AddForce(Vector2.right * (_stats.chassisMass * 1.2f * lean), ForceMode2D.Force);
            }

            float wheelSpeedNorm = Mathf.Clamp01(Mathf.Abs(rearWheel.AngularSpeed) / Mathf.Max(1f, _stats.maxWheelSpeed));
            EngineLoad = Mathf.Lerp(EngineLoad, Mathf.Max(throttle * 0.75f, wheelSpeedNorm) , Time.fixedDeltaTime * 6f);

            TrackAirtime();
            _lastVerticalSpeed = _chassis.linearVelocity.y;
        }

        private void TrackAirtime()
        {
            bool grounded = IsGrounded;
            if (!grounded)
            {
                if (_wasGrounded)
                {
                    // Just became airborne: start a fresh rotation tally.
                    _airRotation = 0f;
                    _prevRotation = _chassis.rotation;
                }
                else
                {
                    // Accumulate signed rotation; DeltaAngle handles the 360 wrap.
                    _airRotation += Mathf.DeltaAngle(_prevRotation, _chassis.rotation);
                    _prevRotation = _chassis.rotation;
                }

                _airTime += Time.fixedDeltaTime;
                if (_wasGrounded && _airTime > 0.05f)
                {
                    // Became airborne. Only count as a "jump" if moving upward noticeably.
                    if (_chassis.linearVelocity.y > 2.5f)
                    {
                        OnJump?.Invoke();
                    }
                }
            }
            else if (!_wasGrounded)
            {
                if (_airTime >= minAirTimeForLanding)
                {
                    float impact = Mathf.Clamp(Mathf.Abs(_lastVerticalSpeed) / 12f, 0f, 1.5f);
                    OnLand?.Invoke(impact);

                    // Reward full rotations only on a clean landing (not after a crash).
                    if (_active)
                    {
                        int flips = Mathf.FloorToInt(Mathf.Abs(_airRotation) / 330f);
                        if (flips >= 1) OnFlip?.Invoke(flips, _airRotation > 0f);
                    }
                }
                _airTime = 0f;
                _airRotation = 0f;
            }

            _wasGrounded = grounded;
        }

        private void HandleCrash(CrashReason reason, Vector2 point)
        {
            SetActive(false);
            rearWheel.Drive(0f, 0f, false);
            frontWheel.Drive(0f, 0f, false);
            OnCrashed?.Invoke(reason, point);
        }
    }
}
