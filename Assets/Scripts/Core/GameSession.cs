using MudRider.Level;
using MudRider.World;

namespace MudRider.Core
{
    /// <summary>
    /// Carries the player's current selection between scenes (which world and level to play).
    /// </summary>
    public static class GameSession
    {
        public static WorldData SelectedWorld { get; set; }
        public static LevelData SelectedLevel { get; set; }

        /// <summary>Set when the player arrives in the gameplay scene from a checkpoint respawn.</summary>
        public static bool HasSelection => SelectedLevel != null;

        public static void Clear()
        {
            SelectedWorld = null;
            SelectedLevel = null;
        }
    }
}
