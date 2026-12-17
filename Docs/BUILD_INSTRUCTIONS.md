# MUD RIDER: OFFROAD TRIALS — Build Instructions

Developer: MN7 Studios · Engine: Unity 6000.3.11f1 (URP 17.3) · Target: Android (ARM64 + ARMv7, IL2CPP)

> No Android build was produced by the automated pipeline (per the developer's instruction). The project
> is configured so that a build can be made in the Editor with the steps below.

## 1. Prerequisites

| Item | Version / note |
|------|----------------|
| Unity Hub + Unity Editor | 6000.3.11f1 with **Android Build Support**, **Android SDK & NDK Tools**, **OpenJDK** modules |
| Git | any recent version (repository root = project folder) |
| Google Mobile Ads Unity plugin | v11.7.0 (`GoogleMobileAds-v11.7.0.unitypackage`), see §4 |
| Blender (optional) | 5.2 — only needed to regenerate the 3D models (`BlenderScripts/build_models.py`) |

## 2. Opening the project

1. Clone the repository and open the folder with Unity Hub (Editor 6000.3.11f1).
2. The first import takes a few minutes (URP shaders, generated audio, FBX models).
3. If the console shows missing generated content (empty `Assets/Prefabs`, `Assets/ScriptableObjects`, scenes), run
   **MudRider ▸ Build ▸ Generate All Content**. This regenerates textures, materials, audio, prefabs, level data,
   the catalog and all six scenes from code. Individual steps are available under the **MudRider** menu.
4. Verify **File ▸ Build Profiles** lists the scenes in this order: `Boot, MainMenu, WorldSelection, LevelSelection, Garage, Gameplay`
   (`MudRider ▸ Setup ▸ Apply Project Settings` restores the list and every project setting used by the game).

## 3. Player settings applied by the project (for reference)

* Company **MN7 Studios**, product **MUD RIDER: OFFROAD TRIALS**, package **com.mn7studios.mudrider**
* Version `1.0.0`, bundle version code `1`
* Orientation: landscape only (left + right, auto-rotation between the two)
* Scripting backend IL2CPP, .NET Standard 2.1, target architectures ARM64 + ARMv7, **Android App Bundle (AAB)**
* Minimum API level 25 (Android 7.1), target API = highest installed SDK
* Graphics: Vulkan + OpenGL ES 3, Linear colour space, texture compression ASTC
* Input System (new) only; Physics 2D gravity `(0, -20)`; custom layers 6–15 and tags (see `GameLayers.cs`)
* Quality levels Low / Medium / High (Medium default on Android)

## 4. Ads (Google AdMob) — test mode

The game ships with the `AdManager` abstraction. Without the plugin it falls back to the **Mock** provider
(a fake fullscreen overlay, so every reward/continue flow still works). To enable real AdMob test ads:

1. Download `GoogleMobileAds-v11.7.0.unitypackage` from
   <https://github.com/googleads/googleads-mobile-unity/releases/tag/v11.7.0> and import it (**Assets ▸ Import Package ▸ Custom Package**).
2. When the External Dependency Manager asks, allow **Android Resolver ▸ Resolve** (Gradle dependencies).
3. **Assets ▸ Google Mobile Ads ▸ Settings**: set the Android App ID to the **test** app id
   `ca-app-pub-3940256099942544~3347511713` (never ship with this id).
4. **Edit ▸ Project Settings ▸ Player ▸ Android ▸ Scripting Define Symbols**: add `MUDRIDER_ADMOB` (the project
   setup tool adds it automatically when the plugin is detected).
5. `Assets/ScriptableObjects/Config/AdConfig.asset` keeps `Use Test Ads = true` and the Google test unit ids
   (interstitial `ca-app-pub-3940256099942544/1033173712`, rewarded `ca-app-pub-3940256099942544/5224354917`).
   Replace them with the production ids only for the release build, and keep **test devices** registered while testing.
6. Never click live ads during testing; use test ads only.

## 5. Signing

1. **Edit ▸ Project Settings ▸ Player ▸ Android ▸ Publishing Settings ▸ Keystore Manager** → *Create New ▸ Anywhere*.
2. Store the keystore **outside** the repository and back it up; the repository never contains keys or passwords.
3. Fill in the key alias/passwords in Publishing Settings (they are stored locally, not committed) or use
   Play App Signing with an upload key.

## 6. Building

1. **File ▸ Build Profiles ▸ Android** (make sure *Switch Platform* was done — the project opens on Android).
2. Tick **Build App Bundle (Google Play)**, keep **Split Application Binary** off (project size is small).
3. Development build: tick *Development Build* + *Script Debugging* only for internal testing.
4. **Build** → `Builds/MudRider_1.0.0.aab`. For sideloading a test APK untick *Build App Bundle*.
5. Install an APK with `adb install -r MudRider.apk`, or upload the AAB to an **Internal testing** track.

### Command-line build (optional)

```
Unity.exe -quit -batchmode -projectPath "<project>" -buildTarget Android -executeMethod MudRider.EditorTools.ProjectSetupTool.ApplySceneList
```

Then build from the Editor, or add your own `BuildPipeline.BuildPlayer` wrapper; none is included because the
developer asked for no automated build.

## 7. Regenerating content

| What | Command |
|------|---------|
| 3D models (bikes + props) | `blender -b --python BlenderScripts/build_models.py -- "<project path>"` |
| Textures, icons, world art | **MudRider ▸ Generate ▸ Textures & Sprites** |
| Materials + physics materials | **MudRider ▸ Generate ▸ Materials** |
| Audio (synthesised WAVs) | **MudRider ▸ Generate ▸ Audio** |
| Prefabs (bikes, props, effects) | **MudRider ▸ Build ▸ Bike / Prop / Effect Prefabs** |
| Level data (40 levels) | **MudRider ▸ Generate ▸ Levels** |
| Catalog, worlds, bikes, upgrades, config, theme | **MudRider ▸ Generate ▸ Catalog & Data** |
| Scenes | **MudRider ▸ Build ▸ All Scenes** |

All of the above in dependency order: **MudRider ▸ Build ▸ Generate All Content**.

## 8. Troubleshooting

* *Magenta materials*: run Generate ▸ Materials, then reimport `Assets/Art` (models remap materials by name).
* *Text missing*: import TMP Essentials (**Window ▸ TextMeshPro ▸ Import TMP Essential Resources**).
* *Gradle failure after importing AdMob*: **Assets ▸ External Dependency Manager ▸ Android Resolver ▸ Force Resolve**.
* *Game runs in portrait on a device*: Apply Project Settings (landscape lock lives in Player settings).
