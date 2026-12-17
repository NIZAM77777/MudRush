# MUD RIDER: OFFROAD TRIALS — Final Development Report (v1.0.0)

Developer: **MN7 Studios** · Engine: Unity 6000.3.11f1, URP 17.3 · Platform: Android (landscape, offline-first) · Date: 2026-12-17

The whole game — code, 3D models, textures, UI, audio, level data, scenes and documentation — was produced by an
automated pipeline and verified in the Unity Editor in batch mode. No Android build was produced (as instructed);
everything needed to build is documented in `Docs/BUILD_INSTRUCTIONS.md`.

---

## 1. Implemented features

### Core gameplay
* 2.5D side-view motocross physics: `Rigidbody2D` chassis + two `WheelJoint2D` wheels with spring suspension
  (frequency/damping per bike), rear-wheel motor, front/rear brakes, reverse creep, lean back/forward torque on the
  ground, air control with gentle auto-level, angular-velocity cap.
* Nine surface types (Dirt, Mud, Sand, Rock, Ice, Water, Wood, Snow, Grass) with grip, acceleration and rolling
  resistance multipliers, per-surface particles and sounds; water zones slow and splash; gaps kill.
* Configurable crash detection (rider-head trigger, hard body impact, upside-down timer, hazards, fell off track),
  checkpoint respawn, restart, rewarded-ad continue.
* Smooth follow camera (speed look-ahead, vertical damping, landing/crash shake, level bounds), per-world
  parallax layers, fog and sky colours.
* Mobile hold controls: lean back / lean forward (bottom-left), brake / accelerate (bottom-right), simultaneous
  presses, pointer down/up, opacity and size settings, safe-area layout, pause button, Android back button
  (pause/resume, close panels, back navigation). Keyboard fallback in the Editor.

### Content
* **4 worlds**: Muddy Forest and Desert Hills playable (levels 1–20); Snow Mountain and Jungle Challenge marked
  *Coming Soon* with their 20 levels (21–40) fully authored as data and locked.
* Every level is a distinct `LevelData` asset (terrain profile, props, coins, checkpoint, target time, coin
  requirement, first-completion bonus). Levels are built at runtime by `TrackBuilder` (edge colliders per surface
  run, mesh strips, water, boundary walls, props, coins, checkpoint and finish prefabs).
* **3 bikes** (Trail Starter, Dirt Pro, Extreme Rider) with purchase price / star requirements and distinct physics;
  **5 upgrade categories** (Engine, Max Speed, Suspension, Grip, Brakes), 5 levels each, applied to the real physics.
* 3-star system (finish, beat target time, collect required coins), best times, unlock chain per level and per world,
  coins economy, first-completion bonus, daily reward with streak.

### Screens (uGUI + TextMesh Pro, 1920×1080 reference, scales 16:9–21:9)
Splash/Boot, Main Menu (3D bike preview), World Select, Level Select, Gameplay HUD, Pause, Level Complete, Crash,
Garage (3D preview + upgrades), Settings (music, SFX, vibration, quality, control opacity/size, privacy, credits,
reset progress). All screens use the generated theme (`UITheme`) and animate in/out.

### Systems
* `GameServices` locator, persistent `GameManager`, `GameStateManager` (time-scale), fade `SceneLoader`.
* Versioned JSON save (`SaveData` v1 + `SaveMigration`), atomic writes, settings separated from progress.
* `AudioManager` (music cross-fade, pooled SFX), bike engine audio from load/speed, surface sounds.
* Pooled VFX (dust, mud, sand, snow, splash, crash debris, coin sparkle, exhaust, wheel spray).
* `AdManager` with `IAdProvider` (Disabled / Mock / AdMob): interstitial cadence after results, rewarded continue and
  double-coins; UMP consent flow in the AdMob provider; Google **test ads only** in this version.
* Android configuration: IL2CPP ARM64+ARMv7, AAB, min API 25, Vulkan + GLES3, ASTC, linear colour, three quality tiers.

## 2. Levels (v1.0 playable)

