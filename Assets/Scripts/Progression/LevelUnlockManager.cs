using MudRider.Level;
using MudRider.World;

namespace MudRider.Progression
{
    /// <summary>
    /// Decides which levels the player may enter: the first level of a world plus every level that
    /// follows a completed one.
    /// </summary>
    public class LevelUnlockManager
    {
        private readonly ProgressionManager _progression;
        private readonly GameCatalog _catalog;

        public LevelUnlockManager(ProgressionManager progression, GameCatalog catalog)
        {
            _progression = progression;
            _catalog = catalog;
        }

        public bool IsUnlocked(LevelData level)
        {
            if (level == null || !level.isAvailable)
            {
                return false;
            }

            var world = _catalog.GetWorldOfLevel(level);
            if (world == null)
            {
                return false;
            }

            int index = world.levels.IndexOf(level);
            if (index <= 0)
            {
                return true;
            }

            var previous = world.levels[index - 1];
            return _progression.IsCompleted(previous);
        }

        /// <summary>The level the player should play next in a world, or null when all are done.</summary>
        public LevelData GetNextUnplayed(WorldData world)
        {
            if (world == null) return null;
            foreach (var level in world.levels)
            {
                if (level != null && level.isAvailable && !_progression.IsCompleted(level))
                {
                    return level;
                }
            }
            return null;
        }
    }
}
