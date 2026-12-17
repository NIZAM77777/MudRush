using System.Collections.Generic;
using MudRider.Utilities;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Applies every project level setting the game needs: identity, orientation, layers, tags,
    /// 2D physics, quality levels and the scene list. Safe to run repeatedly.
    /// </summary>
    public static class ProjectSetupTool
    {
        public const string CompanyName = "MN7 Studios";
        public const string ProductName = "MUD RIDER: OFFROAD TRIALS";
        public const string PackageId = "com.mn7studios.mudrider";
        public const string Version = "1.0.0";
        public const int BundleVersionCode = 1;

        public static readonly string[] SceneNames = { "Boot", "MainMenu", "WorldSelection", "LevelSelection", "Garage", "Gameplay" };

        private static readonly (int index, string name)[] Layers =
        {
            (GameLayers.Ground, "Ground"),
            (GameLayers.BikeChassis, "BikeChassis"),
            (GameLayers.Wheel, "Wheel"),
            (GameLayers.Rider, "Rider"),
            (GameLayers.Obstacle, "Obstacle"),
            (GameLayers.Collectible, "Collectible"),
            (GameLayers.Trigger, "Trigger"),
            (GameLayers.Water, "Water"),
            (GameLayers.Props, "Props"),
            (GameLayers.Debris, "Debris"),
        };

        private static readonly string[] Tags =
        {
            GameLayers.TagGround, GameLayers.TagObstacle, GameLayers.TagHazard, GameLayers.TagCoin, GameLayers.TagCheckpoint,
            GameLayers.TagFinish, GameLayers.TagWater, GameLayers.TagKillZone, GameLayers.TagBike
        };

        [MenuItem("MudRider/Setup/Apply Project Settings")]
        public static void Apply()
        {
            ApplyIdentity();
            ApplyLayersAndTags();
            ApplyPhysics2D();
            ApplyQuality();
            ApplyAndroid();
            ApplyDefines();
            ApplySceneList();
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Project settings applied.");
        }

        public const string AdMobDefine = "MUDRIDER_ADMOB";

        /// <summary>Enables the AdMob code path only when the Google Mobile Ads plugin is present in the project.</summary>
        public static void ApplyDefines()
        {
            bool hasPlugin = AssetDatabase.IsValidFolder("Assets/GoogleMobileAds");
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.Standalone })
            {
                PlayerSettings.GetScriptingDefineSymbols(target, out string[] current);
                var set = new System.Collections.Generic.List<string>(current ?? new string[0]);
                bool changed = false;
                if (hasPlugin && !set.Contains(AdMobDefine)) { set.Add(AdMobDefine); changed = true; }
                if (!hasPlugin && set.Remove(AdMobDefine)) changed = true;
                if (changed) PlayerSettings.SetScriptingDefineSymbols(target, set.ToArray());
            }
            EditorHelpers.Log(hasPlugin ? "AdMob plugin detected: MUDRIDER_ADMOB enabled." : "AdMob plugin not present: MUDRIDER_ADMOB disabled (Mock ads).");
        }

        public static void ApplyIdentity()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFit;
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.accelerometerFrequency = 0;
            PlayerSettings.Android.blitType = AndroidBlitType.Auto;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.Android.ARCoreEnabled = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            EditorUserBuildSettings.buildAppBundle = true;
        }

        public static void ApplyLayersAndTags()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layersProp = tagManager.FindProperty("layers");
            foreach (var (index, name) in Layers)
            {
                var element = layersProp.GetArrayElementAtIndex(index);
                element.stringValue = name;
            }

            var tagsProp = tagManager.FindProperty("tags");
            var existing = new HashSet<string>();
            for (int i = 0; i < tagsProp.arraySize; i++) existing.Add(tagsProp.GetArrayElementAtIndex(i).stringValue);
            foreach (var tag in Tags)
            {
                if (existing.Contains(tag)) continue;
                tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ApplyPhysics2D()
        {
            Physics2D.gravity = new Vector2(0f, -20f);
            Physics2D.velocityIterations = 10;
            Physics2D.positionIterations = 4;
            Physics2D.defaultContactOffset = 0.01f;
            Physics2D.queriesHitTriggers = true;
            Physics2D.callbacksOnDisable = true;
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            Time.fixedDeltaTime = 1f / 60f;
            Time.maximumDeltaTime = 1f / 20f;

            // Collision matrix. Start with everything colliding, then carve out exceptions.
            for (int a = 0; a < 32; a++)
            {
                for (int b = a; b < 32; b++)
                {
                    Physics2D.IgnoreLayerCollision(a, b, false);
                }
            }
            int[] bikeParts = { GameLayers.BikeChassis, GameLayers.Wheel, GameLayers.Rider };
            // Bike parts never collide with each other.
            foreach (var a in bikeParts)
            foreach (var b in bikeParts)
                Physics2D.IgnoreLayerCollision(a, b, true);
            // Props are purely decorative.
            for (int l = 0; l < 32; l++) Physics2D.IgnoreLayerCollision(GameLayers.Props, l, true);
            // Debris (ragdolled rider) only hits the ground and obstacles.
            for (int l = 0; l < 32; l++)
            {
                bool keep = l == GameLayers.Ground || l == GameLayers.Obstacle || l == GameLayers.Debris;
                Physics2D.IgnoreLayerCollision(GameLayers.Debris, l, !keep);
            }
            // Triggers / collectibles / water only react to the bike.
            foreach (var trig in new[] { GameLayers.Trigger, GameLayers.Collectible, GameLayers.Water })
            {
                for (int l = 0; l < 32; l++)
                {
                    bool keep = l == GameLayers.BikeChassis || l == GameLayers.Wheel || l == GameLayers.Rider;
                    Physics2D.IgnoreLayerCollision(trig, l, !keep);
                }
            }
            // Rider (trigger head) ignores collectibles so coins are counted by chassis/wheels only.
            Physics2D.IgnoreLayerCollision(GameLayers.Rider, GameLayers.Collectible, true);
            // Ground vs ground / obstacle vs ground stays on (dynamic logs rest on terrain).
        }

        public static void ApplyQuality()
        {
            // Rename / create three levels: Low, Medium, High. The URP template ships "Mobile" and "PC".
            var qualitySettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qualitySettings.FindProperty("m_QualitySettings");
            string[] names = { "Low", "Medium", "High" };
            while (levels.arraySize < 3)
            {
                levels.InsertArrayElementAtIndex(levels.arraySize);
            }
            while (levels.arraySize > 3)
            {
                levels.DeleteArrayElementAtIndex(levels.arraySize - 1);
            }
            var mobileAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            var pcAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var lowAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/Low_RPAsset.asset");
            for (int i = 0; i < 3; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = names[i];
                level.FindPropertyRelative("pixelLightCount").intValue = i == 0 ? 1 : (i == 1 ? 2 : 4);
                level.FindPropertyRelative("shadows").intValue = i == 0 ? 0 : (i == 1 ? 1 : 2);
                level.FindPropertyRelative("shadowResolution").intValue = i == 0 ? 0 : (i == 1 ? 1 : 2);
                level.FindPropertyRelative("shadowDistance").floatValue = i == 0 ? 0f : (i == 1 ? 40f : 70f);
                level.FindPropertyRelative("shadowCascades").intValue = 1;
                level.FindPropertyRelative("antiAliasing").intValue = i == 2 ? 2 : 0;
                level.FindPropertyRelative("anisotropicTextures").intValue = i == 0 ? 0 : 1;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = i == 0 ? 1 : 0;
                level.FindPropertyRelative("softParticles").boolValue = false;
                level.FindPropertyRelative("realtimeReflectionProbes").boolValue = false;
                level.FindPropertyRelative("vSyncCount").intValue = 0;
                level.FindPropertyRelative("lodBias").floatValue = i == 0 ? 0.7f : 1f;
                level.FindPropertyRelative("particleRaycastBudget").intValue = i == 0 ? 16 : 64;
                level.FindPropertyRelative("skinWeights").intValue = 2;
                var rp = level.FindPropertyRelative("customRenderPipeline");
                rp.objectReferenceValue = i == 0 ? (lowAsset != null ? lowAsset : mobileAsset) : (i == 1 ? mobileAsset : pcAsset);
            }
            // Default level for Android: Medium.
            var perPlatform = qualitySettings.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < perPlatform.arraySize; i++)
            {
                var entry = perPlatform.GetArrayElementAtIndex(i);
                var key = entry.FindPropertyRelative("first").stringValue;
                entry.FindPropertyRelative("second").intValue = key == "Android" ? 1 : 2;
            }
            qualitySettings.FindProperty("m_CurrentQuality").intValue = 1;
            qualitySettings.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void ApplyAndroid()
        {
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC, TextureCompressionFormat.ETC2 };
        }

        public static void ApplySceneList()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var name in SceneNames)
            {
                string path = $"Assets/Scenes/{name}/{name}.unity";
                if (System.IO.File.Exists(path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }
            if (scenes.Count > 0) EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
