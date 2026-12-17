using System;
using System.Collections.Generic;

namespace MudRider.Save
{
    /// <summary>
    /// Serializable save file. Bump <see cref="CurrentVersion"/> and add a step in
    /// <see cref="SaveMigration"/> whenever the layout changes.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string createdUtc;
        public string lastSavedUtc;

        public int coins;
        public string selectedBikeId = "trail_starter";
        public List<string> unlockedBikeIds = new List<string> { "trail_starter" };
        public List<BikeUpgradeRecord> bikeUpgrades = new List<BikeUpgradeRecord>();
        public List<LevelRecord> levels = new List<LevelRecord>();
        public List<string> completedWorldIds = new List<string>();
        public List<string> rewardedWorldIds = new List<string>();

        public int totalLevelCompletions;
        public int interstitialCounter;
        public string lastInterstitialUtc;

        public string lastDailyRewardUtc;
        public int dailyRewardStreak;

        public SettingsData settings = new SettingsData();

        public LevelRecord GetLevel(string levelId, bool createIfMissing)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i].levelId == levelId)
                {
                    return levels[i];
                }
            }

            if (!createIfMissing)
            {
                return null;
            }

            var record = new LevelRecord { levelId = levelId };
            levels.Add(record);
            return record;
        }

        public BikeUpgradeRecord GetBikeUpgrades(string bikeId, bool createIfMissing)
        {
            for (int i = 0; i < bikeUpgrades.Count; i++)
            {
                if (bikeUpgrades[i].bikeId == bikeId)
                {
                    return bikeUpgrades[i];
                }
            }

            if (!createIfMissing)
            {
                return null;
            }

            var record = new BikeUpgradeRecord { bikeId = bikeId };
            bikeUpgrades.Add(record);
            return record;
        }
    }

    [Serializable]
    public class LevelRecord
    {
        public string levelId;
        public bool completed;
        public int stars;
        public float bestTime = -1f;
        public int bestCoins;
        public int completions;
    }

    [Serializable]
    public class BikeUpgradeRecord
    {
        public string bikeId;
        public int engine;
        public int maxSpeed;
        public int suspension;
        public int grip;
        public int brakes;

        public int Get(UpgradeCategory category)
        {
            switch (category)
            {
                case UpgradeCategory.Engine: return engine;
                case UpgradeCategory.MaxSpeed: return maxSpeed;
                case UpgradeCategory.Suspension: return suspension;
                case UpgradeCategory.Grip: return grip;
                case UpgradeCategory.Brakes: return brakes;
                default: return 0;
            }
        }

        public void Set(UpgradeCategory category, int level)
        {
            switch (category)
            {
                case UpgradeCategory.Engine: engine = level; break;
                case UpgradeCategory.MaxSpeed: maxSpeed = level; break;
                case UpgradeCategory.Suspension: suspension = level; break;
                case UpgradeCategory.Grip: grip = level; break;
                case UpgradeCategory.Brakes: brakes = level; break;
            }
        }
    }

    [Serializable]
    public class SettingsData
    {
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public bool vibration = true;
        public int graphicsQuality = 1; // 0 low, 1 medium, 2 high
        public float buttonOpacity = 0.75f;
        public float buttonSize = 1f;
        public bool hasChosenQuality;
    }

    public enum UpgradeCategory
    {
        Engine = 0,
        MaxSpeed = 1,
        Suspension = 2,
        Grip = 3,
        Brakes = 4
    }
}
