using MudRider.Ads;
using MudRider.Audio;
using MudRider.Economy;
using MudRider.Garage;
using MudRider.Progression;
using MudRider.Save;
using MudRider.World;
using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// Creates and registers every game service in dependency order. Called once by GameManager.
    /// </summary>
    public static class ServiceInitializer
    {
        public static void Initialize(GameManager host)
        {
            GameServices.Clear();

            var config = GameConfig.Instance;
            Physics2D.gravity = config.gravity;

            var catalog = GameCatalog.Instance;
            GameServices.Register(config);
            GameServices.Register(catalog);

            var stateManager = new GameStateManager();
            GameServices.Register(stateManager);

            var saveManager = new SaveManager();
            saveManager.Load();
            GameServices.Register(saveManager);

            var settings = new SettingsManager(saveManager);
            GameServices.Register(settings);

            var currency = new CurrencyManager(saveManager);
            GameServices.Register(currency);

            var progression = new ProgressionManager(saveManager, catalog, config);
            GameServices.Register(progression);

            var levelUnlock = new LevelUnlockManager(progression, catalog);
            GameServices.Register(levelUnlock);

            var worldUnlock = new WorldUnlockManager(progression, catalog, config);
            GameServices.Register(worldUnlock);

            var rewards = new RewardManager(currency, progression, config);
            GameServices.Register(rewards);

            var daily = new DailyRewardManager(saveManager, currency, config);
            GameServices.Register(daily);

            var bikeSelection = new BikeSelectionManager(saveManager, catalog);
            GameServices.Register(bikeSelection);

            var upgrades = new BikeUpgradeManager(saveManager, currency, catalog);
            GameServices.Register(upgrades);

            var garage = new GarageManager(bikeSelection, upgrades, currency, progression, catalog);
            GameServices.Register(garage);

            var sceneLoader = host.GetComponent<SceneLoader>();
            if (sceneLoader == null)
            {
                sceneLoader = host.gameObject.AddComponent<SceneLoader>();
            }
            GameServices.Register(sceneLoader);

            var audio = host.GetComponentInChildren<AudioManager>();
            if (audio == null)
            {
                var audioGo = new GameObject("AudioManager");
                audioGo.transform.SetParent(host.transform, false);
                audio = audioGo.AddComponent<AudioManager>();
            }
            audio.Initialize(settings, catalog.audioLibrary);
            GameServices.Register(audio);

            var ads = host.GetComponentInChildren<AdManager>();
            if (ads == null)
            {
                var adsGo = new GameObject("AdManager");
                adsGo.transform.SetParent(host.transform, false);
                ads = adsGo.AddComponent<AdManager>();
            }
            ads.Initialize(catalog.adConfig, config, saveManager);
            GameServices.Register(ads);

            settings.ApplyAll();
            GameServices.MarkReady();
            Debug.Log("[ServiceInitializer] All services registered.");
        }
    }
}
