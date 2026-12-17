using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Keeps the 3D model in sync with the 2D physics: swingarm aims at the rear wheel, the lower fork
    /// slides with the front wheel, and the rider leans with input. Also throws the rider off on crash.
    /// </summary>
    public class BikeVisuals : MonoBehaviour
    {
        [Header("Model parts (optional, assigned by the prefab builder)")]
        [SerializeField] private Transform swingArm;
        [SerializeField] private Transform swingArmPivot;
        [SerializeField] private Transform frontForkLower;
        [SerializeField] private Transform frontWheelVisual;
        [SerializeField] private Transform rearWheelVisual;
        [SerializeField] private Transform rider;
        [SerializeField] private Transform riderTorso;
        [SerializeField] private Transform riderHead;
        [SerializeField] private Transform handlebars;

        [Header("Rider pose")]
        [SerializeField] private float riderLeanAngle = 18f;
        [SerializeField] private float riderLeanOffset = 0.12f;
        [SerializeField] private float riderSmoothing = 10f;
        [SerializeField] private float riderBobAmount = 0.06f;

        private BikeController _bike;
        private Vector3 _riderBasePos;
        private Quaternion _riderBaseRot;
        private float _currentLean;
        private bool _ragdolled;
        private Transform _detachedRider;

        public void Configure(BikeController bike, Transform swing, Transform swingPivot, Transform forkLower,
            Transform frontWheelVis, Transform rearWheelVis, Transform riderRoot, Transform torso, Transform head, Transform bars)
        {
            _bike = bike;
            swingArm = swing;
            swingArmPivot = swingPivot;
            frontForkLower = forkLower;
            frontWheelVisual = frontWheelVis;
            rearWheelVisual = rearWheelVis;
            rider = riderRoot;
            riderTorso = torso;
            riderHead = head;
            handlebars = bars;
            CacheRider();
        }

        private void Start()
        {
            if (_bike == null) _bike = GetComponentInParent<BikeController>();
            CacheRider();
            if (_bike != null) _bike.OnCrashed += (_, __) => Ragdoll();
        }

        private void CacheRider()
        {
            if (rider != null)
            {
                _riderBasePos = rider.localPosition;
                _riderBaseRot = rider.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (_bike == null) return;

            if (swingArm != null && _bike.RearWheel != null)
            {
                Vector3 pivot = swingArmPivot != null ? swingArmPivot.position : swingArm.position;
                Vector3 dir = _bike.RearWheel.transform.position - pivot;
                dir.z = 0f;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    swingArm.rotation = Quaternion.Euler(0f, 0f, angle);
                    swingArm.position = pivot;
                }
            }

            if (frontForkLower != null && _bike.FrontWheel != null)
            {
                // The lower fork follows the wheel position but keeps the chassis' rotation.
                frontForkLower.position = _bike.FrontWheel.transform.position;
                frontForkLower.rotation = transform.rotation;
            }

            if (frontWheelVisual != null && _bike.FrontWheel != null)
            {
                frontWheelVisual.position = _bike.FrontWheel.transform.position;
                frontWheelVisual.rotation = _bike.FrontWheel.transform.rotation;
            }

            if (rearWheelVisual != null && _bike.RearWheel != null)
            {
                rearWheelVisual.position = _bike.RearWheel.transform.position;
                rearWheelVisual.rotation = _bike.RearWheel.transform.rotation;
            }

            if (rider != null && !_ragdolled)
            {
                float targetLean = _bike.Input != null && _bike.Input.Enabled ? _bike.Input.Lean : 0f;
                if (!_bike.IsGrounded) targetLean *= 1.3f;
                _currentLean = Mathf.Lerp(_currentLean, targetLean, Time.deltaTime * riderSmoothing);

                float bob = _bike.Suspension != null ? (_bike.Suspension.FrontCompression + _bike.Suspension.RearCompression) * 0.5f * riderBobAmount : 0f;
                rider.localPosition = _riderBasePos + new Vector3(_currentLean * riderLeanOffset, -bob, 0f);
                rider.localRotation = _riderBaseRot * Quaternion.Euler(0f, 0f, -_currentLean * riderLeanAngle);

                if (riderTorso != null)
                {
                    riderTorso.localRotation = Quaternion.Euler(0f, 0f, -_currentLean * riderLeanAngle * 0.5f);
                }
            }
        }

        /// <summary>Detaches the rider and lets 2D physics throw them clear of the bike.</summary>
        public void Ragdoll()
        {
            if (_ragdolled || rider == null || _bike == null) return;
            _ragdolled = true;

            rider.SetParent(null, true);
            _detachedRider = rider;
            var body = rider.gameObject.GetComponent<Rigidbody2D>();
            if (body == null) body = rider.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.mass = 8f;
            body.linearDamping = 0.4f;
            body.angularDamping = 1.2f;
            body.gravityScale = _bike.Stats != null ? _bike.Stats.gravityScale : 1f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var capsule = rider.gameObject.GetComponent<CapsuleCollider2D>();
            if (capsule == null) capsule = rider.gameObject.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.45f, 1.1f);
            capsule.offset = new Vector2(0f, 0.3f);
            capsule.sharedMaterial = new PhysicsMaterial2D("Rider") { friction = 0.8f, bounciness = 0.15f };
            rider.gameObject.layer = Utilities.GameLayers.Debris;
            foreach (Transform child in rider)
            {
                Utilities.GameLayers.SetLayerRecursively(child.gameObject, Utilities.GameLayers.Debris);
            }

            Vector2 vel = _bike.Chassis.linearVelocity;
            body.linearVelocity = vel * 0.7f + new Vector2(Mathf.Sign(vel.x + 0.01f) * 1.5f, 4.5f);
            body.angularVelocity = Random.Range(-240f, 240f);
        }

        /// <summary>Puts the rider back on the bike after a respawn.</summary>
        public void ResetRider()
        {
            if (!_ragdolled || _detachedRider == null) return;
            var body = _detachedRider.GetComponent<Rigidbody2D>();
            if (body != null) Destroy(body);
            var capsule = _detachedRider.GetComponent<CapsuleCollider2D>();
            if (capsule != null) Destroy(capsule);

            _detachedRider.SetParent(transform, false);
            _detachedRider.localPosition = _riderBasePos;
            _detachedRider.localRotation = _riderBaseRot;
            _detachedRider.gameObject.layer = Utilities.GameLayers.Rider;
            foreach (Transform child in _detachedRider)
            {
                Utilities.GameLayers.SetLayerRecursively(child.gameObject, Utilities.GameLayers.Rider);
            }
            rider = _detachedRider;
            _detachedRider = null;
            _ragdolled = false;
            _currentLean = 0f;
        }
    }
}
