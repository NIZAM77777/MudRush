using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Attached to every ground collider. Wheels read it on contact to know how to behave.
    /// </summary>
    public class TerrainSurface : MonoBehaviour
    {
        [SerializeField] private TerrainSurfaceDefinition definition;
        [SerializeField] private SurfaceType surfaceType = SurfaceType.Dirt;

        public TerrainSurfaceDefinition Definition => definition;
        public SurfaceType Type => definition != null ? definition.surfaceType : surfaceType;

        public float GripMultiplier => definition != null ? definition.gripMultiplier : 1f;
        public float AccelerationMultiplier => definition != null ? definition.accelerationMultiplier : 1f;
        public float RollingResistance => definition != null ? definition.rollingResistance : 0f;
        public float WheelSpinFactor => definition != null ? definition.wheelSpinFactor : 0f;

        public void Configure(TerrainSurfaceDefinition def)
        {
            definition = def;
            surfaceType = def != null ? def.surfaceType : SurfaceType.Dirt;

            var collider = GetComponent<Collider2D>();
            if (collider != null && def != null && def.physicsMaterial != null)
            {
                collider.sharedMaterial = def.physicsMaterial;
            }
        }
    }
}
