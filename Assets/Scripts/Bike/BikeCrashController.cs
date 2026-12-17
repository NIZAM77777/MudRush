using System;
using MudRider.Core;
using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{
    public enum CrashReason
    {
        HeadImpact,
        BodyImpact,
        UpsideDown,
        HardLanding,
        Hazard,
        FellOffTrack
    }

    /// <summary>
    /// Decides when a crash happens. Lives on the chassis; the rider head trigger forwards its hits.
    /// Minor bumps never crash: the thresholds below are configurable per bike and tuned so only
    /// clear mistakes end the run.
    /// </summary>
    public class BikeCrashController : MonoBehaviour
    {
        [Header("Thresholds")]
        [Tooltip("Head contact with ground/obstacle at or above this relative speed crashes. Below it the head just brushes.")]
        [SerializeField] private float headImpactMinSpeed = 1.5f;
        [Tooltip("Chassis impact speed (m/s) multiplier applied to the bike's landing threshold.")]
        [SerializeField] private float bodyImpactMultiplier = 1f;
        [Tooltip("Angle from upright beyond which the bike counts as upside down.")]
        [SerializeField] private float upsideDownAngle = 120f;
        [Tooltip("Speed below which the upside-down timer runs.")]
        [SerializeField] private float upsideDownMaxSpeed = 2.5f;

        private Rigidbody2D _chassis;
        private BikeRuntimeStats _stats;
        private float _upsideDownTimer;
        private bool _crashed;
        private bool _armed;
        private float _armTime;

        public bool HasCrashed => _crashed;
        public event Action<CrashReason, Vector2> OnCrash;

        public void Configure(Rigidbody2D chassis, BikeRuntimeStats stats)
        {
            _chassis = chassis;
            _stats = stats;
            _crashed = false;
            _upsideDownTimer = 0f;
            _armed = false;
            _armTime = Time.time + 0.4f; // ignore the spawn settle
        }

        public void ResetCrash()
        {
            _crashed = false;
            _upsideDownTimer = 0f;
            _armed = false;
            _armTime = Time.time + 0.4f;
        }

        private void FixedUpdate()
        {
            if (_chassis == null || _crashed) return;
            if (!_armed)
            {
                if (Time.time >= _armTime) _armed = true;
                return;
            }

            float angle = Mathf.Abs(MathUtil.NormalizeAngle(_chassis.rotation));
            if (angle > upsideDownAngle && _chassis.linearVelocity.magnitude < upsideDownMaxSpeed)
            {
                _upsideDownTimer += Time.fixedDeltaTime;
                if (_upsideDownTimer >= GameConfig.Instance.upsideDownCrashDelay)
                {
                    Crash(CrashReason.UpsideDown, _chassis.position);
                }
            }
            else
            {
                _upsideDownTimer = 0f;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_crashed || !_armed) return;
            if (((1 << collision.gameObject.layer) & GameLayers.CrashContactMask) == 0) return;

            if (collision.gameObject.CompareTag(GameLayers.TagHazard))
            {
                Crash(CrashReason.Hazard, collision.GetContact(0).point);
                return;
            }

            float impact = collision.relativeVelocity.magnitude;
            float threshold = (_stats != null ? _stats.landingImpactThreshold : 16f) * bodyImpactMultiplier;

            // Only count impacts coming roughly against the chassis (not glancing along it).
            var contact = collision.GetContact(0);
            float alignment = Mathf.Abs(Vector2.Dot(contact.normal, collision.relativeVelocity.normalized));
            if (impact * alignment >= threshold)
            {
                Crash(CrashReason.BodyImpact, contact.point);
            }
        }

        /// <summary>Called by RiderHeadTrigger.</summary>
        public void ReportHeadContact(Collider2D other, Vector2 point)
        {
            if (_crashed || !_armed || _chassis == null) return;
            if (((1 << other.gameObject.layer) & GameLayers.CrashContactMask) == 0) return;

            float speed = _chassis.linearVelocity.magnitude + Mathf.Abs(_chassis.angularVelocity) * Mathf.Deg2Rad * 0.9f;
            if (speed >= headImpactMinSpeed || other.CompareTag(GameLayers.TagHazard))
            {
                Crash(CrashReason.HeadImpact, point);
            }
        }

        public void ReportHazard(Vector2 point)
        {
            if (_crashed) return;
            Crash(CrashReason.Hazard, point);
        }

        public void ReportFellOffTrack()
        {
            if (_crashed) return;
            Crash(CrashReason.FellOffTrack, _chassis != null ? _chassis.position : (Vector2)transform.position);
        }

        private void Crash(CrashReason reason, Vector2 point)
        {
            if (_crashed) return;
            _crashed = true;
            OnCrash?.Invoke(reason, point);
        }
    }

    /// <summary>Trigger collider on the rider's helmet. Forwards contacts to the crash controller.</summary>
    public class RiderHeadTrigger : MonoBehaviour
    {
        private BikeCrashController _crash;

        public void Configure(BikeCrashController crash)
        {
            _crash = crash;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_crash == null) return;
            _crash.ReportHeadContact(other, other.ClosestPoint(transform.position));
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_crash == null) return;
            _crash.ReportHeadContact(other, other.ClosestPoint(transform.position));
        }
    }
}
