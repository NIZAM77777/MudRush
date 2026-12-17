using MudRider.Bike;
using MudRider.CameraSystem;
using MudRider.Core;
using MudRider.Input;
using MudRider.Level;
using MudRider.UI;
using MudRider.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MudRider.EditorTools
{
    /// <summary>
    /// Builds all six scenes with their full UI hierarchies and wires every serialized reference.
    /// </summary>
    public static class SceneBuilder
    {
        private static UIKit K;
        private static UITheme Theme;
        private static GameCatalog Catalog;

        [MenuItem("MudRider/Build/All Scenes")]
        public static void BuildAll()
        {
            Catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>($"{CatalogGenerator.ResourcesConfig}/GameCatalog.asset");
            Theme = Catalog != null ? Catalog.uiTheme : null;
            if (Theme == null)
            {
                Debug.LogError("[SceneBuilder] Run the catalog generator first (UITheme missing).");
                return;
            }
            K = new UIKit(Theme);
            BuildBoot();
            BuildMainMenu();
            BuildWorldSelection();
            BuildLevelSelection();
            BuildGarage();
            BuildGameplay();
            ProjectSetupTool.ApplySceneList();
            AssetDatabase.SaveAssets();
            EditorHelpers.Log("Scenes built.");
        }

        // ------------------------------------------------------------------ shared

        private static Scene NewScene(string name)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = name;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.55f, 0.55f);
            RenderSettings.fog = false;
            return scene;
        }

        private static void Save(Scene scene, string name)
        {
            string folder = $"Assets/Scenes/{name}";
            EditorHelpers.EnsureFolder(folder);
            EditorSceneManager.SaveScene(scene, $"{folder}/{name}.unity");
        }

        private static Camera MenuCamera(Color clear, Vector3 position, Vector3 lookAt, float fov = 35f)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = clear;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            go.transform.position = position;
            go.transform.LookAt(lookAt);
            go.AddComponent<AudioListener>();
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            return cam;
        }

        private static Light Sun(Vector3 euler, float intensity = 1.2f)
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = new Color(1f, 0.96f, 0.88f);
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(euler);
            return light;
        }

        private static BikePreview PreviewStage(Vector3 position, float yaw = -30f)
        {
            var stage = new GameObject("BikePreview");
            stage.transform.position = position;
            var preview = stage.AddComponent<BikePreview>();
            var mount = new GameObject("Mount").transform;
            mount.SetParent(stage.transform, false);
            EditorHelpers.Set(preview, "mount", mount);
            EditorHelpers.Set(preview, "baseYaw", yaw);
            // Floor disc under the bike.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "Podium";
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            floor.transform.SetParent(stage.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            floor.transform.localScale = new Vector3(3.2f, 0.06f, 3.2f);
            var mat = MaterialGenerator.Prop("MR_Dark");
            if (mat != null) floor.GetComponent<Renderer>().sharedMaterial = mat;
            return preview;
        }

        private static GameObject BackdropQuad(Sprite artwork, Vector3 position, Vector2 size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Backdrop";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.position = position;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mat = new Material(EditorHelpers.UrpUnlit);
            if (artwork != null)
            {
                mat.SetTexture("_BaseMap", artwork.texture);
                mat.mainTexture = artwork.texture;
            }
            mat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 1f));
            string path = $"Assets/Materials/Effects/Backdrop_{(artwork != null ? artwork.name : "Plain")}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null) { EditorHelpers.EnsureFolderOfFile(path); AssetDatabase.CreateAsset(mat, path); existing = mat; }
            else { existing.CopyPropertiesFromMaterial(mat); Object.DestroyImmediate(mat); }
            quad.GetComponent<Renderer>().sharedMaterial = existing;
            quad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return quad;
        }

        private static Sprite Art(string world) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/UI/World_{world}.png");

        // ------------------------------------------------------------------ Boot

        private static void BuildBoot()
        {
            var scene = NewScene("Boot");
            MenuCamera(Theme.background, new Vector3(0f, 0f, -10f), Vector3.zero);
            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            var bg = K.Image("Background", canvas.transform, null, Theme.background);
            UIKit.Stretch(bg.rectTransform);
            var safe = K.SafeArea(canvas.transform);
            var group = safe.gameObject.AddComponent<CanvasGroup>();

            var logo = K.Icon("Logo", safe, Theme.logo, Color.white, new Vector2(300f, 300f));
            UIKit.PlaceCentered(logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(300f, 300f));
            var title = K.Title("Title", safe, "MUD RIDER", 110f);
            title.color = Theme.primary;
            UIKit.PlaceCentered(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1200f, 130f));
            var sub = K.Title("Subtitle", safe, "OFFROAD TRIALS", 48f);
            sub.color = Theme.secondary;
            UIKit.PlaceCentered(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1200f, 70f));
            var studio = K.Label("Studio", safe, "MN7 STUDIOS", 30f, Theme.textMuted, TextAlignmentOptions.Center, true);
            UIKit.PlaceCentered(studio.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(800f, 50f));
            var bar = K.ProgressBar("Loading", safe, new Vector2(620f, 26f), Theme.primary, out var fill);
            UIKit.PlaceCentered(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(620f, 26f));
            var tip = K.Label("Tip", safe, "Hold the right buttons to accelerate and brake, the left buttons to lean.", 26f, Theme.textMuted);
            UIKit.PlaceCentered(tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1400f, 40f));

            var splash = safe.gameObject.AddComponent<SplashScreenUI>();
            EditorHelpers.Set(splash, "group", group);
            EditorHelpers.Set(splash, "progressFill", fill);
            EditorHelpers.Set(splash, "studioLabel", studio);
            EditorHelpers.Set(splash, "logo", logo.rectTransform);

            var boot = new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
            EditorHelpers.Set(boot, "splash", splash);
            Save(scene, "Boot");
        }

        // ------------------------------------------------------------------ Main Menu

        private static void BuildMainMenu()
        {
            var scene = NewScene("MainMenu");
            var cam = MenuCamera(Theme.background, new Vector3(-1.2f, 1.1f, -7.6f), new Vector3(-1.6f, 0.2f, 0f), 32f);
            Sun(new Vector3(40f, -35f, 0f));
            BackdropQuad(Art("MuddyForest"), new Vector3(0f, 1.2f, 7f), new Vector2(26f, 14.6f));
            PreviewStage(new Vector3(-2.2f, 0.1f, 0f), -28f);
            var preview = Object.FindFirstObjectByType<BikePreview>();

            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            var safe = K.SafeArea(canvas.transform);
            safe.gameObject.AddComponent<CanvasGroup>();
            var menu = safe.gameObject.AddComponent<MainMenuUI>();
            EditorHelpers.Set(menu, "scaleIn", false);

            // Title block top-left.
            var title = K.Title("Title", safe, "MUD RIDER", 96f);
            title.color = Theme.primary;
            title.alignment = TextAlignmentOptions.Left;
            UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(60f, -40f), new Vector2(900f, 110f));
            var sub = K.Title("Subtitle", safe, "OFFROAD TRIALS", 40f);
            sub.color = Theme.secondary;
            sub.alignment = TextAlignmentOptions.Left;
            UIKit.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(64f, -150f), new Vector2(900f, 50f));

            K.CoinCounter("Coins", safe, new Vector2(1f, 1f), new Vector2(-40f, -40f));

            // Right column buttons.
            var column = K.Rect("Buttons", safe);
            UIKit.Place(column, new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(520f, 520f));
            column.pivot = new Vector2(1f, 0.5f);
            K.VerticalList(column, 26f, null, TextAnchor.MiddleCenter);
            var play = K.Button("PlayButton", column, "PLAY", new Vector2(520f, 150f), Theme.primary, 64f, Theme.playIcon);
            UIKit.Fixed(play, 520f, 150f);
            play.gameObject.AddComponent<UIPulse>();
            var garage = K.Button("GarageButton", column, "GARAGE", new Vector2(520f, 110f), Theme.panelLight, 46f, Theme.garageIcon);
            UIKit.Fixed(garage, 520f, 110f);
            var settings = K.Button("SettingsButton", column, "SETTINGS", new Vector2(520f, 110f), Theme.panelLight, 46f, Theme.settingsIcon);
            UIKit.Fixed(settings, 520f, 110f);

            // Bottom-left toggles and daily reward.
            var row = K.Rect("BottomRow", safe);
            UIKit.Place(row, new Vector2(0f, 0f), new Vector2(50f, 40f), new Vector2(700f, 110f));
            K.HorizontalList(row, 20f, TextAnchor.MiddleLeft);
            var music = K.IconButton("MusicToggle", row, Theme.musicIcon, 96f);
            UIKit.Fixed(music, 96f, 96f);
            var sound = K.IconButton("SoundToggle", row, Theme.soundIcon, 96f);
            UIKit.Fixed(sound, 96f, 96f);
            var daily = K.Button("DailyRewardButton", row, "DAILY GIFT", new Vector2(300f, 96f), Theme.secondary, 36f, Theme.giftIcon);
            UIKit.Fixed(daily, 300f, 96f);
            K.ButtonLabel(daily).color = Theme.background;
            var badge = K.Image("Badge", daily.transform, Theme.circle, Theme.danger, false);
            UIKit.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(8f, 8f), new Vector2(34f, 34f));
            var badgeLabel = K.Label("Count", badge.transform, "!", 26f, Theme.text, TextAlignmentOptions.Center, true);
            UIKit.Stretch(badgeLabel.rectTransform);

            // Bike name and progress under the preview.
            var bikeName = K.Title("BikeName", safe, "Trail Starter", 44f);
            UIKit.Place(bikeName.rectTransform, new Vector2(0f, 0f), new Vector2(60f, 190f), new Vector2(700f, 60f));
            bikeName.alignment = TextAlignmentOptions.Left;
            var progress = K.Label("Progress", safe, "0 levels  •  0 stars", 30f, Theme.textMuted, TextAlignmentOptions.Left);
            UIKit.Place(progress.rectTransform, new Vector2(0f, 0f), new Vector2(64f, 160f), new Vector2(700f, 40f));
            var version = K.Label("Version", safe, "v1.0.0", 22f, Theme.textMuted, TextAlignmentOptions.Right);
            UIKit.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 16f), new Vector2(300f, 30f));
            version.rectTransform.pivot = new Vector2(1f, 0f);

            // Daily reward panel.
            var dailyPanel = K.Panel("DailyRewardPanel", canvas.transform);
            UIKit.Stretch(dailyPanel.rectTransform);
            dailyPanel.sprite = null;
            dailyPanel.color = new Color(0f, 0f, 0f, 0.7f);
            var dailyBox = K.Panel("Box", dailyPanel.transform);
            UIKit.PlaceCentered(dailyBox.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 520f));
            var dTitle = K.Title("Title", dailyBox.transform, "DAILY REWARD", 56f);
            UIKit.PlaceCentered(dTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(700f, 70f));
            var gift = K.Icon("Gift", dailyBox.transform, Theme.giftIcon, Theme.secondary, new Vector2(150f, 150f));
            UIKit.PlaceCentered(gift.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(150f, 150f));
            var dAmount = K.Title("Amount", dailyBox.transform, "+50", 72f);
            dAmount.color = Theme.coin;
            UIKit.PlaceCentered(dAmount.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(600f, 90f));
            var dStreak = K.Label("Streak", dailyBox.transform, "Day 1 of 7", 30f, Theme.textMuted);
            UIKit.PlaceCentered(dStreak.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -130f), new Vector2(600f, 40f));
            var claim = K.Button("ClaimButton", dailyBox.transform, "CLAIM", new Vector2(320f, 100f), Theme.success, 44f);
            UIKit.PlaceCentered(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(320f, 100f));
            var dClose = K.IconButton("CloseButton", dailyBox.transform, Theme.closeIcon, 72f, Theme.panelLight, true);
            UIKit.Place(dClose.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(72f, 72f));
            dailyPanel.gameObject.SetActive(false);

            var settingsPanel = BuildSettingsScreen(canvas.transform);

            EditorHelpers.Set(menu, "playButton", play);
            EditorHelpers.Set(menu, "garageButton", garage);
            EditorHelpers.Set(menu, "settingsButton", settings);
            EditorHelpers.Set(menu, "dailyRewardButton", daily);
            EditorHelpers.Set(menu, "musicToggleButton", music);
            EditorHelpers.Set(menu, "soundToggleButton", sound);
            EditorHelpers.Set(menu, "musicToggleIcon", music.transform.Find("Icon").GetComponent<Image>());
            EditorHelpers.Set(menu, "soundToggleIcon", sound.transform.Find("Icon").GetComponent<Image>());
            EditorHelpers.Set(menu, "dailyRewardBadge", badge.gameObject);
            EditorHelpers.Set(menu, "settingsPanel", settingsPanel);
            EditorHelpers.Set(menu, "dailyRewardPanel", dailyPanel.gameObject);
            EditorHelpers.Set(menu, "dailyRewardTitle", dTitle);
            EditorHelpers.Set(menu, "dailyRewardAmount", dAmount);
            EditorHelpers.Set(menu, "dailyRewardStreak", dStreak);
            EditorHelpers.Set(menu, "dailyRewardClaimButton", claim);
            EditorHelpers.Set(menu, "dailyRewardCloseButton", dClose);
            EditorHelpers.Set(menu, "bikeNameLabel", bikeName);
            EditorHelpers.Set(menu, "progressLabel", progress);
            EditorHelpers.Set(menu, "bikePreview", preview);
            _ = cam;
            Save(scene, "MainMenu");
        }

        // ------------------------------------------------------------------ Settings (shared)

        private static SettingsUI BuildSettingsScreen(Transform parent)
        {
            var screen = K.Screen<SettingsUI>("SettingsScreen", parent, new Vector2(1240f, 860f), out var panel);
            var title = K.Title("Title", panel, "SETTINGS", 56f);
            UIKit.PlaceCentered(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(800f, 70f));
            var close = K.IconButton("CloseButton", panel, Theme.closeIcon, 76f, Theme.panelLight, true);
            UIKit.Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(76f, 76f));

            float y = -150f;
            Slider Row(string label, Sprite icon, string name)
            {
                var l = K.Label(name + "Label", panel, label, 34f, Theme.text, TextAlignmentOptions.MidlineLeft);
                UIKit.Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(130f, y), new Vector2(380f, 50f));
                l.rectTransform.pivot = new Vector2(0f, 1f);
                var ic = K.Icon(name + "Icon", panel, icon, Theme.secondary, new Vector2(44f, 44f));
                UIKit.Place(ic.rectTransform, new Vector2(0f, 1f), new Vector2(70f, y - 2f), new Vector2(44f, 44f));
                ic.rectTransform.pivot = new Vector2(0f, 1f);
                var s = K.Slider(name, panel, new Vector2(560f, 50f));
                UIKit.Place(s.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(560f, y), new Vector2(560f, 50f));
                s.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
                y -= 84f;
                return s;
            }

            var music = Row("Music volume", Theme.musicIcon, "MusicSlider");
            var sfx = Row("Sound effects", Theme.soundIcon, "SfxSlider");
            var opacity = Row("Button opacity", Theme.throttleIcon, "OpacitySlider");
            var size = Row("Button size", Theme.brakeIcon, "SizeSlider");
            size.minValue = 0.7f; size.maxValue = 1.4f; size.value = 1f;
            opacity.minValue = 0.2f; opacity.maxValue = 1f;

            // Vibration toggle.
            var vibLabel = K.Label("VibrationLabel", panel, "Vibration", 34f, Theme.text, TextAlignmentOptions.MidlineLeft);
            UIKit.Place(vibLabel.rectTransform, new Vector2(0f, 1f), new Vector2(130f, y), new Vector2(380f, 50f));
            vibLabel.rectTransform.pivot = new Vector2(0f, 1f);
            var vib = K.Toggle("VibrationToggle", panel, 56f);
            UIKit.Place(vib.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(560f, y + 2f), new Vector2(56f, 56f));
            vib.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);

            // Quality buttons.
            var qLabel = K.Label("QualityLabel", panel, "Graphics quality", 34f, Theme.text, TextAlignmentOptions.MidlineLeft);
            UIKit.Place(qLabel.rectTransform, new Vector2(0f, 1f), new Vector2(680f, y), new Vector2(380f, 50f));
            qLabel.rectTransform.pivot = new Vector2(0f, 1f);
            var qRow = K.Rect("QualityRow", panel);
            UIKit.Place(qRow, new Vector2(0f, 1f), new Vector2(680f, y - 54f), new Vector2(500f, 64f));
            qRow.pivot = new Vector2(0f, 1f);
            K.HorizontalList(qRow, 12f, TextAnchor.MiddleLeft);
            var low = K.Button("QualityLow", qRow, "LOW", new Vector2(150f, 60f), Theme.panelLight, 28f); UIKit.Fixed(low, 150f, 60f);
            var med = K.Button("QualityMedium", qRow, "MEDIUM", new Vector2(160f, 60f), Theme.panelLight, 28f); UIKit.Fixed(med, 160f, 60f);
            var high = K.Button("QualityHigh", qRow, "HIGH", new Vector2(150f, 60f), Theme.panelLight, 28f); UIKit.Fixed(high, 150f, 60f);

            // Footer buttons.
            var footer = K.Rect("Footer", panel);
            UIKit.PlaceCentered(footer, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1160f, 80f));
            K.HorizontalList(footer, 20f, TextAnchor.MiddleCenter);
            var privacy = K.Button("PrivacyButton", footer, "PRIVACY POLICY", new Vector2(340f, 74f), Theme.panelLight, 28f); UIKit.Fixed(privacy, 340f, 74f);
            var credits = K.Button("CreditsButton", footer, "CREDITS", new Vector2(260f, 74f), Theme.panelLight, 28f); UIKit.Fixed(credits, 260f, 74f);
            var reset = K.Button("ResetButton", footer, "RESET PROGRESS", new Vector2(360f, 74f), Theme.danger, 28f); UIKit.Fixed(reset, 360f, 74f);
            var version = K.Label("Version", panel, "v1.0.0", 24f, Theme.textMuted, TextAlignmentOptions.Right);
            UIKit.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(-30f, 14f), new Vector2(300f, 30f));
            version.rectTransform.pivot = new Vector2(1f, 0f);

            // Credits sub-panel.
            var creditsPanel = K.Panel("CreditsPanel", panel, new Color(0.08f, 0.12f, 0.08f, 0.98f));
            UIKit.Stretch(creditsPanel.rectTransform, 40f);
            var cTitle = K.Title("Title", creditsPanel.transform, "CREDITS", 52f);
            UIKit.PlaceCentered(cTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(700f, 70f));
            var cBody = K.Label("Body", creditsPanel.transform,
                "MUD RIDER: OFFROAD TRIALS\nDeveloped by MN7 Studios\n\nGame design, programming, art and audio: MN7 Studios\nAll 3D models, textures, sound effects and music were created in-house.\n\nBuilt with Unity and the Universal Render Pipeline.\nAds served by Google AdMob.\n\nThank you for playing!",
                30f, Theme.text, TextAlignmentOptions.Center);
            UIKit.Stretch(cBody.rectTransform, 80f);
            cBody.rectTransform.offsetMax = new Vector2(-80f, -130f);
            var cClose = K.Button("CloseButton", creditsPanel.transform, "BACK", new Vector2(260f, 80f), Theme.primary, 34f, null, true);
            UIKit.PlaceCentered(cClose.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(260f, 80f));
            creditsPanel.gameObject.SetActive(false);

            // Confirm reset sub-panel.
            var confirm = K.Panel("ConfirmResetPanel", panel, new Color(0.08f, 0.12f, 0.08f, 0.98f));
            UIKit.PlaceCentered(confirm.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 380f));
            var confTitle = K.Title("Title", confirm.transform, "RESET ALL PROGRESS?", 44f);
            UIKit.PlaceCentered(confTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(760f, 60f));
            var confBody = K.Label("Body", confirm.transform, "Levels, stars, coins, bikes and upgrades will be erased. This cannot be undone.", 30f, Theme.textMuted);
            UIKit.PlaceCentered(confBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(700f, 90f));
            var yes = K.Button("Yes", confirm.transform, "RESET", new Vector2(260f, 84f), Theme.danger, 34f);
            UIKit.PlaceCentered(yes.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-150f, 50f), new Vector2(260f, 84f));
            var no = K.Button("No", confirm.transform, "CANCEL", new Vector2(260f, 84f), Theme.panelLight, 34f, null, true);
            UIKit.PlaceCentered(no.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(150f, 50f), new Vector2(260f, 84f));
            confirm.gameObject.SetActive(false);

            EditorHelpers.Set(screen, "musicSlider", music);
            EditorHelpers.Set(screen, "sfxSlider", sfx);
            EditorHelpers.Set(screen, "vibrationToggle", vib);
            EditorHelpers.Set(screen, "qualityLowButton", low);
            EditorHelpers.Set(screen, "qualityMediumButton", med);
            EditorHelpers.Set(screen, "qualityHighButton", high);
            EditorHelpers.Set(screen, "opacitySlider", opacity);
            EditorHelpers.Set(screen, "sizeSlider", size);
            EditorHelpers.Set(screen, "privacyButton", privacy);
            EditorHelpers.Set(screen, "creditsButton", credits);
            EditorHelpers.Set(screen, "resetProgressButton", reset);
            EditorHelpers.Set(screen, "closeButton", close);
            EditorHelpers.Set(screen, "creditsPanel", creditsPanel.gameObject);
            EditorHelpers.Set(screen, "creditsCloseButton", cClose);
            EditorHelpers.Set(screen, "versionLabel", version);
            EditorHelpers.Set(screen, "confirmResetPanel", confirm.gameObject);
            EditorHelpers.Set(screen, "confirmResetYes", yes);
            EditorHelpers.Set(screen, "confirmResetNo", no);
            EditorHelpers.Set(screen, "qualitySelected", Theme.primary);
            EditorHelpers.Set(screen, "qualityNormal", Theme.panelLight);
            return screen;
        }

        // ------------------------------------------------------------------ World selection

        private static void BuildWorldSelection()
        {
            var scene = NewScene("WorldSelection");
            MenuCamera(Theme.background, new Vector3(0f, 0f, -10f), Vector3.zero);
            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            K.Background(canvas.transform, Art("DesertHills"), new Color(0.35f, 0.35f, 0.4f, 1f));
            var safe = K.SafeArea(canvas.transform);
            safe.gameObject.AddComponent<CanvasGroup>();
            var ui = safe.gameObject.AddComponent<WorldSelectionUI>();
            EditorHelpers.Set(ui, "scaleIn", false);

            K.Header(safe, "SELECT WORLD", out var back);
            var stars = K.Image("TotalStars", safe, Theme.roundedRect, new Color(0f, 0f, 0f, 0.45f));
            UIKit.Place(stars.rectTransform, new Vector2(1f, 1f), new Vector2(-30f, -18f), new Vector2(240f, 84f));
            var starIcon = K.Icon("Icon", stars.transform, Theme.starIcon, Theme.starOn, new Vector2(48f, 48f));
            UIKit.Place(starIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(48f, 48f));
            starIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            var starLabel = K.Label("Label", stars.transform, "0", 40f, Theme.text, TextAlignmentOptions.MidlineRight, true);
            UIKit.Stretch(starLabel.rectTransform);
            starLabel.rectTransform.offsetMin = new Vector2(76f, 0f);
            starLabel.rectTransform.offsetMax = new Vector2(-22f, 0f);

            var container = K.Rect("Cards", safe);
            UIKit.PlaceCentered(container, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(1800f, 720f));
            K.HorizontalList(container, 30f, TextAnchor.MiddleCenter);

            var card = BuildWorldCard(container);
            EditorHelpers.Set(ui, "backButton", back);
            EditorHelpers.Set(ui, "cardContainer", container);
            EditorHelpers.Set(ui, "cardTemplate", card);
            EditorHelpers.Set(ui, "totalStarsLabel", starLabel);
            Save(scene, "WorldSelection");
        }

        private static WorldCardView BuildWorldCard(Transform parent)
        {
            var bg = K.Panel("WorldCard", parent, Theme.panel);
            bg.rectTransform.sizeDelta = new Vector2(400f, 680f);
            UIKit.Fixed(bg, 400f, 680f);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            bg.gameObject.AddComponent<UIButtonSfx>();
            var view = bg.gameObject.AddComponent<WorldCardView>();

            var art = K.Image("Artwork", bg.transform, null, Color.white, false);
            UIKit.Place(art.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(368f, 220f));
            art.preserveAspect = false;
            var tint = K.Image("Tint", bg.transform, Theme.roundedRectSmall, new Color(1f, 1f, 1f, 0.12f));
            UIKit.Place(tint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(368f, 220f));
            var name = K.Title("Name", bg.transform, "World", 40f);
            UIKit.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(370f, 56f));
            var desc = K.Label("Description", bg.transform, "Description", 24f, Theme.textMuted);
            UIKit.Place(desc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(350f, 110f));
            var progressBar = K.ProgressBar("Progress", bg.transform, new Vector2(340f, 24f), Theme.success, out var fill);
            UIKit.Place(progressBar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(340f, 24f));
            var progress = K.Label("ProgressLabel", bg.transform, "0 / 10 levels", 26f, Theme.text);
            UIKit.Place(progress.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(350f, 36f));
            var starsIcon = K.Icon("StarIcon", bg.transform, Theme.starIcon, Theme.starOn, new Vector2(34f, 34f));
            UIKit.PlaceCentered(starsIcon.rectTransform, new Vector2(0.5f, 0f), new Vector2(-50f, 70f), new Vector2(34f, 34f));
            var starsLabel = K.Label("Stars", bg.transform, "0 / 30", 30f, Theme.text, TextAlignmentOptions.MidlineLeft, true);
            UIKit.PlaceCentered(starsLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(75f, 70f), new Vector2(200f, 40f));

            var lockOverlay = K.Image("LockOverlay", bg.transform, Theme.roundedRect, new Color(0.03f, 0.05f, 0.03f, 0.82f));
            UIKit.Stretch(lockOverlay.rectTransform);
            var lockIcon = K.Icon("LockIcon", lockOverlay.transform, Theme.lockIcon, Theme.textMuted, new Vector2(110f, 110f));
            UIKit.PlaceCentered(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(110f, 110f));
            var lockLabel = K.Label("LockLabel", lockOverlay.transform, "Earn 15 stars to unlock", 28f, Theme.secondary, TextAlignmentOptions.Center, true);
            UIKit.PlaceCentered(lockLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(340f, 80f));

            var soon = K.Image("ComingSoon", bg.transform, Theme.roundedRectSmall, Theme.secondary);
            UIKit.PlaceCentered(soon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(300f, 60f));
            soon.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            var soonLabel = K.Label("Label", soon.transform, "COMING SOON", 30f, Theme.background, TextAlignmentOptions.Center, true);
            UIKit.Stretch(soonLabel.rectTransform);

            EditorHelpers.Set(view, "button", button);
            EditorHelpers.Set(view, "artwork", art);
            EditorHelpers.Set(view, "tint", tint);
            EditorHelpers.Set(view, "nameLabel", name);
            EditorHelpers.Set(view, "descriptionLabel", desc);
            EditorHelpers.Set(view, "progressLabel", progress);
            EditorHelpers.Set(view, "starsLabel", starsLabel);
            EditorHelpers.Set(view, "lockOverlay", lockOverlay.gameObject);
            EditorHelpers.Set(view, "lockLabel", lockLabel);
            EditorHelpers.Set(view, "comingSoonBadge", soon.gameObject);
            EditorHelpers.Set(view, "progressFill", fill);
            return view;
        }

        // ------------------------------------------------------------------ Level selection

        private static void BuildLevelSelection()
        {
            var scene = NewScene("LevelSelection");
            MenuCamera(Theme.background, new Vector3(0f, 0f, -10f), Vector3.zero);
            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            K.Background(canvas.transform, Art("MuddyForest"), new Color(0.3f, 0.3f, 0.32f, 1f));
            var safe = K.SafeArea(canvas.transform);
            safe.gameObject.AddComponent<CanvasGroup>();
            var ui = safe.gameObject.AddComponent<LevelSelectionUI>();
            EditorHelpers.Set(ui, "scaleIn", false);

            var title = K.Header(safe, "MUDDY FOREST", out var back);
            var headerTint = title.transform.parent.GetComponent<Image>();
            var progress = K.Label("WorldProgress", title.transform.parent, "0 / 10  •  0 stars", 30f, Theme.text, TextAlignmentOptions.MidlineRight);
            UIKit.Place(progress.rectTransform, new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(500f, 50f));
            progress.rectTransform.pivot = new Vector2(1f, 0.5f);

            var grid = K.Rect("Grid", safe);
            UIKit.PlaceCentered(grid, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1760f, 760f));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(320f, 350f);
            layout.spacing = new Vector2(32f, 32f);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;

            var tile = BuildLevelTile(grid);
            EditorHelpers.Set(ui, "backButton", back);
            EditorHelpers.Set(ui, "worldTitle", title);
            EditorHelpers.Set(ui, "worldProgress", progress);
            EditorHelpers.Set(ui, "headerTint", headerTint);
            EditorHelpers.Set(ui, "gridContainer", grid);
            EditorHelpers.Set(ui, "tileTemplate", tile);
            Save(scene, "LevelSelection");
        }

        private static LevelTileView BuildLevelTile(Transform parent)
        {
            var bg = K.Panel("LevelTile", parent, Theme.panelLight);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            bg.gameObject.AddComponent<UIButtonSfx>();
            var view = bg.gameObject.AddComponent<LevelTileView>();

            var number = K.Title("Number", bg.transform, "1", 92f);
            UIKit.PlaceCentered(number.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(300f, 110f));
            var name = K.Label("Name", bg.transform, "Level", 28f, Theme.text, TextAlignmentOptions.Center, true);
            UIKit.PlaceCentered(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(300f, 40f));
            var stars = K.Stars("Stars", bg.transform, 54f, 8f);
            UIKit.PlaceCentered(stars.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(190f, 54f));
            var best = K.Label("BestTime", bg.transform, "--:--", 26f, Theme.textMuted);
            UIKit.PlaceCentered(best.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(300f, 36f));
            var pipsRow = K.Rect("Difficulty", bg.transform);
            UIKit.PlaceCentered(pipsRow, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(200f, 18f));
            K.HorizontalList(pipsRow, 6f, TextAnchor.MiddleCenter);
            var pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = K.Image("Pip" + i, pipsRow, Theme.circle, Theme.primary, false);
                pip.rectTransform.sizeDelta = new Vector2(16f, 16f);
                UIKit.Fixed(pip, 16f, 16f);
                pips[i] = pip;
            }
            var lockIcon = K.Icon("Lock", bg.transform, Theme.lockIcon, Theme.textMuted, new Vector2(80f, 80f));
            UIKit.PlaceCentered(lockIcon.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(80f, 80f));
            var soon = K.Label("ComingSoon", bg.transform, "COMING\nSOON", 30f, Theme.secondary, TextAlignmentOptions.Center, true);
            UIKit.PlaceCentered(soon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(300f, 90f));

            EditorHelpers.Set(view, "button", button);
            EditorHelpers.Set(view, "background", bg);
            EditorHelpers.Set(view, "numberLabel", number);
            EditorHelpers.Set(view, "nameLabel", name);
            EditorHelpers.Set(view, "bestTimeLabel", best);
            EditorHelpers.Set(view, "stars", stars);
            EditorHelpers.SetArray(view, "difficultyPips", pips);
            EditorHelpers.Set(view, "lockIcon", lockIcon.gameObject);
            EditorHelpers.Set(view, "comingSoonLabel", soon.gameObject);
            EditorHelpers.Set(view, "unlockedColor", Theme.panelLight);
            EditorHelpers.Set(view, "lockedColor", new Color(0.1f, 0.12f, 0.1f, 0.95f));
            EditorHelpers.Set(view, "completedColor", new Color(0.2f, 0.36f, 0.18f, 1f));
            return view;
        }

        // ------------------------------------------------------------------ Garage

        private static void BuildGarage()
        {
            var scene = NewScene("Garage");
            MenuCamera(Theme.background, new Vector3(-1.6f, 1.0f, -7.8f), new Vector3(-2.3f, 0.2f, 0f), 32f);
            Sun(new Vector3(38f, -30f, 0f), 1.3f);
            BackdropQuad(Art("DesertHills"), new Vector3(0f, 1.2f, 7f), new Vector2(26f, 14.6f));
            PreviewStage(new Vector3(-2.9f, 0.1f, 0f), -32f);
            var preview = Object.FindFirstObjectByType<BikePreview>();

            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            var safe = K.SafeArea(canvas.transform);
            safe.gameObject.AddComponent<CanvasGroup>();
            var ui = safe.gameObject.AddComponent<GarageUI>();
            EditorHelpers.Set(ui, "scaleIn", false);

            K.Header(safe, "GARAGE", out var back);
            K.CoinCounter("Coins", safe, new Vector2(1f, 1f), new Vector2(-30f, -18f));

            // Left: bike selector.
            var prev = K.IconButton("PrevBike", safe, Theme.arrowLeftIcon, 96f);
            UIKit.PlaceCentered(prev.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(70f, -40f), new Vector2(96f, 96f));
            var next = K.IconButton("NextBike", safe, Theme.arrowRightIcon, 96f);
            UIKit.PlaceCentered(next.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(900f, -40f), new Vector2(96f, 96f));
            var bikeName = K.Title("BikeName", safe, "Trail Starter", 54f);
            UIKit.PlaceCentered(bikeName.rectTransform, new Vector2(0f, 1f), new Vector2(485f, -170f), new Vector2(700f, 70f));
            var bikeIndex = K.Label("BikeIndex", safe, "1 / 3", 28f, Theme.textMuted);
            UIKit.PlaceCentered(bikeIndex.rectTransform, new Vector2(0f, 1f), new Vector2(485f, -220f), new Vector2(300f, 36f));
            var desc = K.Label("BikeDescription", safe, "", 26f, Theme.text);
            UIKit.PlaceCentered(desc.rectTransform, new Vector2(0f, 0f), new Vector2(485f, 250f), new Vector2(700f, 80f));
            var selected = K.Image("SelectedBadge", safe, Theme.roundedRectSmall, Theme.success);
            UIKit.PlaceCentered(selected.rectTransform, new Vector2(0f, 0f), new Vector2(485f, 320f), new Vector2(240f, 50f));
            var selLabel = K.Label("Label", selected.transform, "SELECTED", 28f, Theme.text, TextAlignmentOptions.Center, true);
            UIKit.Stretch(selLabel.rectTransform);
            var action = K.Button("ActionButton", safe, "SELECT", new Vector2(420f, 110f), Theme.primary, 44f);
            UIKit.PlaceCentered(action.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(485f, 150f), new Vector2(420f, 110f));
            var requirement = K.Label("Requirement", safe, "", 26f, Theme.secondary);
            UIKit.PlaceCentered(requirement.rectTransform, new Vector2(0f, 0f), new Vector2(485f, 70f), new Vector2(700f, 50f));

            // Right: upgrade list.
            var listPanel = K.Panel("UpgradesPanel", safe, new Color(0.05f, 0.08f, 0.05f, 0.82f));
            UIKit.Place(listPanel.rectTransform, new Vector2(1f, 0.5f), new Vector2(-30f, -40f), new Vector2(860f, 760f));
            listPanel.rectTransform.pivot = new Vector2(1f, 0.5f);
            var listTitle = K.Title("Title", listPanel.transform, "UPGRADES", 44f);
            UIKit.PlaceCentered(listTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(600f, 60f));
            var list = K.Rect("UpgradeList", listPanel.transform);
            UIKit.Stretch(list, 20f);
            list.offsetMax = new Vector2(-20f, -90f);
            K.VerticalList(list, 14f, null, TextAnchor.UpperCenter);
            var row = BuildUpgradeRow(list);

            EditorHelpers.Set(ui, "backButton", back);
            EditorHelpers.Set(ui, "prevBikeButton", prev);
            EditorHelpers.Set(ui, "nextBikeButton", next);
            EditorHelpers.Set(ui, "preview", preview);
            EditorHelpers.Set(ui, "bikeNameLabel", bikeName);
            EditorHelpers.Set(ui, "bikeDescriptionLabel", desc);
            EditorHelpers.Set(ui, "bikeIndexLabel", bikeIndex);
            EditorHelpers.Set(ui, "actionButton", action);
            EditorHelpers.Set(ui, "actionLabel", K.ButtonLabel(action));
            EditorHelpers.Set(ui, "actionBackground", action.GetComponent<Image>());
            EditorHelpers.Set(ui, "requirementLabel", requirement);
            EditorHelpers.Set(ui, "selectedBadge", selected.gameObject);
            EditorHelpers.Set(ui, "upgradeContainer", list);
            EditorHelpers.Set(ui, "upgradeTemplate", row);
            EditorHelpers.Set(ui, "buyColor", Theme.primary);
            EditorHelpers.Set(ui, "selectColor", Theme.success);
            EditorHelpers.Set(ui, "disabledColor", Theme.locked);
            Save(scene, "Garage");
        }

        private static UpgradeRowView BuildUpgradeRow(Transform parent)
        {
            var bg = K.Panel("UpgradeRow", parent, Theme.panelLight);
            bg.rectTransform.sizeDelta = new Vector2(800f, 112f);
            UIKit.Fixed(bg, 800f, 112f);
            var view = bg.gameObject.AddComponent<UpgradeRowView>();
            var name = K.Label("Name", bg.transform, "Engine", 32f, Theme.text, TextAlignmentOptions.MidlineLeft, true);
            UIKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -12f), new Vector2(300f, 40f));
            name.rectTransform.pivot = new Vector2(0f, 1f);
            var level = K.Label("Level", bg.transform, "Lv 0 / 5", 24f, Theme.textMuted, TextAlignmentOptions.MidlineLeft);
            UIKit.Place(level.rectTransform, new Vector2(0f, 1f), new Vector2(24f, -56f), new Vector2(200f, 30f));
            level.rectTransform.pivot = new Vector2(0f, 1f);
            var bar = K.ProgressBar("Stat", bg.transform, new Vector2(300f, 18f), Theme.secondary, out var fill);
            UIKit.Place(bar.rectTransform, new Vector2(0f, 0f), new Vector2(24f, 14f), new Vector2(300f, 18f));
            bar.rectTransform.pivot = new Vector2(0f, 0f);
            var pipRow = K.Rect("Pips", bg.transform);
            UIKit.Place(pipRow, new Vector2(0f, 0.5f), new Vector2(350f, 0f), new Vector2(200f, 30f));
            pipRow.pivot = new Vector2(0f, 0.5f);
            K.HorizontalList(pipRow, 8f, TextAnchor.MiddleLeft);
            var pips = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var pip = K.Image("Pip" + i, pipRow, Theme.roundedRectSmall, Theme.secondary);
                pip.rectTransform.sizeDelta = new Vector2(30f, 30f);
                UIKit.Fixed(pip, 30f, 30f);
                pips[i] = pip;
            }
            var buy = K.Button("BuyButton", bg.transform, "", new Vector2(210f, 80f), Theme.primary, 30f);
            UIKit.Place(buy.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(210f, 80f));
            buy.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            var coinIcon = K.Icon("Coin", buy.transform, Theme.coinIcon, Theme.coin, new Vector2(34f, 34f));
            UIKit.Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(34f, 34f));
            coinIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            var cost = K.Label("Cost", buy.transform, "150", 32f, Theme.text, TextAlignmentOptions.Center, true);
            UIKit.Stretch(cost.rectTransform);
            cost.rectTransform.offsetMin = new Vector2(50f, 0f);

            EditorHelpers.Set(view, "nameLabel", name);
            EditorHelpers.Set(view, "levelLabel", level);
            EditorHelpers.Set(view, "statFill", fill);
            EditorHelpers.SetArray(view, "pips", pips);
            EditorHelpers.Set(view, "buyButton", buy);
            EditorHelpers.Set(view, "costLabel", cost);
            EditorHelpers.Set(view, "buyBackground", buy.GetComponent<Image>());
            EditorHelpers.Set(view, "pipOn", Theme.secondary);
            EditorHelpers.Set(view, "pipOff", new Color(1f, 1f, 1f, 0.15f));
            EditorHelpers.Set(view, "buyColor", Theme.primary);
            EditorHelpers.Set(view, "disabledColor", Theme.locked);
            return view;
        }

        // ------------------------------------------------------------------ Gameplay

        private static void BuildGameplay()
        {
            var scene = NewScene("Gameplay");
            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.7f, 0.8f, 0.9f);
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 260f;
            camGo.transform.position = new Vector3(0f, 2f, -13f);
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.antialiasing = AntialiasingMode.None;
            var camController = camGo.AddComponent<BikeCameraController>();

            // Level manager + input
            var managerGo = new GameObject("LevelManager");
            var input = managerGo.AddComponent<BikeInputHandler>();
            var timer = managerGo.AddComponent<LevelTimer>();
            var manager = managerGo.AddComponent<LevelManager>();

            var canvas = K.CreateCanvas("Canvas");
            UIKit.CreateEventSystem();
            var hud = BuildHud(canvas.transform);
            var pause = BuildPauseScreen(canvas.transform);
            var crash = BuildCrashScreen(canvas.transform);
            var complete = BuildLevelCompleteScreen(canvas.transform);
            var settings = BuildSettingsScreen(canvas.transform);
            EditorHelpers.Set(pause, "settingsPanel", settings);

            EditorHelpers.Set(manager, "cameraController", camController);
            EditorHelpers.Set(manager, "inputHandler", input);
            EditorHelpers.Set(manager, "gameplayUI", hud);
            EditorHelpers.Set(manager, "pauseMenu", pause);
            EditorHelpers.Set(manager, "levelCompleteUI", complete);
            EditorHelpers.Set(manager, "crashUI", crash);
            EditorHelpers.Set(manager, "timer", timer);
            Save(scene, "Gameplay");
        }

        private static TouchControlButton ControlButton(Transform parent, string name, Sprite icon, Vector2 anchor, Vector2 pos, float size)
        {
            var bg = K.Image(name, parent, Theme.circle, new Color(0.05f, 0.08f, 0.05f, 0.55f), false);
            bg.raycastTarget = true;
            UIKit.PlaceCentered(bg.rectTransform, anchor, pos, new Vector2(size, size));
            var ring = K.Image("Ring", bg.transform, Theme.circle, new Color(1f, 1f, 1f, 0.18f), false);
            UIKit.Stretch(ring.rectTransform, -6f);
            var ic = K.Icon("Icon", bg.transform, icon, Theme.text, new Vector2(size * 0.5f, size * 0.5f));
            UIKit.PlaceCentered(ic.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.5f, size * 0.5f));
            var btn = bg.gameObject.AddComponent<TouchControlButton>();
            EditorHelpers.Set(btn, "background", bg);
            EditorHelpers.Set(btn, "icon", ic);
            return btn;
        }

        private static GameplayUI BuildHud(Transform parent)
        {
            var root = K.Rect("HUD", parent);
            UIKit.Stretch(root);
            root.gameObject.AddComponent<CanvasGroup>();
            var hud = root.gameObject.AddComponent<GameplayUI>();
            EditorHelpers.Set(hud, "scaleIn", false);
            var safe = K.SafeArea(root);

            // Top bar: timer centre, coins right, level name left, pause top-right.
            var levelLabel = K.Label("LevelName", safe, "Level", 32f, Theme.text, TextAlignmentOptions.MidlineLeft, true);
            UIKit.Place(levelLabel.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(700f, 44f));
            levelLabel.rectTransform.pivot = new Vector2(0f, 1f);
            var timerBg = K.Image("TimerBg", safe, Theme.roundedRect, new Color(0f, 0f, 0f, 0.45f));
            UIKit.PlaceCentered(timerBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(300f, 72f));
            var clock = K.Icon("Clock", timerBg.transform, Theme.clockIcon, Theme.secondary, new Vector2(40f, 40f));
            UIKit.Place(clock.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(40f, 40f));
            clock.rectTransform.pivot = new Vector2(0f, 0.5f);
            var timerLabel = K.Label("Timer", timerBg.transform, "00:00.00", 42f, Theme.text, TextAlignmentOptions.MidlineRight, true);
            UIKit.Stretch(timerLabel.rectTransform);
            timerLabel.rectTransform.offsetMin = new Vector2(64f, 0f);
            timerLabel.rectTransform.offsetMax = new Vector2(-20f, 0f);
            var coinBg = K.Image("CoinBg", safe, Theme.roundedRect, new Color(0f, 0f, 0f, 0.45f));
            UIKit.Place(coinBg.rectTransform, new Vector2(1f, 1f), new Vector2(-130f, -12f), new Vector2(230f, 72f));
            var coinIcon = K.Icon("Coin", coinBg.transform, Theme.coinIcon, Theme.coin, new Vector2(42f, 42f));
            UIKit.Place(coinIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(42f, 42f));
            coinIcon.rectTransform.pivot = new Vector2(0f, 0.5f);
            var coinLabel = K.Label("Coins", coinBg.transform, "0 / 0", 36f, Theme.text, TextAlignmentOptions.MidlineRight, true);
            UIKit.Stretch(coinLabel.rectTransform);
            coinLabel.rectTransform.offsetMin = new Vector2(66f, 0f);
            coinLabel.rectTransform.offsetMax = new Vector2(-18f, 0f);
            var pause = K.IconButton("PauseButton", safe, Theme.pauseIcon, 86f, new Color(0f, 0f, 0f, 0.5f));
            UIKit.Place(pause.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-24f, -8f), new Vector2(86f, 86f));

            // Progress track under the timer.
            var track = K.Image("ProgressTrack", safe, Theme.roundedRectSmall, new Color(0f, 0f, 0f, 0.4f));
            UIKit.PlaceCentered(track.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(640f, 16f));
            var fill = K.Image("Fill", track.transform, Theme.roundedRectSmall, Theme.success);
            UIKit.Stretch(fill.rectTransform, 3f);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            var flag = K.Icon("Flag", track.transform, Theme.flagIcon, Theme.text, new Vector2(30f, 30f));
            UIKit.PlaceCentered(flag.rectTransform, new Vector2(1f, 0.5f), new Vector2(4f, 14f), new Vector2(30f, 30f));
            var marker = K.Icon("Marker", track.transform, Theme.bikeIcon, Theme.secondary, new Vector2(40f, 40f));
            UIKit.PlaceCentered(marker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-320f, 6f), new Vector2(40f, 40f));

            var countdown = K.Title("Countdown", safe, "3", 220f);
            countdown.color = Theme.secondary;
            UIKit.PlaceCentered(countdown.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(900f, 260f));
            var toast = K.Toast(safe);

            // Controls
            var controls = K.Rect("Controls", safe);
            UIKit.Stretch(controls);
            float size = 210f;
            var leanBack = ControlButton(controls, "LeanBack", Theme.leanBackIcon, new Vector2(0f, 0f), new Vector2(150f, 150f), size);
            var leanForward = ControlButton(controls, "LeanForward", Theme.leanForwardIcon, new Vector2(0f, 0f), new Vector2(390f, 150f), size);
            var brake = ControlButton(controls, "Brake", Theme.brakeIcon, new Vector2(1f, 0f), new Vector2(-390f, 150f), size);
            var throttle = ControlButton(controls, "Throttle", Theme.throttleIcon, new Vector2(1f, 0f), new Vector2(-150f, 150f), size);
            brake.GetComponent<Image>().color = new Color(0.45f, 0.08f, 0.05f, 0.6f);
            throttle.GetComponent<Image>().color = new Color(0.08f, 0.35f, 0.08f, 0.6f);

            EditorHelpers.Set(hud, "timerLabel", timerLabel);
            EditorHelpers.Set(hud, "coinLabel", coinLabel);
            EditorHelpers.Set(hud, "levelLabel", levelLabel);
            EditorHelpers.Set(hud, "progressFill", fill);
            EditorHelpers.Set(hud, "progressMarker", marker.rectTransform);
            EditorHelpers.Set(hud, "progressTrack", track.rectTransform);
            EditorHelpers.Set(hud, "countdownLabel", countdown);
            EditorHelpers.Set(hud, "toast", toast);
            EditorHelpers.Set(hud, "pauseButton", pause);
            EditorHelpers.Set(hud, "controlsRoot", controls);
            EditorHelpers.Set(hud, "leanBackButton", leanBack);
            EditorHelpers.Set(hud, "leanForwardButton", leanForward);
            EditorHelpers.Set(hud, "brakeButton", brake);
            EditorHelpers.Set(hud, "throttleButton", throttle);
            return hud;
        }

        private static PauseMenuUI BuildPauseScreen(Transform parent)
        {
            var screen = K.Screen<PauseMenuUI>("PauseScreen", parent, new Vector2(640f, 620f), out var panel);
            var title = K.Title("Title", panel, "PAUSED", 60f);
            UIKit.PlaceCentered(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(600f, 80f));
            var list = K.Rect("Buttons", panel);
            UIKit.PlaceCentered(list, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(520f, 440f));
            K.VerticalList(list, 18f, null, TextAnchor.MiddleCenter);
            var resume = K.Button("ResumeButton", list, "RESUME", new Vector2(520f, 96f), Theme.success, 40f, Theme.playIcon); UIKit.Fixed(resume, 520f, 96f);
            var restart = K.Button("RestartButton", list, "RESTART", new Vector2(520f, 96f), Theme.panelLight, 40f, Theme.restartIcon); UIKit.Fixed(restart, 520f, 96f);
            var settings = K.Button("SettingsButton", list, "SETTINGS", new Vector2(520f, 96f), Theme.panelLight, 40f, Theme.settingsIcon); UIKit.Fixed(settings, 520f, 96f);
            var menu = K.Button("MainMenuButton", list, "MAIN MENU", new Vector2(520f, 96f), Theme.panelLight, 40f, Theme.homeIcon, true); UIKit.Fixed(menu, 520f, 96f);
            EditorHelpers.Set(screen, "resumeButton", resume);
            EditorHelpers.Set(screen, "restartButton", restart);
            EditorHelpers.Set(screen, "settingsButton", settings);
            EditorHelpers.Set(screen, "mainMenuButton", menu);
            return screen;
        }

        private static CrashUI BuildCrashScreen(Transform parent)
        {
            var screen = K.Screen<CrashUI>("CrashScreen", parent, new Vector2(760f, 620f), out var panel);
            var title = K.Title("Title", panel, "WIPEOUT!", 68f);
            title.color = Theme.danger;
            UIKit.PlaceCentered(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(700f, 90f));
            var reason = K.Label("Reason", panel, "You crashed.", 30f, Theme.textMuted);
            UIKit.PlaceCentered(reason.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(680f, 50f));
            var list = K.Rect("Buttons", panel);
            UIKit.PlaceCentered(list, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(600f, 400f));
            K.VerticalList(list, 16f, null, TextAnchor.MiddleCenter);
            var revive = K.Button("ReviveButton", list, "WATCH AD TO CONTINUE", new Vector2(600f, 92f), Theme.secondary, 32f, Theme.videoIcon); UIKit.Fixed(revive, 600f, 92f);
            K.ButtonLabel(revive).color = Theme.background;
            var respawn = K.Button("RespawnButton", list, "RESPAWN AT CHECKPOINT", new Vector2(600f, 92f), Theme.success, 32f, Theme.flagIcon); UIKit.Fixed(respawn, 600f, 92f);
            var restart = K.Button("RestartButton", list, "RESTART LEVEL", new Vector2(600f, 92f), Theme.primary, 32f, Theme.restartIcon); UIKit.Fixed(restart, 600f, 92f);
            var menu = K.Button("MainMenuButton", list, "MAIN MENU", new Vector2(600f, 92f), Theme.panelLight, 32f, Theme.homeIcon, true); UIKit.Fixed(menu, 600f, 92f);
            EditorHelpers.Set(screen, "titleLabel", title);
            EditorHelpers.Set(screen, "reasonLabel", reason);
            EditorHelpers.Set(screen, "restartButton", restart);
            EditorHelpers.Set(screen, "respawnButton", respawn);
            EditorHelpers.Set(screen, "reviveButton", revive);
            EditorHelpers.Set(screen, "mainMenuButton", menu);
            return screen;
        }

        private static LevelCompleteUI BuildLevelCompleteScreen(Transform parent)
        {
            var screen = K.Screen<LevelCompleteUI>("LevelCompleteScreen", parent, new Vector2(980f, 820f), out var panel);
            var title = K.Title("Title", panel, "LEVEL COMPLETE!", 64f);
            title.color = Theme.secondary;
            UIKit.PlaceCentered(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 80f));
            var stars = K.Stars("Stars", panel, 130f, 20f);
            UIKit.PlaceCentered(stars.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(430f, 130f));
            var newRecord = K.Label("NewRecord", panel, "NEW RECORD!", 30f, Theme.success, TextAlignmentOptions.Center, true);
            UIKit.PlaceCentered(newRecord.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(500f, 40f));

            var statsRow = K.Rect("Stats", panel);
            UIKit.PlaceCentered(statsRow, new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(900f, 110f));
            K.HorizontalList(statsRow, 24f, TextAnchor.MiddleCenter);
            TextMeshProUGUI Stat(string name, Sprite icon, string value, out TextMeshProUGUI valueLabel)
            {
                var box = K.Image(name, statsRow, Theme.roundedRectSmall, new Color(0f, 0f, 0f, 0.35f));
                UIKit.Fixed(box, 280f, 100f);
                var ic = K.Icon("Icon", box.transform, icon, Theme.secondary, new Vector2(44f, 44f));
                UIKit.Place(ic.rectTransform, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(44f, 44f));
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                valueLabel = K.Label("Value", box.transform, value, 36f, Theme.text, TextAlignmentOptions.MidlineLeft, true);
                UIKit.Place(valueLabel.rectTransform, new Vector2(0f, 1f), new Vector2(74f, -10f), new Vector2(200f, 50f));
                valueLabel.rectTransform.pivot = new Vector2(0f, 1f);
                var sub = K.Label("Sub", box.transform, "", 22f, Theme.textMuted, TextAlignmentOptions.MidlineLeft);
                UIKit.Place(sub.rectTransform, new Vector2(0f, 0f), new Vector2(74f, 10f), new Vector2(200f, 30f));
                sub.rectTransform.pivot = new Vector2(0f, 0f);
                return sub;
            }
            var targetLabel = Stat("Time", Theme.clockIcon, "00:00.00", out var timeLabel);
            var coinsSub = Stat("Coins", Theme.coinIcon, "0 / 0", out var coinsLabel);
            coinsSub.text = "coins collected";
            var rewardDetail = Stat("Reward", Theme.trophyIcon, "+0", out var rewardLabel);

            var buttons = K.Rect("Buttons", panel);
            UIKit.PlaceCentered(buttons, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(920f, 100f));
            K.HorizontalList(buttons, 20f, TextAnchor.MiddleCenter);
            var levels = K.Button("LevelSelectButton", buttons, "", new Vector2(100f, 100f), Theme.panelLight, 30f, Theme.homeIcon, true); UIKit.Fixed(levels, 100f, 100f);
            var replay = K.Button("ReplayButton", buttons, "", new Vector2(100f, 100f), Theme.panelLight, 30f, Theme.restartIcon); UIKit.Fixed(replay, 100f, 100f);
            var next = K.Button("NextButton", buttons, "NEXT LEVEL", new Vector2(420f, 100f), Theme.success, 40f, Theme.arrowRightIcon); UIKit.Fixed(next, 420f, 100f);
            var dbl = K.Button("DoubleCoinsButton", panel, "DOUBLE REWARD", new Vector2(480f, 84f), Theme.secondary, 32f, Theme.videoIcon);
            UIKit.PlaceCentered(dbl.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(480f, 84f));
            K.ButtonLabel(dbl).color = Theme.background;

            EditorHelpers.Set(screen, "titleLabel", title);
            EditorHelpers.Set(screen, "timeLabel", timeLabel);
            EditorHelpers.Set(screen, "targetLabel", targetLabel);
            EditorHelpers.Set(screen, "coinsLabel", coinsLabel);
            EditorHelpers.Set(screen, "rewardLabel", rewardLabel);
            EditorHelpers.Set(screen, "rewardDetailLabel", rewardDetail);
            EditorHelpers.Set(screen, "newRecordLabel", newRecord);
            EditorHelpers.Set(screen, "stars", stars);
            EditorHelpers.Set(screen, "replayButton", replay);
            EditorHelpers.Set(screen, "nextButton", next);
            EditorHelpers.Set(screen, "levelSelectButton", levels);
            EditorHelpers.Set(screen, "doubleCoinsButton", dbl);
            return screen;
        }
    }
}
