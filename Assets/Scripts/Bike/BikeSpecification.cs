using MudRider.Save;
using UnityEngine;

namespace MudRider.Bike
{
    /// <summary>
    /// Authoring data for one bike: physics values, unlock rules, and how upgrades scale them.
    /// Runtime code never reads this directly; it goes through <see cref="BikeRuntimeStats"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Bikes/Bike Specification", fileName = "Bike_")]
    public class BikeSpecification : ScriptableObject
    {
        [Header("Identity")]
        public string id = "trail_starter";
        public string displayName = "Trail Starter";
        [TextArea] public string description = "Balanced handling, a perfect first bike.";
        public int sortOrder;

        [Header("Unlock")]
        public bool unlockedByDefault;
        public int priceCoins = 1500;
        [Tooltip("Total stars needed before this bike can be bought. 0 = only coins.")]
        public int starsRequired;

        [Header("Visuals")]
        public GameObject visualPrefab;
        public Color bodyColor = new Color(0.9f, 0.35f, 0.05f);
        public Color accentColor = new Color(0.1f, 0.1f, 0.1f);
        public Color riderColor = new Color(0.2f, 0.4f, 0.9f);

        [Header("Geometry")]
        public float wheelRadius = 0.38f;
        public Vector2 rearWheelOffset = new Vector2(-0.72f, -0.32f);
        public Vector2 frontWheelOffset = new Vector2(0.78f, -0.32f);
        public Vector2 centerOfMassOffset = new Vector2(-0.05f, -0.1f);

        [Header("Mass")]
        public float chassisMass = 36f;
        public float wheelMass = 4f;
        public float gravityScale = 1f;

        [Header("Engine")]
        [Tooltip("Rear wheel motor torque.")]
        public float motorTorque = 950f;
        [Tooltip("Maximum rear wheel angular speed in degrees per second.")]
        public float maxWheelSpeed = 2300f;
        [Tooltip("Braking torque applied to both wheels.")]
        public float brakeTorque = 1400f;
        [Tooltip("Natural deceleration (angular drag) on wheels when no input.")]
        public float wheelAngularDrag = 0.6f;

        [Header("Suspension")]
        [Range(1f, 10f)] public float suspensionFrequency = 4.5f;
        [Range(0f, 1f)] public float suspensionDamping = 0.7f;

        [Header("Grip")]
        [Tooltip("Wheel friction coefficient on normal dirt.")]
        public float grip = 1.25f;

        [Header("Balance")]
        [Tooltip("Torque applied to the chassis when leaning while grounded.")]
        public float groundLeanTorque = 320f;
        [Tooltip("Torque applied when leaning in the air.")]
        public float airControlTorque = 520f;
        [Tooltip("Maximum chassis angular speed in degrees per second.")]
        public float maxAngularVelocity = 260f;
        [Tooltip("Degrees per second the bike auto-levels in the air when there is no input.")]
        public float airAutoLevelStrength = 0.6f;

        [Header("Crash")]
        [Tooltip("Relative impact speed (m/s) on the chassis that causes a crash.")]
        public float landingImpactThreshold = 16f;

        [Header("Upgrade scaling (fraction per level)")]
        public float engineUpgradeStep = 0.07f;
        public float speedUpgradeStep = 0.06f;
        public float suspensionUpgradeStep = 0.06f;
        public float gripUpgradeStep = 0.06f;
        public float brakeUpgradeStep = 0.08f;

        [Header("Display ratings (0..1, used by garage bars)")]
        [Range(0f, 1f)] public float ratingAcceleration = 0.5f;
        [Range(0f, 1f)] public float ratingSpeed = 0.5f;
        [Range(0f, 1f)] public float ratingSuspension = 0.5f;
        [Range(0f, 1f)] public float ratingGrip = 0.5f;
        [Range(0f, 1f)] public float ratingBrakes = 0.5f;

        public BikeRuntimeStats BuildRuntimeStats(BikeUpgradeRecord upgrades)
        {
            int engine = upgrades?.engine ?? 0;
            int speed = upgrades?.maxSpeed ?? 0;
            int suspension = upgrades?.suspension ?? 0;
            int grip = upgrades?.grip ?? 0;
            int brakes = upgrades?.brakes ?? 0;

            var stats = new BikeRuntimeStats
            {
                wheelRadius = wheelRadius,
                rearWheelOffset = rearWheelOffset,
                frontWheelOffset = frontWheelOffset,
                centerOfMassOffset = centerOfMassOffset,
                chassisMass = chassisMass,
                wheelMass = wheelMass,
                gravityScale = gravityScale,
                motorTorque = motorTorque * (1f + engineUpgradeStep * engine),
                maxWheelSpeed = maxWheelSpeed * (1f + speedUpgradeStep * speed),
                brakeTorque = brakeTorque * (1f + brakeUpgradeStep * brakes),
                wheelAngularDrag = wheelAngularDrag,
                suspensionFrequency = suspensionFrequency * (1f + suspensionUpgradeStep * 0.5f * suspension),
                suspensionDamping = Mathf.Clamp01(suspensionDamping + 0.03f * suspension),
                grip = this.grip * (1f + gripUpgradeStep * grip),
                groundLeanTorque = groundLeanTorque,
                airControlTorque = airControlTorque,
                maxAngularVelocity = maxAngularVelocity,
                airAutoLevelStrength = airAutoLevelStrength,
                landingImpactThreshold = landingImpactThreshold * (1f + suspensionUpgradeStep * 0.5f * suspension)
            };
            return stats;
        }

        public float GetRating(UpgradeCategory category, int level, int maxLevel)
        {
            float baseRating;
            switch (category)
            {
                case UpgradeCategory.Engine: baseRating = ratingAcceleration; break;
                case UpgradeCategory.MaxSpeed: baseRating = ratingSpeed; break;
                case UpgradeCategory.Suspension: baseRating = ratingSuspension; break;
                case UpgradeCategory.Grip: baseRating = ratingGrip; break;
                case UpgradeCategory.Brakes: baseRating = ratingBrakes; break;
                default: baseRating = 0.5f; break;
            }

            float bonus = maxLevel > 0 ? (1f - baseRating) * 0.8f * (level / (float)maxLevel) : 0f;
            return Mathf.Clamp01(baseRating + bonus);
        }
    }

    /// <summary>Physics values after upgrades have been applied. Plain data, built per spawn.</summary>
    [System.Serializable]
    public class BikeRuntimeStats
    {
        public float wheelRadius;
        public Vector2 rearWheelOffset;
        public Vector2 frontWheelOffset;
        public Vector2 centerOfMassOffset;
        public float chassisMass;
        public float wheelMass;
        public float gravityScale;
        public float motorTorque;
        public float maxWheelSpeed;
        public float brakeTorque;
        public float wheelAngularDrag;
        public float suspensionFrequency;
        public float suspensionDamping;
        public float grip;
        public float groundLeanTorque;
        public float airControlTorque;
        public float maxAngularVelocity;
        public float airAutoLevelStrength;
        public float landingImpactThreshold;

        /// <summary>Approximate top speed in metres per second, for HUD and garage display.</summary>
        public float TopSpeedMetersPerSecond => maxWheelSpeed * Mathf.Deg2Rad * wheelRadius;
    }
}
