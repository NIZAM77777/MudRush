using MudRider.Terrain;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// One wheel: a Rigidbody2D with a CircleCollider2D attached to the chassis by a WheelJoint2D.
    /// Detects ground contact and the surface under it, drives the motor and reports slip for effects.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class WheelController : MonoBehaviour
    {
        /// <summary>Sign of WheelJoint2D.motorSpeed that rolls the wheel forward (clockwise).</summary>
        public const float ForwardMotorSign = 1f;

        [SerializeField] private bool isDriveWheel;
        [SerializeField] private float groundedGraceTime = 0.08f;

        private Rigidbody2D _body;
        private CircleCollider2D _collider;
        private WheelJoint2D _joint;
        private JointMotor2D _motor;
        private float _lastGroundedTime = -10f;
        private TerrainSurface _currentSurface;
        private Vector2 _contactNormal = Vector2.up;
        private Vector2 _contactPoint;
        private int _contactCount;
        private float _baseGrip = 1f;
        private float _maxMotorSpeed;
        private float _maxMotorTorque;
        private float _brakeTorque;
        private float _radius = 0.38f;
        private PhysicsMaterial2D _wheelMaterial;

        public Rigidbody2D Body => _body;
        public CircleCollider2D Collider => _collider;
        public WheelJoint2D Joint => _joint;
        public bool IsDriveWheel => isDriveWheel;
        public bool IsGrounded => Time.time - _lastGroundedTime <= groundedGraceTime;
        public bool HasContactThisFrame => _contactCount > 0;
        public TerrainSurface CurrentSurface => _currentSurface;
        public SurfaceType CurrentSurfaceType => _currentSurface != null ? _currentSurface.Type : SurfaceType.Dirt;
        public Vector2 ContactNormal => _contactNormal;
        public Vector2 ContactPoint => _contactPoint;
        public float Radius => _radius;

        /// <summary>Angular speed in degrees per second (negative = rolling forward/right).</summary>
        public float AngularSpeed => _body.angularVelocity;

        /// <summary>Surface speed of the tyre minus ground speed: how much the tyre is spinning in place.</summary>
        public float SlipRatio { get; private set; }

        /// <summary>Last throttle applied (0..1), used by effects.</summary>
        public float AppliedThrottle { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CircleCollider2D>();
            _joint = GetComponent<WheelJoint2D>();
            _wheelMaterial = new PhysicsMaterial2D("WheelRuntime") { friction = 1f, bounciness = 0f };
            _collider.sharedMaterial = _wheelMaterial;
        }

        public void Configure(Rigidbody2D chassis, BikeRuntimeStats stats, bool driveWheel, Vector2 localAnchor)
        {
            isDriveWheel = driveWheel;
            _radius = stats.wheelRadius;
            _baseGrip = stats.grip;
            _maxMotorSpeed = stats.maxWheelSpeed;
            _maxMotorTorque = stats.motorTorque;
            _brakeTorque = stats.brakeTorque;

            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CircleCollider2D>();
            _body.mass = stats.wheelMass;
            _body.gravityScale = stats.gravityScale;
            _body.angularDamping = stats.wheelAngularDrag;
            _body.linearDamping = 0f;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            _collider.radius = _radius;
            _wheelMaterial.friction = _baseGrip;
            _collider.sharedMaterial = _wheelMaterial;

            if (_joint == null)
            {
                _joint = gameObject.AddComponent<WheelJoint2D>();
            }

            _joint.connectedBody = chassis;
            _joint.autoConfigureConnectedAnchor = false;
            _joint.anchor = Vector2.zero;
            _joint.connectedAnchor = localAnchor;
            _joint.enableCollision = false;

            var suspension = _joint.suspension;
            suspension.angle = 90f;
            suspension.frequency = stats.suspensionFrequency;
            suspension.dampingRatio = stats.suspensionDamping;
            _joint.suspension = suspension;

            _motor = new JointMotor2D { motorSpeed = 0f, maxMotorTorque = 0f };
            _joint.motor = _motor;
            _joint.useMotor = false;
            gameObject.layer = GameLayers.Wheel;
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (((1 << collision.gameObject.layer) & GameLayers.WheelContactMask) == 0)
            {
                return;
            }

            _lastGroundedTime = Time.time;
            _contactCount++;

            var contact = collision.GetContact(0);
            _contactNormal = contact.normal;
            _contactPoint = contact.point;

            var surface = collision.collider.GetComponent<TerrainSurface>();
            if (surface != null)
            {
                _currentSurface = surface;
            }
            else if (_currentSurface == null || collision.gameObject.layer == GameLayers.Obstacle)
            {
                // Obstacles (logs, rocks) behave like rock unless they carry a TerrainSurface.
                _currentSurface = null;
            }
        }

        private void FixedUpdate()
        {
            // Contact bookkeeping is reset after physics has applied; OnCollisionStay runs before FixedUpdate.
            if (_contactCount == 0 && !IsGrounded)
            {
                _currentSurface = null;
            }

            UpdateSlip();
            _contactCount = 0;
        }

        private void UpdateSlip()
        {
            float tyreSpeed = -_body.angularVelocity * Mathf.Deg2Rad * _radius; // positive = forward
            Vector2 tangent = new Vector2(_contactNormal.y, -_contactNormal.x);
            float groundSpeed = Vector2.Dot(_body.linearVelocity, tangent);
            SlipRatio = IsGrounded ? Mathf.Clamp((tyreSpeed - groundSpeed) / Mathf.Max(3f, Mathf.Abs(tyreSpeed) + 1f), -1f, 1f) : 0f;
        }

        /// <summary>Called by BikeController every physics step.</summary>
        public void Drive(float throttle, float brake, bool allowReverse)
        {
            AppliedThrottle = throttle;
            float gripMult = _currentSurface != null ? _currentSurface.GripMultiplier : 1f;
            float accelMult = _currentSurface != null ? _currentSurface.AccelerationMultiplier : 1f;
            float resistance = _currentSurface != null ? _currentSurface.RollingResistance : 0f;

            _wheelMaterial.friction = Mathf.Max(0.05f, _baseGrip * gripMult);
            // Changing friction on a shared material requires re-assignment for Box2D to pick it up.
            _collider.sharedMaterial = _wheelMaterial;

            if (brake > 0.01f)
            {
                // Braking: motor tries to hold the wheel still with limited torque.
                if (allowReverse && isDriveWheel && IsGrounded && Mathf.Abs(_body.angularVelocity) < 60f)
                {
                    // Standing still with brake held -> slow reverse so players can back out of ditches.
                    _motor.motorSpeed = -ForwardMotorSign * _maxMotorSpeed * 0.18f;
                    _motor.maxMotorTorque = _maxMotorTorque * 0.5f * brake;
                }
                else
                {
                    _motor.motorSpeed = 0f;
                    _motor.maxMotorTorque = _brakeTorque * brake;
                }
                _joint.motor = _motor;
                _joint.useMotor = true;
            }
            else if (isDriveWheel && throttle > 0.01f)
            {
                // Forward is clockwise. WheelJoint2D's motorSpeed sign is opposite to Rigidbody2D.angularVelocity
                // (verified empirically in 6000.3: motorSpeed > 0 spins the wheel clockwise), hence the constant.
                _motor.motorSpeed = ForwardMotorSign * _maxMotorSpeed * throttle;
                _motor.maxMotorTorque = _maxMotorTorque * throttle * accelMult;
                _joint.motor = _motor;
                _joint.useMotor = true;
            }
            else
            {
                _joint.useMotor = false;
            }

            if (IsGrounded && resistance > 0f)
            {
                _body.AddForce(-_body.linearVelocity * resistance, ForceMode2D.Force);
            }
        }

        public void ResetMotion()
        {
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _joint.useMotor = false;
            _currentSurface = null;
            _lastGroundedTime = -10f;
        }
    }
}
