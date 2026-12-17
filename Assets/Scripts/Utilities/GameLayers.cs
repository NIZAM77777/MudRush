using UnityEngine;

namespace MudRider.Utilities
{
    /// <summary>
    /// Layer indices and tags created by the project setup tool. Kept in one place so code never
    /// hard-codes layer numbers.
    /// </summary>
    public static class GameLayers
    {
        public const int Ground = 6;
        public const int BikeChassis = 7;
        public const int Wheel = 8;
        public const int Rider = 9;
        public const int Obstacle = 10;
        public const int Collectible = 11;
        public const int Trigger = 12;
        public const int Water = 13;
        public const int Props = 14;
        public const int Debris = 15;

        public static readonly string[] Names =
        {
            "Ground", "BikeChassis", "Wheel", "Rider", "Obstacle", "Collectible", "Trigger", "Water", "Props", "Debris"
        };

        public const string TagGround = "Ground";
        public const string TagObstacle = "Obstacle";
        public const string TagHazard = "Hazard";
        public const string TagCoin = "Coin";
        public const string TagCheckpoint = "Checkpoint";
        public const string TagFinish = "Finish";
        public const string TagWater = "Water";
        public const string TagKillZone = "KillZone";
        public const string TagBike = "Bike";

        public static readonly string[] Tags =
        {
            TagGround, TagObstacle, TagHazard, TagCoin, TagCheckpoint, TagFinish, TagWater, TagKillZone, TagBike
        };

        public static int GroundMask => (1 << Ground) | (1 << Obstacle);
        public static int WheelContactMask => (1 << Ground) | (1 << Obstacle);
        public static int CrashContactMask => (1 << Ground) | (1 << Obstacle);

        public static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }
    }
}
