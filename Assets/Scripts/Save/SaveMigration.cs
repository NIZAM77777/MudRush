using UnityEngine;

namespace MudRider.Save
{
    /// <summary>
    /// Upgrades older save files to the current layout, one version step at a time.
    /// </summary>
    public static class SaveMigration
    {
        public static SaveData Migrate(SaveData data)
        {
            if (data == null)
            {
                return CreateDefault();
            }

            if (data.version > SaveData.CurrentVersion)
            {
                Debug.LogWarning($"[SaveMigration] Save version {data.version} is newer than supported {SaveData.CurrentVersion}. Loading as-is.");
                return Sanitize(data);
            }

            while (data.version < SaveData.CurrentVersion)
            {
                switch (data.version)
                {
                    // Example for the future:
                    // case 1: MigrateV1ToV2(data); break;
                    default:
                        data.version++;
                        break;
                }
            }

            return Sanitize(data);
        }

        public static SaveData CreateDefault()
        {
            var data = new SaveData
            {
                createdUtc = System.DateTime.UtcNow.ToString("o"),
                lastSavedUtc = System.DateTime.UtcNow.ToString("o")
            };
            return data;
        }

        /// <summary>Repairs null collections and impossible values so a damaged file never breaks the game.</summary>
        public static SaveData Sanitize(SaveData data)
        {
            if (data.unlockedBikeIds == null) data.unlockedBikeIds = new System.Collections.Generic.List<string>();
            if (data.bikeUpgrades == null) data.bikeUpgrades = new System.Collections.Generic.List<BikeUpgradeRecord>();
            if (data.levels == null) data.levels = new System.Collections.Generic.List<LevelRecord>();
            if (data.completedWorldIds == null) data.completedWorldIds = new System.Collections.Generic.List<string>();
            if (data.rewardedWorldIds == null) data.rewardedWorldIds = new System.Collections.Generic.List<string>();
            if (data.settings == null) data.settings = new SettingsData();

            if (!data.unlockedBikeIds.Contains("trail_starter"))
            {
                data.unlockedBikeIds.Add("trail_starter");
            }

            if (string.IsNullOrEmpty(data.selectedBikeId) || !data.unlockedBikeIds.Contains(data.selectedBikeId))
            {
                data.selectedBikeId = "trail_starter";
            }

            if (data.coins < 0) data.coins = 0;

            for (int i = data.levels.Count - 1; i >= 0; i--)
            {
                var l = data.levels[i];
                if (l == null || string.IsNullOrEmpty(l.levelId))
                {
                    data.levels.RemoveAt(i);
                    continue;
                }

                l.stars = Mathf.Clamp(l.stars, 0, 3);
                if (l.bestCoins < 0) l.bestCoins = 0;
                if (l.stars > 0) l.completed = true;
            }

            data.settings.musicVolume = Mathf.Clamp01(data.settings.musicVolume);
            data.settings.sfxVolume = Mathf.Clamp01(data.settings.sfxVolume);
            data.settings.graphicsQuality = Mathf.Clamp(data.settings.graphicsQuality, 0, 2);
            data.settings.buttonOpacity = Mathf.Clamp(data.settings.buttonOpacity, 0.2f, 1f);
            data.settings.buttonSize = Mathf.Clamp(data.settings.buttonSize, 0.7f, 1.4f);

            return data;
        }
    }
}
