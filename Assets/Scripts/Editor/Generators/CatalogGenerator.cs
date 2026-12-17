using System.Collections.Generic;
using MudRider.Ads;
using MudRider.Audio;
using MudRider.Bike;
using MudRider.Core;
using MudRider.Garage;
using MudRider.Level;
using MudRider.Save;
using MudRider.Terrain;
using MudRider.UI;
using MudRider.World;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Creates and links every ScriptableObject: surfaces, bikes, upgrades, worlds, config, audio library,
    /// ad config, UI theme and the GameCatalog in Resources/Config.
    /// </summary>
    public static class CatalogGenerator
    {
        public const string SOFolder = "Assets/ScriptableObjects";
        public const string ResourcesConfig = "Assets/Resources/Config";

        [MenuItem("MudRider/Generate/Catalog & Data")]
        public static void GenerateAll()
        {
            var surfaces = GenerateSurfaces();
            var bikes = GenerateBikes();
            var upgrades = GenerateUpgrades();
            var worlds = GenerateWorlds();
            var config = GenerateConfig();
            var audio = GenerateAudioLibrary();
            var ads = GenerateAdConfig();
            var theme = GenerateTheme();

            var catalog = EditorHelpers.LoadOrCreate<GameCatalog>($"{ResourcesConfig}/GameCatalog.asset");
            catalog.worlds = worlds;
            catalog.bikes = bikes;
            catalog.upgrades = upgrades;
            catalog.surfaces = surfaces;
            catalog.props = new List<PropEntry>();
            foreach (var spec in PropPrefabBuilder.Props)
            {
                var prefab = PropPrefabBuilder.Load(spec.id);
                if (prefab != null) catalog.props.Add(new PropEntry { id = spec.id, prefab = prefab });
            }
            catalog.effects = new List<PropEntry>();
            foreach (var id in EffectPrefabBuilder.Ids)
            {
                var prefab = EffectPrefabBuilder.Load(id);
                if (prefab != null) catalog.effects.Add(new PropEntry { id = id, prefab = prefab });
            }
            catalog.bikeChassisPrefab = BikePrefabBuilder.Chassis;
            catalog.coinPrefab = PropPrefabBuilder.Coin;
            catalog.checkpointPrefab = PropPrefabBuilder.Checkpoint;
            catalog.finishLinePrefab = PropPrefabBuilder.Finish;
            catalog.audioLibrary = audio;
            catalog.adConfig = ads;
            catalog.uiTheme = theme;
            catalog.InvalidateLookups();
            EditorUtility.SetDirty(catalog);
            _ = config;
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Catalog generated.");
        }

        // ------------------------------------------------------------------ surfaces

        private struct SurfaceSpec
        {
            public SurfaceType type; public string name; public string texture; public float grip, accel, resistance, spin, rate; public Color particle; public string effect;
        }

        private static readonly SurfaceSpec[] Surfaces =
        {
            new SurfaceSpec { type = SurfaceType.Dirt, name = "Dirt", texture = "Dirt", grip = 1f, accel = 1f, resistance = 0f, spin = 0.1f, rate = 22f, particle = new Color(0.5f, 0.38f, 0.22f), effect = "dust" },
            new SurfaceSpec { type = SurfaceType.Mud, name = "Mud", texture = "Mud", grip = 0.62f, accel = 0.72f, resistance = 2.2f, spin = 0.8f, rate = 34f, particle = new Color(0.32f, 0.21f, 0.11f), effect = "mud" },
            new SurfaceSpec { type = SurfaceType.Sand, name = "Sand", texture = "Sand", grip = 0.8f, accel = 0.78f, resistance = 1.6f, spin = 0.6f, rate = 36f, particle = new Color(0.86f, 0.72f, 0.48f), effect = "sand" },
            new SurfaceSpec { type = SurfaceType.Rock, name = "Rock", texture = "Rock", grip = 1.12f, accel = 1.05f, resistance = 0f, spin = 0f, rate = 8f, particle = new Color(0.55f, 0.53f, 0.5f), effect = "dust" },
            new SurfaceSpec { type = SurfaceType.Ice, name = "Ice", texture = "Ice", grip = 0.22f, accel = 0.9f, resistance = 0f, spin = 1f, rate = 10f, particle = new Color(0.85f, 0.92f, 1f), effect = "snow" },
            new SurfaceSpec { type = SurfaceType.Water, name = "Water", texture = "Water", grip = 0.5f, accel = 0.6f, resistance = 3.5f, spin = 0.7f, rate = 40f, particle = new Color(0.7f, 0.85f, 0.95f), effect = "splash" },
            new SurfaceSpec { type = SurfaceType.Wood, name = "Wood", texture = "Wood", grip = 0.95f, accel = 1f, resistance = 0f, spin = 0.05f, rate = 6f, particle = new Color(0.6f, 0.45f, 0.25f), effect = "dust" },
            new SurfaceSpec { type = SurfaceType.Snow, name = "Snow", texture = "Snow", grip = 0.55f, accel = 0.7f, resistance = 2f, spin = 0.75f, rate = 36f, particle = new Color(0.95f, 0.97f, 1f), effect = "snow" },
            new SurfaceSpec { type = SurfaceType.Grass, name = "Grass", texture = "Grass", grip = 0.92f, accel = 0.95f, resistance = 0.4f, spin = 0.2f, rate = 18f, particle = new Color(0.35f, 0.5f, 0.2f), effect = "dust" },
        };

        public static List<TerrainSurfaceDefinition> GenerateSurfaces()
        {
            var list = new List<TerrainSurfaceDefinition>();
            foreach (var s in Surfaces)
            {
                var def = EditorHelpers.LoadOrCreate<TerrainSurfaceDefinition>($"{SOFolder}/Terrain/Surface_{s.name}.asset");
                def.surfaceType = s.type;
                def.displayName = s.name;
                def.gripMultiplier = s.grip;
                def.accelerationMultiplier = s.accel;
                def.rollingResistance = s.resistance;
                def.wheelSpinFactor = s.spin;
                def.physicsMaterial = MaterialGenerator.Physics(s.name);
                def.topMaterial = s.type == SurfaceType.Water ? AssetDatabase.LoadAssetAtPath<Material>($"{MaterialGenerator.TerrainFolder}/Water_Surface.mat") : MaterialGenerator.Terrain(s.texture);
                def.sideMaterial = MaterialGenerator.Terrain(s.texture, true);
                def.particleColor = s.particle;
                def.particleRate = s.rate;
                def.particleEffectId = s.effect;
                def.rollingLoop = AudioGenerator.Clip(AudioGenerator.BikeFolder, "WheelRollLoop");
                def.enterSound = s.type == SurfaceType.Water ? AudioGenerator.Clip(AudioGenerator.EnvFolder, "WaterSplash")
                    : s.type == SurfaceType.Mud ? AudioGenerator.Clip(AudioGenerator.EnvFolder, "MudSplash")
                    : s.type == SurfaceType.Wood ? AudioGenerator.Clip(AudioGenerator.EnvFolder, "WoodCreak") : null;
                EditorUtility.SetDirty(def);
                list.Add(def);
            }
            return list;
        }

        // ------------------------------------------------------------------ bikes

        public static List<BikeSpecification> GenerateBikes()
        {
            var list = new List<BikeSpecification>();
            // Trail Starter: forgiving, slower.
            {
                var b = EditorHelpers.LoadOrCreate<BikeSpecification>($"{SOFolder}/Bikes/Bike_TrailStarter.asset");
                b.id = "trail_starter"; b.displayName = "Trail Starter"; b.sortOrder = 0;
                b.description = "A forgiving trail bike with soft suspension. Perfect for learning the ropes.";
                b.unlockedByDefault = true; b.priceCoins = 0; b.starsRequired = 0;
                b.visualPrefab = BikePrefabBuilder.Visual("trail_starter");
                b.bodyColor = BikePrefabBuilder.Bikes[0].body; b.accentColor = BikePrefabBuilder.Bikes[0].accent; b.riderColor = BikePrefabBuilder.Bikes[0].rider;
                b.wheelRadius = 0.38f; b.rearWheelOffset = new Vector2(-0.72f, -0.32f); b.frontWheelOffset = new Vector2(0.78f, -0.32f); b.centerOfMassOffset = new Vector2(-0.04f, -0.12f);
                b.chassisMass = 36f; b.wheelMass = 4f; b.gravityScale = 1f;
                b.motorTorque = 480f; b.maxWheelSpeed = 2100f; b.brakeTorque = 1300f; b.wheelAngularDrag = 0.6f;
                b.suspensionFrequency = 4.2f; b.suspensionDamping = 0.72f; b.grip = 1.3f;
                b.groundLeanTorque = 300f; b.airControlTorque = 520f; b.maxAngularVelocity = 250f; b.airAutoLevelStrength = 0.7f;
                b.landingImpactThreshold = 17f;
                b.ratingAcceleration = 0.4f; b.ratingSpeed = 0.35f; b.ratingSuspension = 0.55f; b.ratingGrip = 0.6f; b.ratingBrakes = 0.45f;
                EditorUtility.SetDirty(b); list.Add(b);
            }
            // Dirt Pro: balanced, faster.
            {
                var b = EditorHelpers.LoadOrCreate<BikeSpecification>($"{SOFolder}/Bikes/Bike_DirtPro.asset");
                b.id = "dirt_pro"; b.displayName = "Dirt Pro"; b.sortOrder = 1;
                b.description = "A competition motocross bike. Quicker, stiffer and more responsive in the air.";
                b.unlockedByDefault = false; b.priceCoins = 1800; b.starsRequired = 12;
                b.visualPrefab = BikePrefabBuilder.Visual("dirt_pro");
                b.bodyColor = BikePrefabBuilder.Bikes[1].body; b.accentColor = BikePrefabBuilder.Bikes[1].accent; b.riderColor = BikePrefabBuilder.Bikes[1].rider;
                b.wheelRadius = 0.38f; b.rearWheelOffset = new Vector2(-0.72f, -0.32f); b.frontWheelOffset = new Vector2(0.78f, -0.32f); b.centerOfMassOffset = new Vector2(-0.02f, -0.1f);
                b.chassisMass = 34f; b.wheelMass = 3.8f; b.gravityScale = 1f;
                b.motorTorque = 560f; b.maxWheelSpeed = 2500f; b.brakeTorque = 1600f; b.wheelAngularDrag = 0.55f;
                b.suspensionFrequency = 4.8f; b.suspensionDamping = 0.68f; b.grip = 1.25f;
                b.groundLeanTorque = 340f; b.airControlTorque = 600f; b.maxAngularVelocity = 280f; b.airAutoLevelStrength = 0.5f;
                b.landingImpactThreshold = 17.5f;
                b.ratingAcceleration = 0.6f; b.ratingSpeed = 0.6f; b.ratingSuspension = 0.6f; b.ratingGrip = 0.55f; b.ratingBrakes = 0.6f;
                EditorUtility.SetDirty(b); list.Add(b);
            }
            // Extreme Rider: fastest, demanding.
            {
                var b = EditorHelpers.LoadOrCreate<BikeSpecification>($"{SOFolder}/Bikes/Bike_ExtremeRider.asset");
                b.id = "extreme_rider"; b.displayName = "Extreme Rider"; b.sortOrder = 2;
                b.description = "Factory freestyle machine. Massive power and air control, but it punishes mistakes.";
                b.unlockedByDefault = false; b.priceCoins = 4200; b.starsRequired = 30;
                b.visualPrefab = BikePrefabBuilder.Visual("extreme_rider");
                b.bodyColor = BikePrefabBuilder.Bikes[2].body; b.accentColor = BikePrefabBuilder.Bikes[2].accent; b.riderColor = BikePrefabBuilder.Bikes[2].rider;
                b.wheelRadius = 0.38f; b.rearWheelOffset = new Vector2(-0.72f, -0.32f); b.frontWheelOffset = new Vector2(0.78f, -0.32f); b.centerOfMassOffset = new Vector2(0f, -0.08f);
                b.chassisMass = 33f; b.wheelMass = 3.6f; b.gravityScale = 1f;
                b.motorTorque = 660f; b.maxWheelSpeed = 2900f; b.brakeTorque = 1900f; b.wheelAngularDrag = 0.5f;
                b.suspensionFrequency = 5.4f; b.suspensionDamping = 0.65f; b.grip = 1.2f;
                b.groundLeanTorque = 380f; b.airControlTorque = 700f; b.maxAngularVelocity = 320f; b.airAutoLevelStrength = 0.35f;
                b.landingImpactThreshold = 18f;
                b.ratingAcceleration = 0.85f; b.ratingSpeed = 0.85f; b.ratingSuspension = 0.7f; b.ratingGrip = 0.5f; b.ratingBrakes = 0.75f;
                EditorUtility.SetDirty(b); list.Add(b);
            }
            return list;
        }

        // ------------------------------------------------------------------ upgrades

        public static List<UpgradeData> GenerateUpgrades()
        {
            var list = new List<UpgradeData>();
            (UpgradeCategory cat, string name, string desc, string icon, int baseCost)[] defs =
            {
                (UpgradeCategory.Engine, "Engine", "More torque for harder acceleration and steeper climbs.", "Engine", 150),
                (UpgradeCategory.MaxSpeed, "Max Speed", "Taller gearing raises the top speed.", "Speed", 180),
                (UpgradeCategory.Suspension, "Suspension", "Stiffer, better damped forks absorb bigger landings.", "Suspension", 140),
                (UpgradeCategory.Grip, "Grip", "Softer tyre compound bites harder on mud, sand and ice.", "Grip", 160),
                (UpgradeCategory.Brakes, "Brakes", "Larger discs stop you faster and hold on descents.", "Brakes", 120),
            };
            foreach (var d in defs)
            {
                var u = EditorHelpers.LoadOrCreate<UpgradeData>($"{SOFolder}/Upgrades/Upgrade_{d.cat}.asset");
                u.category = d.cat; u.displayName = d.name; u.description = d.desc; u.maxLevel = 5; u.baseCost = d.baseCost; u.costGrowth = 1.55f;
                u.icon = Icon(d.icon);
                EditorUtility.SetDirty(u);
                list.Add(u);
            }
            return list;
        }

        // ------------------------------------------------------------------ worlds

        public static List<WorldData> GenerateWorlds()
        {
            var list = new List<WorldData>();
            {
                var w = EditorHelpers.LoadOrCreate<WorldData>($"{SOFolder}/Worlds/World_MuddyForest.asset");
                w.id = "muddy_forest"; w.displayName = "Muddy Forest"; w.theme = WorldTheme.MuddyForest; w.sortOrder = 0; w.comingSoon = false;
                w.description = "Mud, roots and rickety bridges deep in the woods.";
                w.unlockedByDefault = true; w.starsToUnlock = 0; w.requiresWorldCompleted = "";
                w.levels = Levels("MuddyForest", 1, "forest");
                w.artwork = Sprite("Assets/Art/UI/World_MuddyForest.png");
                w.primaryColor = new Color(0.22f, 0.42f, 0.18f); w.accentColor = new Color(0.55f, 0.36f, 0.18f);
                w.skyTopColor = new Color(0.32f, 0.52f, 0.78f); w.skyBottomColor = new Color(0.78f, 0.86f, 0.82f);
                w.fogColor = new Color(0.62f, 0.74f, 0.70f); w.fogStart = 30f; w.fogEnd = 110f;
                w.sunColor = new Color(1f, 0.95f, 0.82f); w.sunIntensity = 1.25f; w.sunRotation = new Vector3(42f, -30f, 0f);
                w.ambientColor = new Color(0.48f, 0.55f, 0.5f);
                w.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialGenerator.TerrainFolder}/Water_Swamp.mat");
                w.surfaceMaterials = new List<SurfaceMaterialOverride>
                {
                    new SurfaceMaterialOverride { surface = SurfaceType.Dirt, topMaterial = MaterialGenerator.Terrain("Grass"), sideMaterial = MaterialGenerator.Terrain("Dirt", true) },
                };
                w.decorations = new List<DecorationRule>
                {
                    new DecorationRule { propId = "tree_pine", spacing = 9f, zMin = 5f, zMax = 11f, scaleMin = 0.9f, scaleMax = 1.4f, maxSlope = 35f },
                    new DecorationRule { propId = "tree_pine_tall", spacing = 16f, zMin = 9f, zMax = 14f, scaleMin = 0.9f, scaleMax = 1.2f, maxSlope = 35f },
                    new DecorationRule { propId = "tree_round", spacing = 14f, zMin = 4f, zMax = 9f, scaleMin = 0.8f, scaleMax = 1.2f, maxSlope = 35f },
                    new DecorationRule { propId = "bush", spacing = 7f, zMin = 2.2f, zMax = 4f, scaleMin = 0.7f, scaleMax = 1.3f, maxSlope = 40f },
                    new DecorationRule { propId = "bush", spacing = 15f, zMin = 2.5f, zMax = 3.5f, scaleMin = 0.6f, scaleMax = 1f, maxSlope = 40f, foreground = true },
                    new DecorationRule { propId = "fern", spacing = 11f, zMin = 2f, zMax = 3.5f, scaleMin = 0.8f, scaleMax = 1.2f, maxSlope = 45f },
                };
                w.gameplayMusic = AudioGenerator.Clip(AudioGenerator.MusicFolder, "OffroadDrive");
                EditorUtility.SetDirty(w); list.Add(w);
            }
            {
                var w = EditorHelpers.LoadOrCreate<WorldData>($"{SOFolder}/Worlds/World_DesertHills.asset");
                w.id = "desert_hills"; w.displayName = "Desert Hills"; w.theme = WorldTheme.DesertHills; w.sortOrder = 1; w.comingSoon = false;
                w.description = "Scorching dunes, canyon drops and sun-baked rock.";
                w.unlockedByDefault = false; w.starsToUnlock = 15; w.requiresWorldCompleted = "";
                w.levels = Levels("DesertHills", 11, "desert");
                w.artwork = Sprite("Assets/Art/UI/World_DesertHills.png");
                w.primaryColor = new Color(0.78f, 0.52f, 0.30f); w.accentColor = new Color(0.95f, 0.70f, 0.30f);
                w.skyTopColor = new Color(0.30f, 0.52f, 0.88f); w.skyBottomColor = new Color(0.98f, 0.84f, 0.62f);
                w.fogColor = new Color(0.92f, 0.78f, 0.60f); w.fogStart = 35f; w.fogEnd = 130f;
                w.sunColor = new Color(1f, 0.93f, 0.78f); w.sunIntensity = 1.5f; w.sunRotation = new Vector3(55f, -20f, 0f);
                w.ambientColor = new Color(0.62f, 0.55f, 0.48f);
                w.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialGenerator.TerrainFolder}/Water_Surface.mat");
                w.surfaceMaterials = new List<SurfaceMaterialOverride>
                {
                    new SurfaceMaterialOverride { surface = SurfaceType.Rock, topMaterial = MaterialGenerator.Terrain("DesertRock"), sideMaterial = MaterialGenerator.Terrain("DesertRock", true) },
                    new SurfaceMaterialOverride { surface = SurfaceType.Sand, topMaterial = MaterialGenerator.Terrain("Sand"), sideMaterial = MaterialGenerator.Terrain("Sand", true) },
                    new SurfaceMaterialOverride { surface = SurfaceType.Dirt, topMaterial = MaterialGenerator.Terrain("Sand"), sideMaterial = MaterialGenerator.Terrain("Sand", true) },
                };
                w.decorations = new List<DecorationRule>
                {
                    new DecorationRule { propId = "cactus_tall", spacing = 13f, zMin = 4f, zMax = 10f, scaleMin = 0.8f, scaleMax = 1.3f, maxSlope = 30f },
                    new DecorationRule { propId = "cactus_small", spacing = 9f, zMin = 2.2f, zMax = 5f, scaleMin = 0.7f, scaleMax = 1.2f, maxSlope = 35f },
                    new DecorationRule { propId = "mesa_rock", spacing = 22f, zMin = 10f, zMax = 16f, scaleMin = 1f, scaleMax = 1.8f, maxSlope = 25f },
                    new DecorationRule { propId = "mesa_rock_large", spacing = 40f, zMin = 14f, zMax = 20f, scaleMin = 1f, scaleMax = 1.6f, maxSlope = 25f },
                    new DecorationRule { propId = "rock_desert_small", spacing = 12f, zMin = 2.5f, zMax = 5f, scaleMin = 0.6f, scaleMax = 1.1f, maxSlope = 35f },
                    new DecorationRule { propId = "cactus_small", spacing = 18f, zMin = 2.5f, zMax = 3.5f, scaleMin = 0.6f, scaleMax = 0.9f, maxSlope = 35f, foreground = true },
                };
                w.gameplayMusic = AudioGenerator.Clip(AudioGenerator.MusicFolder, "OffroadDrive");
                EditorUtility.SetDirty(w); list.Add(w);
            }
            {
                var w = EditorHelpers.LoadOrCreate<WorldData>($"{SOFolder}/Worlds/World_SnowMountain.asset");
                w.id = "snow_mountain"; w.displayName = "Snow Mountain"; w.theme = WorldTheme.SnowMountain; w.sortOrder = 2; w.comingSoon = true;
                w.description = "Ice, powder and glacier gaps high above the clouds. Coming soon.";
                w.unlockedByDefault = false; w.starsToUnlock = 36; w.requiresWorldCompleted = "desert_hills";
                w.levels = Levels("SnowMountain", 21, "snow");
                w.artwork = Sprite("Assets/Art/UI/World_SnowMountain.png");
                w.primaryColor = new Color(0.55f, 0.65f, 0.80f); w.accentColor = new Color(0.9f, 0.95f, 1f);
                w.skyTopColor = new Color(0.40f, 0.55f, 0.85f); w.skyBottomColor = new Color(0.88f, 0.92f, 0.98f);
                w.fogColor = new Color(0.85f, 0.9f, 0.96f); w.fogStart = 25f; w.fogEnd = 100f;
                w.sunColor = new Color(0.95f, 0.97f, 1f); w.sunIntensity = 1.3f; w.sunRotation = new Vector3(35f, -40f, 0f);
                w.ambientColor = new Color(0.6f, 0.66f, 0.76f);
                w.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialGenerator.TerrainFolder}/Water_Icy.mat");
                w.surfaceMaterials = new List<SurfaceMaterialOverride>
                {
                    new SurfaceMaterialOverride { surface = SurfaceType.Dirt, topMaterial = MaterialGenerator.Terrain("Snow"), sideMaterial = MaterialGenerator.Terrain("Snow", true) },
                };
                w.decorations = new List<DecorationRule>
                {
                    new DecorationRule { propId = "tree_snow", spacing = 10f, zMin = 5f, zMax = 12f, scaleMin = 0.9f, scaleMax = 1.4f, maxSlope = 35f },
                    new DecorationRule { propId = "snow_rock", spacing = 14f, zMin = 2.5f, zMax = 6f, scaleMin = 0.6f, scaleMax = 1.2f, maxSlope = 35f },
                };
                w.gameplayMusic = AudioGenerator.Clip(AudioGenerator.MusicFolder, "OffroadDrive");
                EditorUtility.SetDirty(w); list.Add(w);
            }
            {
                var w = EditorHelpers.LoadOrCreate<WorldData>($"{SOFolder}/Worlds/World_JungleChallenge.asset");
                w.id = "jungle_challenge"; w.displayName = "Jungle Challenge"; w.theme = WorldTheme.JungleChallenge; w.sortOrder = 3; w.comingSoon = true;
                w.description = "Rapids, temple steps and tangled roots. Coming soon.";
                w.unlockedByDefault = false; w.starsToUnlock = 60; w.requiresWorldCompleted = "snow_mountain";
                w.levels = Levels("JungleChallenge", 31, "jungle");
                w.artwork = Sprite("Assets/Art/UI/World_JungleChallenge.png");
                w.primaryColor = new Color(0.15f, 0.40f, 0.20f); w.accentColor = new Color(0.95f, 0.60f, 0.20f);
                w.skyTopColor = new Color(0.25f, 0.55f, 0.62f); w.skyBottomColor = new Color(0.80f, 0.90f, 0.72f);
                w.fogColor = new Color(0.55f, 0.72f, 0.58f); w.fogStart = 20f; w.fogEnd = 90f;
                w.sunColor = new Color(1f, 0.97f, 0.85f); w.sunIntensity = 1.2f; w.sunRotation = new Vector3(50f, -25f, 0f);
                w.ambientColor = new Color(0.42f, 0.55f, 0.45f);
                w.waterMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialGenerator.TerrainFolder}/Water_Surface.mat");
                w.surfaceMaterials = new List<SurfaceMaterialOverride>
                {
                    new SurfaceMaterialOverride { surface = SurfaceType.Grass, topMaterial = MaterialGenerator.Terrain("Jungle"), sideMaterial = MaterialGenerator.Terrain("Dirt", true) },
                };
                w.decorations = new List<DecorationRule>
                {
                    new DecorationRule { propId = "palm_tree", spacing = 10f, zMin = 5f, zMax = 12f, scaleMin = 0.9f, scaleMax = 1.4f, maxSlope = 35f },
                    new DecorationRule { propId = "fern", spacing = 6f, zMin = 2f, zMax = 4f, scaleMin = 0.8f, scaleMax = 1.4f, maxSlope = 45f },
                    new DecorationRule { propId = "tree_round", spacing = 14f, zMin = 6f, zMax = 10f, scaleMin = 0.9f, scaleMax = 1.3f, maxSlope = 35f },
                };
                w.gameplayMusic = AudioGenerator.Clip(AudioGenerator.MusicFolder, "OffroadDrive");
                EditorUtility.SetDirty(w); list.Add(w);
            }
            return list;
        }

        private static List<LevelData> Levels(string folder, int firstNumber, string prefix)
        {
            var list = new List<LevelData>();
            for (int i = 0; i < 10; i++)
            {
                var level = LevelDataGenerator.Load(folder, firstNumber + i, $"{prefix}_{i + 1:00}");
                if (level != null) list.Add(level);
                else Debug.LogWarning($"[CatalogGenerator] Missing level {prefix}_{i + 1:00}");
            }
            return list;
        }

        // ------------------------------------------------------------------ config / audio / ads / theme

        public static GameConfig GenerateConfig()
        {
            var c = EditorHelpers.LoadOrCreate<GameConfig>($"{ResourcesConfig}/GameConfig.asset");
            c.gameTitle = "MUD RIDER: OFFROAD TRIALS";
            c.studioName = "MN7 Studios";
            c.gravity = new Vector2(0f, -20f);
            EditorUtility.SetDirty(c);
            return c;
        }

        public static AudioLibrary GenerateAudioLibrary()
        {
            var lib = EditorHelpers.LoadOrCreate<AudioLibrary>($"{SOFolder}/Config/AudioLibrary.asset");
            string B = AudioGenerator.BikeFolder, E = AudioGenerator.EnvFolder, U = AudioGenerator.UIFolder, M = AudioGenerator.MusicFolder;
            lib.menuMusic = AudioGenerator.Clip(M, "MenuTheme");
            lib.gameplayMusic = AudioGenerator.Clip(M, "OffroadDrive");
            lib.engineLoop = AudioGenerator.Clip(B, "EngineLoop");
            lib.engineIdleLoop = AudioGenerator.Clip(B, "EngineIdleLoop");
            lib.brakeSqueal = AudioGenerator.Clip(B, "BrakeSqueal");
            lib.wheelRollLoop = AudioGenerator.Clip(B, "WheelRollLoop");
            lib.jump = AudioGenerator.Clip(B, "Jump");
            lib.landing = AudioGenerator.Clip(B, "Landing");
            lib.crash = AudioGenerator.Clip(B, "Crash");
            lib.suspensionThud = AudioGenerator.Clip(B, "SuspensionThud");
            lib.mudSplash = AudioGenerator.Clip(E, "MudSplash");
            lib.waterSplash = AudioGenerator.Clip(E, "WaterSplash");
            lib.woodCreak = AudioGenerator.Clip(E, "WoodCreak");
            lib.rockHit = AudioGenerator.Clip(E, "RockHit");
            lib.coinCollect = AudioGenerator.Clip(U, "CoinCollect");
            lib.checkpoint = AudioGenerator.Clip(U, "Checkpoint");
            lib.levelComplete = AudioGenerator.Clip(U, "LevelComplete");
            lib.starEarned = AudioGenerator.Clip(U, "StarEarned");
            lib.countdownTick = AudioGenerator.Clip(U, "CountdownTick");
            lib.countdownGo = AudioGenerator.Clip(U, "CountdownGo");
            lib.buttonClick = AudioGenerator.Clip(U, "ButtonClick");
            lib.buttonBack = AudioGenerator.Clip(U, "ButtonBack");
            lib.purchase = AudioGenerator.Clip(U, "Purchase");
            lib.unlock = AudioGenerator.Clip(U, "Unlock");
            lib.error = AudioGenerator.Clip(U, "Error");
            lib.rewardCoins = AudioGenerator.Clip(U, "RewardCoins");
            EditorUtility.SetDirty(lib);
            return lib;
        }

        public static AdConfig GenerateAdConfig()
        {
            var ads = EditorHelpers.LoadOrCreate<AdConfig>($"{SOFolder}/Config/AdConfig.asset", a =>
            {
                a.providerMode = AdConfig.ProviderMode.AdMob;
                a.useTestAds = true;
            });
            // Always keep test ads on in the generated project; a real id must be entered by the developer.
            ads.useTestAds = true;
            ads.rewardedReviveEnabled = true;
            ads.rewardedDoubleCoinsEnabled = true;
            ads.interstitialsEnabled = true;
            ads.bannerOnMainMenu = false;
            ads.interstitialMinLevelCompletions = 3;
            ads.requestConsent = true;
            EditorUtility.SetDirty(ads);
            return ads;
        }

        public static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
        public static Sprite Icon(string name) => Sprite($"{TextureGenerator.IconFolder}/Icon_{name}.png");

        public static TMP_FontAsset DefaultFont()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font == null)
            {
                var guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
                if (guids.Length > 0) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return font;
        }

        public static UITheme GenerateTheme()
        {
            var t = EditorHelpers.LoadOrCreate<UITheme>($"{SOFolder}/Config/UITheme.asset");
            var font = DefaultFont();
            t.titleFont = font;
            t.bodyFont = font;
            t.roundedRect = Sprite("Assets/Art/UI/RoundedRect.png");
            t.roundedRectSmall = Sprite("Assets/Art/UI/RoundedRectSmall.png");
            t.circle = Sprite("Assets/Art/UI/Circle.png");
            t.logo = Sprite("Assets/Art/UI/Logo_Emblem.png");
            t.coinIcon = Icon("Coin"); t.starIcon = Icon("Star"); t.lockIcon = Icon("Lock"); t.playIcon = Icon("Play"); t.pauseIcon = Icon("Pause");
            t.restartIcon = Icon("Restart"); t.homeIcon = Icon("Home"); t.settingsIcon = Icon("Settings"); t.garageIcon = Icon("Garage"); t.giftIcon = Icon("Gift");
            t.arrowLeftIcon = Icon("ArrowLeft"); t.arrowRightIcon = Icon("ArrowRight"); t.throttleIcon = Icon("Throttle"); t.brakeIcon = Icon("Brake");
            t.leanBackIcon = Icon("LeanBack"); t.leanForwardIcon = Icon("LeanForward"); t.clockIcon = Icon("Clock"); t.flagIcon = Icon("Flag");
            t.musicIcon = Icon("Music"); t.soundIcon = Icon("Sound"); t.bikeIcon = Icon("Bike"); t.checkIcon = Icon("Check"); t.closeIcon = Icon("Close");
            t.videoIcon = Icon("Video"); t.trophyIcon = Icon("Trophy");
            EditorUtility.SetDirty(t);
            return t;
        }
    }
}
