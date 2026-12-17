using System.Collections.Generic;
using MudRider.Ads;
using MudRider.Audio;
using MudRider.Bike;
using MudRider.Garage;
using MudRider.Level;
using MudRider.Save;
using MudRider.Terrain;
using MudRider.UI;
using UnityEngine;

namespace MudRider.World
{
    [System.Serializable]
    public class PropEntry
    {
        public string id;
        public GameObject prefab;
    }

    /// <summary>
    /// Single entry point to every piece of authored content: worlds, levels, bikes, upgrades,
    /// surfaces, props, audio and ad configuration. Loaded once from Resources.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Config/Game Catalog", fileName = "GameCatalog")]
    public class GameCatalog : ScriptableObject
    {
        public const string ResourcePath = "Config/GameCatalog";

        public List<WorldData> worlds = new List<WorldData>();
        public List<BikeSpecification> bikes = new List<BikeSpecification>();
        public List<UpgradeData> upgrades = new List<UpgradeData>();
        public List<TerrainSurfaceDefinition> surfaces = new List<TerrainSurfaceDefinition>();
        public List<PropEntry> props = new List<PropEntry>();
        [Tooltip("Particle prefabs by id: dust, mud, splash, crash, coin, sparkle, exhaust, spray.")]
        public List<PropEntry> effects = new List<PropEntry>();

        public GameObject bikeChassisPrefab;
        public GameObject coinPrefab;
        public GameObject checkpointPrefab;
        public GameObject finishLinePrefab;

        public AudioLibrary audioLibrary;
        public AdConfig adConfig;
        public UITheme uiTheme;

        private Dictionary<string, WorldData> _worldLookup;
        private Dictionary<string, LevelData> _levelLookup;
        private Dictionary<string, BikeSpecification> _bikeLookup;
        private Dictionary<UpgradeCategory, UpgradeData> _upgradeLookup;
        private Dictionary<SurfaceType, TerrainSurfaceDefinition> _surfaceLookup;
        private Dictionary<string, GameObject> _propLookup;

        private static GameCatalog _instance;

        public static GameCatalog Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<GameCatalog>(ResourcePath);
                    if (_instance == null)
                    {
                        Debug.LogError("[GameCatalog] Missing Resources/Config/GameCatalog asset. Run MudRider > Build > Generate All Content.");
                        _instance = CreateInstance<GameCatalog>();
                    }
                }

                return _instance;
            }
        }

        private void EnsureLookups()
        {
            if (_worldLookup != null)
            {
                return;
            }

            _worldLookup = new Dictionary<string, WorldData>();
            _levelLookup = new Dictionary<string, LevelData>();
            foreach (var world in worlds)
            {
                if (world == null) continue;
                _worldLookup[world.id] = world;
                foreach (var level in world.levels)
                {
                    if (level != null) _levelLookup[level.id] = level;
                }
            }

            _bikeLookup = new Dictionary<string, BikeSpecification>();
            foreach (var bike in bikes)
            {
                if (bike != null) _bikeLookup[bike.id] = bike;
            }

            _upgradeLookup = new Dictionary<UpgradeCategory, UpgradeData>();
            foreach (var upgrade in upgrades)
            {
                if (upgrade != null) _upgradeLookup[upgrade.category] = upgrade;
            }

            _surfaceLookup = new Dictionary<SurfaceType, TerrainSurfaceDefinition>();
            foreach (var surface in surfaces)
            {
                if (surface != null) _surfaceLookup[surface.surfaceType] = surface;
            }

            _propLookup = new Dictionary<string, GameObject>();
            foreach (var prop in props)
            {
                if (prop != null && !string.IsNullOrEmpty(prop.id) && prop.prefab != null) _propLookup[prop.id] = prop.prefab;
            }
        }

        public void InvalidateLookups()
        {
            _worldLookup = null;
        }

        public WorldData GetWorld(string id)
        {
            EnsureLookups();
            return id != null && _worldLookup.TryGetValue(id, out var world) ? world : null;
        }

        public LevelData GetLevel(string id)
        {
            EnsureLookups();
            return id != null && _levelLookup.TryGetValue(id, out var level) ? level : null;
        }

        public WorldData GetWorldOfLevel(LevelData level)
        {
            return level == null ? null : GetWorld(level.worldId);
        }

        public BikeSpecification GetBike(string id)
        {
            EnsureLookups();
            return id != null && _bikeLookup.TryGetValue(id, out var bike) ? bike : null;
        }

        public UpgradeData GetUpgrade(UpgradeCategory category)
        {
            EnsureLookups();
            return _upgradeLookup.TryGetValue(category, out var upgrade) ? upgrade : null;
        }

        public TerrainSurfaceDefinition GetSurface(SurfaceType type)
        {
            EnsureLookups();
            if (_surfaceLookup.TryGetValue(type, out var def)) return def;
            return _surfaceLookup.TryGetValue(SurfaceType.Dirt, out var dirt) ? dirt : null;
        }

        public GameObject GetProp(string id)
        {
            EnsureLookups();
            return id != null && _propLookup.TryGetValue(id, out var prefab) ? prefab : null;
        }

        public GameObject GetEffect(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null && effects[i].id == id) return effects[i].prefab;
            }
            return null;
        }

        public IEnumerable<LevelData> AllLevels()
        {
            foreach (var world in worlds)
            {
                if (world == null) continue;
                foreach (var level in world.levels)
                {
                    if (level != null) yield return level;
                }
            }
        }
    }
}
