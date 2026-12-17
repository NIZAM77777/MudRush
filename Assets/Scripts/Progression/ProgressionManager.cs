using System;
using MudRider.Core;
using MudRider.Level;
using MudRider.Save;
using MudRider.World;
using UnityEngine;

namespace MudRider.Progression
{
    /// <summary>
    /// Records level results and exposes progress queries (stars, best times, world completion).
    /// </summary>
    public class ProgressionManager
    {
        private readonly SaveManager _save;
        private readonly GameCatalog _catalog;
        private readonly GameConfig _config;

        public event Action<LevelData, LevelRecord> OnLevelRecordChanged;

        public ProgressionManager(SaveManager save, GameCatalog catalog, GameConfig config)
        {
            _save = save;
            _catalog = catalog;
            _config = config;
        }

        public LevelRecord GetRecord(LevelData level)
        {
            return level == null ? null : _save.Data.GetLevel(level.id, false);
        }

        public bool IsCompleted(LevelData level)
        {
            var record = GetRecord(level);
            return record != null && record.completed;
        }

        public int GetStars(LevelData level)
        {
            var record = GetRecord(level);
            return record?.stars ?? 0;
        }

        public float GetBestTime(LevelData level)
        {
            var record = GetRecord(level);
            return record != null ? record.bestTime : -1f;
        }

        public int GetWorldStars(WorldData world)
        {
            if (world == null) return 0;
            int total = 0;
            foreach (var level in world.levels)
            {
                total += GetStars(level);
            }
            return total;
        }

        public int GetWorldCompletedCount(WorldData world)
        {
            if (world == null) return 0;
            int total = 0;
            foreach (var level in world.levels)
            {
                if (IsCompleted(level)) total++;
            }
            return total;
        }

        public bool IsWorldCompleted(WorldData world)
        {
            if (world == null || world.AvailableLevelCount == 0) return false;
            foreach (var level in world.levels)
            {
                if (level != null && level.isAvailable && !IsCompleted(level)) return false;
            }
            return true;
        }

        public int GetTotalStars()
        {
            int total = 0;
            foreach (var world in _catalog.worlds)
            {
                total += GetWorldStars(world);
            }
            return total;
        }

        public int GetTotalCompletedLevels()
        {
            int total = 0;
            foreach (var world in _catalog.worlds)
            {
                total += GetWorldCompletedCount(world);
            }
            return total;
        }

        /// <summary>
        /// Stores a result. Returns a summary describing what improved so the reward system can pay out
        /// exactly once for each new achievement.
        /// </summary>
        public LevelResultDelta RecordResult(LevelData level, int stars, float time, int coinsCollected)
        {
            var record = _save.Data.GetLevel(level.id, true);
            var delta = new LevelResultDelta
            {
                firstCompletion = !record.completed,
                previousStars = record.stars,
                newStars = Mathf.Max(record.stars, stars)
            };

            record.completed = true;
            record.completions++;
            record.stars = delta.newStars;
            if (record.bestTime < 0f || time < record.bestTime)
            {
                delta.newBestTime = true;
                record.bestTime = time;
            }
            if (coinsCollected > record.bestCoins)
            {
                record.bestCoins = coinsCollected;
            }

            _save.Data.totalLevelCompletions++;
            _save.MarkDirty();

            var world = _catalog.GetWorldOfLevel(level);
            if (world != null && IsWorldCompleted(world) && !_save.Data.completedWorldIds.Contains(world.id))
            {
                _save.Data.completedWorldIds.Add(world.id);
                delta.worldJustCompleted = world;
            }

            OnLevelRecordChanged?.Invoke(level, record);
            return delta;
        }

        public bool HasWorldRewardBeenPaid(WorldData world)
        {
            return world != null && _save.Data.rewardedWorldIds.Contains(world.id);
        }

        public void MarkWorldRewardPaid(WorldData world)
        {
            if (world == null || _save.Data.rewardedWorldIds.Contains(world.id)) return;
            _save.Data.rewardedWorldIds.Add(world.id);
            _save.MarkDirty();
        }

        public int TotalLevelCompletions => _save.Data.totalLevelCompletions;
    }

    public class LevelResultDelta
    {
        public bool firstCompletion;
        public int previousStars;
        public int newStars;
        public bool newBestTime;
        public WorldData worldJustCompleted;

        public int NewStarsEarned => Mathf.Max(0, newStars - previousStars);
    }
}
