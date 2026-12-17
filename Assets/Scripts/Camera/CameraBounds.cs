using UnityEngine;

namespace MudRider.CameraSystem
{
    /// <summary>
    /// World-space limits for the gameplay camera. Set per level by the track builder.
    /// </summary>
    public class CameraBounds : MonoBehaviour
    {
        [SerializeField] private float minX = -5f;
        [SerializeField] private float maxX = 200f;
        [SerializeField] private float minY = -3f;
        [SerializeField] private float maxY = 40f;

        public float MinX => minX;
        public float MaxX => maxX;
        public float MinY => minY;
        public float MaxY => maxY;

        public void Set(float xMin, float xMax, float yMin, float yMax)
        {
            minX = xMin;
            maxX = xMax;
            minY = yMin;
            maxY = yMax;
        }

        /// <summary>Clamps a camera centre so the visible half-extents stay inside the bounds.</summary>
        public Vector3 Clamp(Vector3 position, float halfWidth, float halfHeight)
        {
            float xMinC = minX + halfWidth;
            float xMaxC = maxX - halfWidth;
            float yMinC = minY + halfHeight;
            float yMaxC = maxY - halfHeight;

            position.x = xMinC <= xMaxC ? Mathf.Clamp(position.x, xMinC, xMaxC) : (minX + maxX) * 0.5f;
            position.y = yMinC <= yMaxC ? Mathf.Clamp(position.y, yMinC, yMaxC) : (minY + maxY) * 0.5f;
            return position;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
            var center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
            var size = new Vector3(maxX - minX, maxY - minY, 0.1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
