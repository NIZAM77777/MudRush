using MudRider.Bike;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.CameraSystem
{
    /// <summary>
    /// Side-view follow camera: smooth horizontal tracking with speed-based look-ahead, softer vertical
    /// follow that rises during jumps, dynamic zoom at speed, bounds and a trauma-based shake.
    /// The camera never rotates (shake only offsets position).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BikeCameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private BikeController target;
        [SerializeField] private CameraBounds bounds;

        [Header("Framing")]
        [Tooltip("Distance from the gameplay plane (z = 0).")]
        [SerializeField] private float distance = 13f;
        [SerializeField] private float baseFieldOfView = 42f;
        [Tooltip("Extra field of view at top speed.")]
        [SerializeField] private float speedFieldOfView = 8f;
        [Tooltip("Keep the bike this far left of centre (fraction of the visible half width) so the player sees ahead.")]
        [Range(0f, 0.8f)] [SerializeField] private float horizontalBias = 0.22f;
        [SerializeField] private float verticalOffset = 1.6f;

        [Header("Follow")]
        [SerializeField] private float horizontalSmoothing = 7f;
        [SerializeField] private float verticalSmoothing = 4.5f;
        [SerializeField] private float lookAheadDistance = 4.5f;
        [SerializeField] private float lookAheadSmoothing = 3f;
        [Tooltip("How much the camera rises with the bike while airborne (0..1).")]
        [SerializeField] private float airborneVerticalFollow = 0.8f;
        [SerializeField] private float zoomSmoothing = 2.5f;

        [Header("Shake")]
        [SerializeField] private float maxShakeOffset = 0.45f;
        [SerializeField] private float shakeFrequency = 22f;
        [SerializeField] private float traumaDecay = 1.8f;

        private Camera _camera;
        private Vector3 _position;
        private float _lookAhead;
        private float _trauma;
        private float _fov;
        private float _seed;
        private bool _snapNext = true;

        public Camera Camera => _camera;
        public BikeController Target => target;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _fov = baseFieldOfView;
            _seed = Random.value * 100f;
            transform.rotation = Quaternion.identity;
        }

        public void SetTarget(BikeController bike, CameraBounds levelBounds)
        {
            target = bike;
            bounds = levelBounds;
            if (target != null)
            {
                target.OnLand -= HandleLand;
                target.OnLand += HandleLand;
                target.OnCrashed -= HandleCrash;
                target.OnCrashed += HandleCrash;
            }
            _snapNext = true;
        }

        private void OnDestroy()
        {
            if (target != null)
            {
                target.OnLand -= HandleLand;
                target.OnCrashed -= HandleCrash;
            }
        }

        private void HandleLand(float impact)
        {
            AddTrauma(Mathf.Clamp01(impact * 0.6f));
        }

        private void HandleCrash(CrashReason reason, Vector2 point)
        {
            AddTrauma(0.8f);
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void SnapToTarget()
        {
            _snapNext = true;
        }

        private void LateUpdate()
        {
            if (target == null || _camera == null) return;

            float dt = Time.deltaTime;
            Vector2 bikePos = target.Chassis != null ? target.Chassis.position : (Vector2)target.transform.position;
            float speedNorm = target.NormalizedSpeed;

            // Look ahead in the direction of travel, scaled by speed.
            float desiredLookAhead = Mathf.Sign(target.ForwardSpeed) * lookAheadDistance * Mathf.Clamp01(speedNorm + 0.25f);
            _lookAhead = Mathf.Lerp(_lookAhead, desiredLookAhead, MathUtil.Damp(lookAheadSmoothing, dt));

            float halfHeight = Mathf.Tan(_fov * 0.5f * Mathf.Deg2Rad) * distance;
            float halfWidth = halfHeight * _camera.aspect;

            float targetX = bikePos.x + _lookAhead + halfWidth * horizontalBias;
            float targetY = bikePos.y + verticalOffset;
            if (!target.IsGrounded)
            {
                // Follow the bike up only partially so jumps feel big.
                targetY = Mathf.Lerp(_position.y, bikePos.y + verticalOffset, airborneVerticalFollow);
            }

            if (_snapNext)
            {
                _position = new Vector3(targetX, targetY, -distance);
                _snapNext = false;
            }
            else
            {
                _position.x = Mathf.Lerp(_position.x, targetX, MathUtil.Damp(horizontalSmoothing, dt));
                _position.y = Mathf.Lerp(_position.y, targetY, MathUtil.Damp(verticalSmoothing, dt));
            }

            float targetFov = baseFieldOfView + speedFieldOfView * speedNorm;
            _fov = Mathf.Lerp(_fov, targetFov, MathUtil.Damp(zoomSmoothing, dt));
            _camera.fieldOfView = _fov;

            Vector3 final = _position;
            if (bounds != null)
            {
                final = bounds.Clamp(final, halfWidth, halfHeight);
                _position.x = final.x;
                _position.y = final.y;
            }

            // Shake: squared trauma for a natural falloff, smooth noise so it never jitters.
            if (_trauma > 0f)
            {
                float shake = _trauma * _trauma;
                float t = Time.time * shakeFrequency;
                final.x += (Mathf.PerlinNoise(_seed, t) * 2f - 1f) * maxShakeOffset * shake;
                final.y += (Mathf.PerlinNoise(_seed + 17f, t) * 2f - 1f) * maxShakeOffset * shake;
                _trauma = Mathf.Max(0f, _trauma - traumaDecay * dt);
            }

            final.z = -distance;
            transform.position = final;
            transform.rotation = Quaternion.identity;
        }
    }
}
