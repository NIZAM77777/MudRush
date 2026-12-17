using UnityEngine;

namespace MudRider.Terrain
{
    /// <summary>
    /// Data-driven description of how a surface type behaves and looks.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Terrain/Surface Definition", fileName = "Surface_")]
    public class TerrainSurfaceDefinition : ScriptableObject
    {
        public SurfaceType surfaceType = SurfaceType.Dirt;
        public string displayName = "Dirt";

        [Header("Physics")]
        [Tooltip("Multiplies wheel friction. 1 = normal dirt.")]
        [Range(0.05f, 2f)] public float gripMultiplier = 1f;
        [Tooltip("Multiplies motor torque. Sand and mud reduce acceleration.")]
        [Range(0.1f, 1.5f)] public float accelerationMultiplier = 1f;
        [Tooltip("Extra linear drag applied to wheels touching this surface.")]
        [Range(0f, 6f)] public float rollingResistance = 0f;
        [Tooltip("How much extra wheel spin is shown while driving on this surface (visual).")]
        [Range(0f, 1f)] public float wheelSpinFactor = 0f;
        [Tooltip("Physics material used for colliders on this surface.")]
        public PhysicsMaterial2D physicsMaterial;

        [Header("Visuals")]
        public Material topMaterial;
        public Material sideMaterial;
        public Color particleColor = new Color(0.45f, 0.3f, 0.15f);
        [Tooltip("Particles per second emitted from a wheel driving on the surface at full speed.")]
        public float particleRate = 25f;
        [Tooltip("Identifier used by TerrainEffectController to pick the particle prefab.")]
        public string particleEffectId = "dust";

        [Header("Audio")]
        public AudioClip rollingLoop;
        public AudioClip enterSound;
    }
}
