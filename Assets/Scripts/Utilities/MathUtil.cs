using UnityEngine;

namespace MudRider.Utilities
{
    public static class MathUtil
    {
        /// <summary>Signed angle of a 2D rotation in the range -180..180.</summary>
        public static float NormalizeAngle(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        /// <summary>Catmull-Rom interpolation between p1 and p2 with tangents from p0 and p3.</summary>
        public static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        /// <summary>Frame-rate independent damping factor.</summary>
        public static float Damp(float smoothing, float dt)
        {
            return 1f - Mathf.Exp(-smoothing * dt);
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) return "--:--.--";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rem = seconds - minutes * 60f;
            return $"{minutes:00}:{rem:00.00}";
        }

        public static string FormatTimeShort(float seconds)
        {
            if (seconds < 0f) return "--:--";
            int minutes = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds - minutes * 60f);
            return $"{minutes:00}:{secs:00}";
        }
    }
}
