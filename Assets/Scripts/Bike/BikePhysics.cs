using MudRider.Utilities;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Applies a <see cref="BikeRuntimeStats"/> to the physics components: masses, centre of mass,
    /// wheel joints and suspension. Called at spawn and whenever upgrades change.
    /// </summary>
    public class BikePhysics : MonoBehaviour
    {
        private Rigidbody2D _chassis;
        private WheelController _front;
        private WheelController _rear;
        private SuspensionController _suspension;
        private BikeRuntimeStats _stats;

        public BikeRuntimeStats Stats => _stats;

        public void Apply(Rigidbody2D chassis, WheelController front, WheelController rear, SuspensionController suspension, BikeRuntimeStats stats)
        {
            _chassis = chassis;
            _front = front;
            _rear = rear;
            _suspension = suspension;
            _stats = stats;

            chassis.mass = stats.chassisMass;
            chassis.gravityScale = stats.gravityScale;
            chassis.linearDamping = 0.05f;
            chassis.angularDamping = 1.5f;
            chassis.interpolation = RigidbodyInterpolation2D.Interpolate;
            chassis.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            chassis.centerOfMass = stats.centerOfMassOffset;
            chassis.gameObject.layer = GameLayers.BikeChassis;

            rear.transform.localPosition = stats.rearWheelOffset;
            front.transform.localPosition = stats.frontWheelOffset;
            rear.Configure(chassis, stats, true, stats.rearWheelOffset);
            front.Configure(chassis, stats, false, stats.frontWheelOffset);
            suspension.Configure(chassis, front, rear, stats);
        }

        /// <summary>Places the whole bike (chassis + wheels) at a pose and clears all motion.</summary>
        public void Teleport(Vector2 position, float rotationDegrees)
        {
            if (_chassis == null) return;

            _chassis.linearVelocity = Vector2.zero;
            _chassis.angularVelocity = 0f;
            _chassis.position = position;
            _chassis.rotation = rotationDegrees;
            _chassis.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotationDegrees));

            Quaternion rot = Quaternion.Euler(0f, 0f, rotationDegrees);
            PlaceWheel(_rear, position + (Vector2)(rot * _stats.rearWheelOffset));
            PlaceWheel(_front, position + (Vector2)(rot * _stats.frontWheelOffset));
            Physics2D.SyncTransforms();
        }

        private static void PlaceWheel(WheelController wheel, Vector2 position)
        {
            wheel.ResetMotion();
            wheel.Body.position = position;
            wheel.Body.rotation = 0f;
            wheel.transform.position = position;
            wheel.transform.rotation = Quaternion.identity;
        }

        public void FreezeAll(bool frozen)
        {
            var mode = frozen ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            if (_chassis != null)
            {
                if (frozen) { _chassis.linearVelocity = Vector2.zero; _chassis.angularVelocity = 0f; }
                _chassis.bodyType = mode;
            }
            foreach (var w in new[] { _front, _rear })
            {
                if (w == null) continue;
                if (frozen) w.ResetMotion();
                w.Body.bodyType = mode;
            }
        }
    }
}
