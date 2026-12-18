# Development Checklist — MUD RIDER: OFFROAD TRIALS v1.0

Legend: ✅ done and verified in the Editor · 🟡 done, needs device verification · ⬜ not done (manual, see MANUAL_EDITOR_STEPS.md)

## Phase 1 — Project setup
- ✅ Unity 6000.3.11f1 URP project, Android target, landscape only, package `com.mn7studios.mudrider`
- ✅ Folder architecture per spec (`Assets/Art, Audio, Materials, Physics, Prefabs, Resources, Scenes, ScriptableObjects, Scripts/*`)
- ✅ Layers/tags, Physics 2D (gravity -20, collision matrix), quality levels, Input System only
- ✅ Git repository with `.gitignore`, phase commits
- ✅ Offline Roslyn compile check (`AgentScripts/compile_check.py`), headless Editor pipeline

## Phase 2 — Core bike physics
- ✅ Rigidbody2D chassis + two WheelJoint2D wheels, spring suspension (frequency/damping per bike)
- ✅ Rear-wheel motor, front/rear brakes, reverse creep with brake when stopped
- ✅ Lean back/forward torque on ground, air control, auto-level, angular velocity cap
- ✅ Surface traction: Dirt, Mud, Sand, Rock, Ice, Water, Wood, Snow, Grass (grip, acceleration, rolling resistance)
- ✅ Crash detection: rider head trigger, hard body impact, upside-down timer, hazards, fell off track (configurable thresholds)
- ✅ Checkpoint respawn, restart, rewarded-ad revive hook

## Phase 3 — Controls & camera
- ✅ Four hold buttons (lean back / lean forward bottom-left, brake / accelerate bottom-right), pointer down/up, multi-touch
- ✅ Keyboard fallback for Editor testing (arrows / WASD)
- ✅ Opacity + size settings, safe-area fitter, pause button
- ✅ Smooth follow camera with speed look-ahead, vertical damping, shake on landings/crash, level bounds
- ✅ Parallax background layers per world, fog colour per world

## Phase 4 — Terrain & levels
- ✅ `TrackProfile` sampling, per-surface edge colliders + mesh strips, water zones, gaps, boundary walls
- ✅ 40 `LevelData` assets (20 playable + 20 "coming soon" prepared), distinct layouts, props, coins, targets, bonuses
- ✅ Prop prefabs (rocks, logs, ramps, bridges, barrels, tire stacks, trees, cacti, mesas…) with colliders/hazard flags
- ✅ Checkpoint + finish line prefabs, coin prefab with spin/magnet pickup

## Phase 5 — Game flow & UI
- ✅ Scenes: Boot, MainMenu, WorldSelection, LevelSelection, Garage, Gameplay (+ Pause, Crash, Level Complete, Settings overlays)
- ✅ Splash → services → main menu; scene loader with fade
- ✅ 3-star system (completion, time target, coin requirement), best times, unlock progression per level and world
- ✅ Coins economy, first-completion bonus, daily reward with streak
- ✅ Garage: 3 bikes (Trail Starter, Dirt Pro, Extreme Rider) with price/star requirements, 5 upgrade categories applied to physics
- ✅ Settings: music/SFX volume, vibration, graphics quality, control opacity/size, privacy, credits, reset progress

## Phase 6 — Audio & VFX
- ✅ AudioManager (music cross-fade, pooled SFX, volume persistence), engine pitch/volume from load and speed
- ✅ 26 procedurally synthesised clips (engine loops, impacts, splashes, UI, 2 music tracks) — royalty free
- ✅ Pooled particle effects: dust, mud, sand, snow, water splash, crash debris, coin sparkle, exhaust, wheel spray

## Phase 7 — Save system & monetisation
- ✅ Versioned JSON save (`SaveData` v1) with migration hook, atomic write, settings separate from progress
- ✅ `AdManager` + `IAdProvider` (Disabled / Mock / AdMob), interstitial cadence after level results, rewarded revive and double coins
- ✅ Google Mobile Ads plugin v11.7.0 imported and wired, **test ads only** (`MUDRIDER_ADMOB` define, test app/unit ids, EDM); Editor uses Mock overlay, device uses AdMob. Production ids are a manual step

## Phase 8 — Android optimisation
- ✅ IL2CPP ARM64+ARMv7, ASTC, Vulkan/GLES3, three quality tiers, no realtime shadows on Low, object pooling, no per-frame allocations in hot paths
- 🟡 On-device profiling (frame time, memory) — needs a physical device

## Phase 9 — QA
- ✅ Autopilot validation of all 20 playable levels (see `Docs/QA/level_validation.md`)
- ✅ Menu flow click-through (Boot → Menu → World → Level → Gameplay → Complete), console clean of errors
- 🟡 Touch-device test (multi-touch, notch safe area, back button, background/resume)

## Phase 10 — Release preparation
- ✅ Build instructions, Play release checklist, manual steps, final report in `Docs/`
- ⬜ Keystore, AdMob production ids, privacy policy URL, store listing assets, AAB upload (manual)