| # | Id | Name | World | Difficulty | Target | Highlights |
|---|----|------|-------|-----------|--------|------------|
| 1 | forest_01 | Training Ground | Muddy Forest | 1 | 32 s | gentle hills, first coins |
| 2 | forest_02 | First Mud | Muddy Forest | 1 | 38 s | mud patches, small log |
| 3 | forest_03 | Rolling Roots | Muddy Forest | 2 | 42 s | bumps, roots, ramp |
| 4 | forest_04 | Creek Crossing | Muddy Forest | 2 | 46 s | water crossing, drops |
| 5 | forest_05 | Timber Yard | Muddy Forest | 3 | 50 s | logs, tire stacks, wood planks |
| 6 | forest_06 | Swamp Run | Muddy Forest | 3 | 55 s | long mud/swamp, water pits |
| 7 | forest_07 | Ridge Climb | Muddy Forest | 3 | 58 s | steep climbs, plateaus |
| 8 | forest_08 | Broken Bridge | Muddy Forest | 4 | 60 s | bridge segments, gaps |
| 9 | forest_09 | Boulder Field | Muddy Forest | 4 | 64 s | rocks, spiky hazards |
| 10 | forest_10 | Forest Finale | Muddy Forest | 5 | 70 s | everything, big jump, +150 bonus |
| 11 | desert_01 | Dusty Trail | Desert Hills | 2 | 40 s | sand rollers |
| 12 | desert_02 | Dune Hopper | Desert Hills | 2 | 44 s | dune jumps |
| 13 | desert_03 | Rock Garden | Desert Hills | 3 | 48 s | rock ledges |
| 14 | desert_04 | Canyon Drop | Desert Hills | 3 | 52 s | big drops, ramps |
| 15 | desert_05 | Oasis | Desert Hills | 3 | 54 s | water, palms |
| 16 | desert_06 | Barrel Run | Desert Hills | 4 | 58 s | dynamic barrels |
| 17 | desert_07 | Mesa Jump | Desert Hills | 4 | 60 s | mesa gaps |
| 18 | desert_08 | Sandstorm Slide | Desert Hills | 4 | 64 s | long sand, low grip |
| 19 | desert_09 | Scorpion Ridge | Desert Hills | 5 | 68 s | spiky rocks, ledges |
| 20 | desert_10 | Desert Finale | Desert Hills | 5 | 75 s | finale, +200 bonus |

Levels 21–40 (Snow Mountain: ice/snow/frozen dirt; Jungle Challenge: rapids, wood, grass) exist as data with
`isAvailable = false`.

## 3. Scenes

`Assets/Scenes/<Name>/<Name>.unity`: **Boot, MainMenu, WorldSelection, LevelSelection, Garage, Gameplay** —
all in the build list in that order. Gameplay builds the selected level at runtime from its `LevelData`.

## 4. Prefabs (45)

* Bike: `BikeChassis` (physics) + `BikeVisual_trail_starter / dirt_pro / extreme_rider` (rigged visuals).
* Effects (10): `FX_dust, FX_mud, FX_sand, FX_snow, FX_splash, FX_crash, FX_coin, FX_sparkle, FX_exhaust, FX_spray`.
* Obstacles (10): rock_spiky (hazard), log_small/large (dynamic), ramp_small/medium/large, bridge_segment,
  bridge_post, tire_stack, barrel (dynamic).
* Terrain / decoration (21): rocks, pines, round trees, bush, fern, cacti, mesas, palm, snow rock, sign, finish gate,
  checkpoint flag. Collectibles: `Coin`.

## 5. Scripts (101 runtime, 14 editor)

Runtime namespaces: `MudRider.Core, Save, Terrain, Bike, Input, Camera, Effects, Level, World, Progression, Economy,
Garage, Audio, Ads, UI, Utilities` (see `Assets/Scripts`). Editor tools under `Assets/Scripts/Editor`:
`ProjectSetupTool, ContentPipeline, EditorHelpers, TextureGenerator, MaterialGenerator, AudioGenerator,
LevelDataGenerator, CatalogGenerator, BikePrefabBuilder, PropPrefabBuilder, EffectPrefabBuilder, SceneBuilder,
UIKit, ModelImportProcessor`.

## 6. External assets

| Asset | Source | Licence |
|-------|--------|---------|
| 3D models (3 bikes, 31 props) | Generated by `BlenderScripts/build_models.py` (Blender 5.2, headless) | Project-owned |
| Textures, UI sprites, icons, world art, logo | Generated by `TextureGenerator` (procedural SDF/noise) | Project-owned |
| Audio (26 clips incl. 2 music tracks) | Synthesised by `AudioGenerator` | Project-owned |
| Font | Liberation Sans SDF (TextMesh Pro essentials) | SIL OFL |
| Google Mobile Ads Unity plugin v11.7.0 | github.com/googleads/googleads-mobile-unity | Apache 2.0 |
| Unity packages: URP 17.3, Input System 1.19, uGUI 2.0, Test Framework 1.6 | Unity Registry | Unity Companion |

No third-party art, sound or code of unknown licence is included.

## 7. Manual Editor steps

See `Docs/MANUAL_EDITOR_STEPS.md` (keystore, AdMob production ids, privacy policy URL, optional asset swaps,
enabling the two "coming soon" worlds).

## 8. Known limitations

* Art and audio are stylised procedural placeholders of shippable quality but not hand-crafted; swapping in
  bespoke assets is supported by name.
* Snow Mountain and Jungle Challenge are data-complete but intentionally locked ("coming soon"); they were not
  tuned by the autopilot.
* Ads run against Google test ids; real monetisation, UMP form and store assets need the developer's accounts.
* Unit tests (NUnit) are not included: the game code is in `Assembly-CSharp`; moving it to an assembly definition is
  the prerequisite. Automated QA is done through the Play-Mode autopilot and click-through instead (section 9).
* Device-specific checks (thermal, battery, exact frame times) require a physical device.

## 9. Test results

See `Docs/QA/level_validation.md` for the per-level autopilot table (updated by `AgentScripts/validate_levels.sh`).

_(filled in below once the run completes)_

## 10. Build instructions and release

`Docs/BUILD_INSTRUCTIONS.md` and `Docs/PLAY_RELEASE_CHECKLIST.md`.
