using System.Collections.Generic;
using MudRider.Level;
using MudRider.Terrain;
using UnityEngine;

namespace MudRider.World
{
    public enum WorldTheme
    {
        MuddyForest,
        DesertHills,
        SnowMountain,
        JungleChallenge
    }

    [System.Serializable]
    public class SurfaceMaterialOverride
    {
        public SurfaceType surface;
        public Material topMaterial;
        public Material sideMaterial;
    }

    [System.Serializable]
    public class ParallaxLayerDefinition
    {
        public string name = "Far Hills";
        public Material material;
        [Tooltip("0 = fixed to camera (sky), 1 = moves with the world.")]
        [Range(0f, 1f)] public float parallaxFactor = 0.2f;
        public float height = 18f;
        public float width = 60f;
        public float yOffset = 4f;
        public float z = 40f;
    }

    [System.Serializable]
    public class DecorationRule
    {
        [Tooltip("Prop id placed along the terrain for decoration.")]
        public string propId = "tree_pine";
        [Tooltip("Average spacing along x between instances.")]
        public float spacing = 9f;
        public float zMin = 4f;
        public float zMax = 12f;
        public float scaleMin = 0.9f;
        public float scaleMax = 1.3f;
        [Tooltip("Only place on these surfaces (empty = any).")]
        public List<SurfaceType> allowedSurfaces = new List<SurfaceType>();
        [Tooltip("Skip steep slopes above this angle.")]
        public float maxSlope = 30f;
        public bool foreground;
    }

    /// <summary>
    /// A world (environment set) with its levels, unlock rules and look.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Worlds/World Data", fileName = "World_")]
    public class WorldData : ScriptableObject
    {
        [Header("Identity")]
        public string id = "muddy_forest";
        public string displayName = "Muddy Forest";
        [TextArea] public string description = "Mud, roots and rickety bridges deep in the woods.";
        public WorldTheme theme = WorldTheme.MuddyForest;
        public int sortOrder;
        [Tooltip("Shown as 'Coming Soon' and never enterable while true.")]
        public bool comingSoon;

        [Header("Unlock")]
        public bool unlockedByDefault;
        [Tooltip("Total stars across all worlds needed to unlock. -1 uses GameConfig default.")]
        public int starsToUnlock = -1;
        [Tooltip("Optional: id of a world that must be fully completed first.")]
        public string requiresWorldCompleted;

        [Header("Levels")]
        public List<LevelData> levels = new List<LevelData>();

        [Header("Presentation")]
        public Sprite artwork;
        public Color primaryColor = new Color(0.22f, 0.42f, 0.18f);
        public Color accentColor = new Color(0.95f, 0.6f, 0.15f);

        [Header("Environment")]
        public Color skyTopColor = new Color(0.35f, 0.55f, 0.8f);
        public Color skyBottomColor = new Color(0.75f, 0.85f, 0.9f);
        public Color fogColor = new Color(0.6f, 0.72f, 0.7f);
        public float fogStart = 25f;
        public float fogEnd = 90f;
        public Color sunColor = new Color(1f, 0.95f, 0.85f);
        public float sunIntensity = 1.2f;
        public Vector3 sunRotation = new Vector3(45f, -35f, 0f);
        public Color ambientColor = new Color(0.5f, 0.55f, 0.6f);
        public Material skyMaterial;
        public Material waterMaterial;
        public List<SurfaceMaterialOverride> surfaceMaterials = new List<SurfaceMaterialOverride>();
        public List<ParallaxLayerDefinition> parallaxLayers = new List<ParallaxLayerDefinition>();
        public List<DecorationRule> decorations = new List<DecorationRule>();
        public AudioClip gameplayMusic;

        public int AvailableLevelCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < levels.Count; i++)
                {
                    if (levels[i] != null && levels[i].isAvailable) count++;
                }
                return count;
            }
        }

        public int MaxStars => AvailableLevelCount * 3;

        public LevelData GetLevelAfter(LevelData level)
        {
            int index = levels.IndexOf(level);
            if (index < 0 || index + 1 >= levels.Count)
            {
                return null;
            }

            var next = levels[index + 1];
            return next != null && next.isAvailable ? next : null;
        }
    }
}
