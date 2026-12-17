using System;
using System.Collections.Generic;
using MudRider.Terrain;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// One control point of the track profile. The surface applies to the segment that starts here.
    /// </summary>
    [Serializable]
    public struct TerrainPoint
    {
        public float x;
        public float y;
        public SurfaceType surface;
        [Tooltip("When true the curve passes through this point without smoothing (used for ramp lips and ledges).")]
        public bool sharp;

        public TerrainPoint(float x, float y, SurfaceType surface = SurfaceType.Dirt, bool sharp = false)
        {
            this.x = x;
            this.y = y;
            this.surface = surface;
            this.sharp = sharp;
        }
    }

    [Serializable]
    public class PropPlacement
    {
        [Tooltip("Id in the PropLibrary, e.g. rock_small, log_large, ramp_wood.")]
        public string propId;
        public float x;
        [Tooltip("Vertical offset from the ground height at x (when snapToGround) or absolute y.")]
        public float yOffset;
        public bool snapToGround = true;
        public float rotation;
        public float scale = 1f;
        [Tooltip("Depth. 0 is the gameplay plane; negative is towards the camera, positive behind.")]
        public float z;
        [Tooltip("When true the prop is only decorative: no collider and placed on the Props layer.")]
        public bool decorative;
        [Tooltip("Decorative props align their up-vector to the terrain slope when true.")]
        public bool alignToSlope;
    }

    [Serializable]
    public class CoinPlacement
    {
        public float x;
        [Tooltip("Height above the ground at x.")]
        public float height = 1.2f;

        public CoinPlacement(float x, float height)
        {
            this.x = x;
            this.height = height;
        }
    }

    public enum LevelDifficulty
    {
        Beginner = 1,
        Easy = 2,
        Medium = 3,
        Hard = 4,
        Extreme = 5
    }

    /// <summary>
    /// A full level definition. The gameplay scene builds the track from this data, so adding or
    /// tuning a level never touches game logic.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Levels/Level Data", fileName = "Level_")]
    public class LevelData : ScriptableObject
    {
        [Header("Identity")]
        public string id = "forest_01";
        public int levelNumber = 1;
        public string displayName = "Training Ground";
        [TextArea] public string description = "Learn to accelerate, brake and lean.";
        public string worldId = "muddy_forest";
        public LevelDifficulty difficulty = LevelDifficulty.Beginner;
        [Tooltip("False for levels that exist as data but are not yet playable (coming soon).")]
        public bool isAvailable = true;

        [Header("Goals")]
        [Tooltip("Finish under this many seconds for the second star.")]
        public float targetTime = 60f;
        [Tooltip("Coins that must be collected (together with target time) for the third star. 0 = all coins in the level.")]
        public int threeStarCoinRequirement;

        [Header("Layout")]
        public float startX = 4f;
        public float finishX = 180f;
        [Tooltip("X position of the checkpoint. Negative means no checkpoint.")]
        public float checkpointX = -1f;
        public List<TerrainPoint> terrain = new List<TerrainPoint>();
        public List<PropPlacement> props = new List<PropPlacement>();
        public List<CoinPlacement> coins = new List<CoinPlacement>();

        [Header("Rewards")]
        [Tooltip("Extra coins on first completion in addition to the global reward. Used for world finales.")]
        public int bonusFirstCompletionCoins;

        public int TotalCoins => coins?.Count ?? 0;

        public int RequiredCoinsForThreeStars => threeStarCoinRequirement > 0
            ? Mathf.Min(threeStarCoinRequirement, TotalCoins)
            : TotalCoins;

        public float TrackLength => terrain.Count > 0 ? terrain[terrain.Count - 1].x - terrain[0].x : 0f;
    }
}
