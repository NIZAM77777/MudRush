using MudRider.Core;
using MudRider.Progression;

namespace MudRider.World
{
    /// <summary>
    /// World unlock rules: default unlock, star thresholds and "complete the previous world" chains.
    /// </summary>
    public class WorldUnlockManager
    {
        private readonly ProgressionManager _progression;
        private readonly GameCatalog _catalog;
        private readonly GameConfig _config;

        public WorldUnlockManager(ProgressionManager progression, GameCatalog catalog, GameConfig config)
        {
            _progression = progression;
            _catalog = catalog;
            _config = config;
        }

        public bool IsUnlocked(WorldData world)
        {
            if (world == null || world.comingSoon)
            {
                return false;
            }

            if (world.unlockedByDefault)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(world.requiresWorldCompleted))
            {
                var required = _catalog.GetWorld(world.requiresWorldCompleted);
                if (required != null && !_progression.IsWorldCompleted(required))
                {
                    return false;
                }
            }

            return _progression.GetTotalStars() >= StarsRequired(world);
        }

        public int StarsRequired(WorldData world)
        {
            if (world == null || world.unlockedByDefault) return 0;
            return world.starsToUnlock >= 0 ? world.starsToUnlock : _config.defaultWorldUnlockStars;
        }

        public string GetLockReason(WorldData world)
        {
            if (world == null) return string.Empty;
            if (world.comingSoon) return "Coming Soon";

            if (!string.IsNullOrEmpty(world.requiresWorldCompleted))
            {
                var required = _catalog.GetWorld(world.requiresWorldCompleted);
                if (required != null && !_progression.IsWorldCompleted(required))
                {
                    return $"Complete {required.displayName}";
                }
            }

            int needed = StarsRequired(world) - _progression.GetTotalStars();
            return needed > 0 ? $"Earn {needed} more stars" : string.Empty;
        }
    }

    /// <summary>Convenience queries over the world list.</summary>
    public class WorldManager
    {
        private readonly GameCatalog _catalog;

        public WorldManager(GameCatalog catalog)
        {
            _catalog = catalog;
        }

        public System.Collections.Generic.IReadOnlyList<WorldData> Worlds => _catalog.worlds;

        public WorldData GetById(string id) => _catalog.GetWorld(id);
    }
}
