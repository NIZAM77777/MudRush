using MudRider.Utilities;
using System.Collections;
using MudRider.Ads;
using MudRider.Audio;
using MudRider.Bike;
using MudRider.CameraSystem;
using MudRider.Core;
using MudRider.Economy;
using MudRider.Effects;
using MudRider.Garage;
using MudRider.Input;
using MudRider.Progression;
using MudRider.Save;
using MudRider.Terrain;
using MudRider.UI;
using MudRider.World;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Orchestrates one play session in the Gameplay scene: builds the level, spawns the bike,
    /// runs the countdown, timer, crash/respawn and completion flows, and drives the HUD screens.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Scene references")]
        [SerializeField] private BikeCameraController cameraController;
        [SerializeField] private BikeInputHandler inputHandler;
        [SerializeField] private GameplayUI gameplayUI;
        [SerializeField] private PauseMenuUI pauseMenu;
        [SerializeField] private LevelCompleteUI levelCompleteUI;
        [SerializeField] private CrashUI crashUI;
        [SerializeField] private LevelTimer timer;

        [Header("Flow")]
        [SerializeField] private float countdownStep = 0.8f;
        [SerializeField] private float finishCoastTime = 1.4f;

        private GameCatalog _catalog;
        private GameConfig _config;
        private GameStateManager _state;
        private SaveManager _save;
        private SettingsManager _settings;
        private AudioManager _audio;
        private AdManager _ads;
        private ProgressionManager _progression;
        private RewardManager _rewards;
        private CurrencyManager _currency;
        private BikeSelectionManager _bikeSelection;
        private BikeUpgradeManager _upgrades;
        private SceneLoader _sceneLoader;

        private LevelData _level;
        private WorldData _world;
        private TrackBuilder.Result _track;
        private BikeController _bike;
        private BikeVisuals _bikeVisuals;
        private ParticlePool _pool;
        private TerrainEffectController _terrainEffects;
        private CollectibleManager _collectibles;
        private CheckpointManager _checkpoints;
        private LevelCompletionController _completion;
        private LevelCompletionController.Outcome _outcome;
        private bool _finished;
        private bool _crashHandled;
        private bool _reviveUsed;
        private float _lastProgress;

        public LevelData Level => _level;
        public WorldData World => _world;
        public BikeController Bike => _bike;
        public LevelTimer Timer => timer;
        public CollectibleManager Collectibles => _collectibles;
        public bool IsFinished => _finished;
        public TrackBuilder.Result Track => _track;

        private void Awake()
        {
            GameManager.EnsureExists();
            _catalog = GameServices.Get<GameCatalog>();
            _config = GameServices.Get<GameConfig>();
            _state = GameServices.Get<GameStateManager>();
            _save = GameServices.Get<SaveManager>();
            _settings = GameServices.Get<SettingsManager>();
            _audio = GameServices.Get<AudioManager>();
            _ads = GameServices.Get<AdManager>();
            _progression = GameServices.Get<ProgressionManager>();
            _rewards = GameServices.Get<RewardManager>();
            _currency = GameServices.Get<CurrencyManager>();
            _bikeSelection = GameServices.Get<BikeSelectionManager>();
            _upgrades = GameServices.Get<BikeUpgradeManager>();
            _sceneLoader = GameServices.Get<SceneLoader>();

            if (timer == null) timer = gameObject.AddComponent<LevelTimer>();
            if (cameraController == null) cameraController = FindFirstObjectByType<BikeCameraController>();
            if (inputHandler == null) inputHandler = FindFirstObjectByType<BikeInputHandler>();
            if (gameplayUI == null) gameplayUI = FindFirstObjectByType<GameplayUI>(FindObjectsInactive.Include);
            if (pauseMenu == null) pauseMenu = FindFirstObjectByType<PauseMenuUI>(FindObjectsInactive.Include);
            if (levelCompleteUI == null) levelCompleteUI = FindFirstObjectByType<LevelCompleteUI>(FindObjectsInactive.Include);
            if (crashUI == null) crashUI = FindFirstObjectByType<CrashUI>(FindObjectsInactive.Include);
        }

        private void Start()
        {
            ResolveLevel();
            BuildLevel();
            SpawnBike();
            WireUI();
            StartCoroutine(IntroRoutine());
        }

        private void ResolveLevel()
        {
            _level = GameSession.SelectedLevel;
            if (_level == null)
            {
                foreach (var l in _catalog.AllLevels())
                {
                    if (l.isAvailable) { _level = l; break; }
                }
                Debug.LogWarning("[LevelManager] No level selected; falling back to the first available level.");
            }
            _world = _catalog.GetWorldOfLevel(_level);
            GameSession.SelectedLevel = _level;
            GameSession.SelectedWorld = _world;
        }

        private void BuildLevel()
        {
            var poolGo = new GameObject("ParticlePool");
            poolGo.transform.SetParent(transform, false);
            _pool = poolGo.AddComponent<ParticlePool>();
            foreach (var id in new[] { "dust", "mud", "splash", "crash", "coin", "sparkle", "sand", "snow" })
            {
                var prefab = _catalog.GetEffect(id);
                if (prefab != null) _pool.Register(id, prefab.GetComponent<ParticleSystem>(), id == "dust" ? 6 : 3);
            }

            _terrainEffects = poolGo.AddComponent<TerrainEffectController>();
            _terrainEffects.Initialize(_pool, _catalog);

            var builder = new TrackBuilder(_catalog, _terrainEffects);
            _track = builder.Build(_level, _world, transform);

            var cam = cameraController != null ? cameraController.Camera : Camera.main;
            LevelEnvironmentBuilder.Build(_world, cam, transform, _track.profile.MinX, _track.profile.MaxX, _track.profile.MinY, _track.profile.MaxY);

            _collectibles = new CollectibleManager(_track.coins, _terrainEffects);
            _checkpoints = new CheckpointManager(_track.startPosition, _track.checkpoint);
            _checkpoints.OnCheckpointReached += HandleCheckpoint;
            _completion = new LevelCompletionController(_progression, _rewards, _save);
            if (_track.finishLine != null) _track.finishLine.OnFinished += HandleFinish;
        }

        private void SpawnBike()
        {
            var spec = _bikeSelection.SelectedBike;
            var stats = _upgrades.BuildStats(spec);
            if (inputHandler == null)
            {
                inputHandler = gameObject.AddComponent<BikeInputHandler>();
            }

            _bike = BikeSpawner.Spawn(_catalog, spec, stats, inputHandler, _track.startPosition, transform, _terrainEffects);
            if (_bike == null) return;
            _bikeVisuals = _bike.GetComponent<BikeVisuals>();
            _bike.OnCrashed += HandleCrash;
            _bike.OnFlip += HandleFlip;
            _bike.SetActive(false);
            inputHandler.Enabled = false;

            if (cameraController != null)
            {
                cameraController.SetTarget(_bike, _track.cameraBounds);
            }
        }

        private void WireUI()
        {
            if (gameplayUI != null)
            {
                gameplayUI.Bind(inputHandler, this);
                gameplayUI.SetCoins(0, _collectibles.Total);
                gameplayUI.SetTimer(0f);
                gameplayUI.SetProgress(0f);
                gameplayUI.SetLevelName(_level.displayName, _level.levelNumber);
                gameplayUI.Show();
            }
            _collectibles.OnCoinCollected += (c, t) => gameplayUI?.SetCoins(c, t);

            if (pauseMenu != null)
            {
                pauseMenu.Bind(this);
                pauseMenu.Hide(true);
            }
            if (levelCompleteUI != null)
            {
                levelCompleteUI.Bind(this);
                levelCompleteUI.Hide(true);
            }
            if (crashUI != null)
            {
                crashUI.Bind(this);
                crashUI.Hide(true);
            }

            _audio.PlayGameplayMusic(_world != null ? _world.gameplayMusic : null);
        }

        private IEnumerator IntroRoutine()
        {
            _state.SetState(GameState.Loading);
            timer.ResetTimer();
            yield return null;
            if (cameraController != null) cameraController.SnapToTarget();

            // Short countdown so the player can get a finger on the controls.
            string[] steps = { "3", "2", "1" };
            foreach (var s in steps)
            {
                gameplayUI?.ShowCountdown(s);
                _audio.PlaySfx(_audio.Library != null ? _audio.Library.countdownTick : null, 0.6f);
                yield return new WaitForSecondsRealtime(countdownStep);
            }
            gameplayUI?.ShowCountdown("GO!");
            _audio.PlaySfx(_audio.Library != null ? _audio.Library.countdownGo : null, 0.8f);

            _state.SetState(GameState.Playing);
            _bike.SetActive(true);
            inputHandler.Enabled = true;
            timer.StartTimer();
            yield return new WaitForSecondsRealtime(0.6f);
            gameplayUI?.HideCountdown();
        }

        private void Update()
        {
            if (BackInput.Pressed)
            {
                if (pauseMenu != null && pauseMenu.SettingsOpen) pauseMenu.CloseSettings();
                else if (_state.Current == GameState.Playing) Pause();
                else if (_state.Current == GameState.Paused) Resume();
            }

            if (_bike == null) return;

            if (gameplayUI != null)
            {
                gameplayUI.SetTimer(timer.Elapsed);
                float progress = Mathf.InverseLerp(_level.startX, _level.finishX, _bike.Chassis.position.x);
                _lastProgress = Mathf.Max(_lastProgress, progress);
                gameplayUI.SetProgress(_lastProgress);
            }

            if (_state.Current == GameState.Playing && !_finished && !_crashHandled)
            {
                if (_bike.Chassis.position.y < _track.killY)
                {
                    _bike.Crash.ReportFellOffTrack();
                }
            }

            _save.AutoSave(5f);
        }

        // ---------------- Flow ----------------

        private void HandleCheckpoint(Checkpoint checkpoint)
        {
            gameplayUI?.ShowToast("CHECKPOINT");
            _audio.PlaySfx(_audio.Library != null ? _audio.Library.checkpoint : null, 0.8f);
            _save.Save();
        }

        private void HandleCrash(CrashReason reason, Vector2 point)
        {
            if (_finished || _crashHandled) return;
            _crashHandled = true;
            _state.SetState(GameState.Crashed);
            timer.StopTimer();
            inputHandler.Enabled = false;
            inputHandler.ClearAll();
            _settings.Vibrate();
            gameplayUI?.SetControlsVisible(false);
            StartCoroutine(CrashRoutine(reason));
        }

        // A clean landing after a full mid-air rotation pays a coin bonus with a toast and sting.
        private void HandleFlip(int flips, bool backflip)
        {
            if (_finished) return;
            int bonus = 20 * flips;
            _currency?.Add(bonus);
            string name = flips >= 3 ? "INSANE FLIP!" : flips == 2 ? "DOUBLE FLIP!" : (backflip ? "BACKFLIP!" : "FRONT FLIP!");
            gameplayUI?.ShowToast($"{name}  +{bonus}");
            if (_audio != null && _audio.Library != null)
                _audio.PlaySfx(_audio.Library.starEarned, 0.7f, 1.1f + 0.1f * flips, true);
        }

        private IEnumerator CrashRoutine(CrashReason reason)
        {
            yield return new WaitForSecondsRealtime(_config.crashScreenDelay);
            if (_finished) yield break;

            bool canRespawn = _checkpoints.HasCheckpoint;
            bool canRevive = !_reviveUsed && _ads != null && _ads.Rewarded != null && _ads.Rewarded.IsReady(RewardedPlacement.Revive);
            crashUI?.Show(reason, canRespawn, canRevive);
        }

        private void HandleFinish()
        {
            if (_finished || _crashHandled) return;
            _finished = true;
            timer.StopTimer();
            _state.SetState(GameState.LevelComplete);
            inputHandler.Enabled = false;
            inputHandler.ClearAll();
            gameplayUI?.SetControlsVisible(false);
            gameplayUI?.ShowToast("FINISH!");
            _audio.PlaySfx(_audio.Library != null ? _audio.Library.levelComplete : null, 0.9f);
            StartCoroutine(FinishRoutine());
        }

        private IEnumerator FinishRoutine()
        {
            // Let the bike coast to a stop for a moment before showing results.
            _bike.SetActive(false);
            yield return new WaitForSecondsRealtime(finishCoastTime);

            var next = _world != null ? _world.GetLevelAfter(_level) : null;
            _outcome = _completion.Complete(_level, timer.Elapsed, _collectibles.Collected, _collectibles.Total, next);
            if (_outcome == null) yield break;

            bool canDouble = _ads != null && _ads.Rewarded != null && _ads.Rewarded.IsReady(RewardedPlacement.DoubleCoins);
            levelCompleteUI?.Show(_outcome, canDouble);
        }

        // ---------------- Actions called by UI ----------------

        public void Pause()
        {
            if (_state.Current != GameState.Playing) return;
            _state.Pause();
            inputHandler.ClearAll();
            pauseMenu?.Show();
        }

        public void Resume()
        {
            if (_state.Current != GameState.Paused) return;
            pauseMenu?.Hide();
            _state.Resume();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            _state.SetState(GameState.Loading);
            _sceneLoader.Load(SceneId.Gameplay);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            _state.SetState(GameState.Menu);
            _sceneLoader.Load(SceneId.MainMenu);
        }

        public void GoToLevelSelection()
        {
            Time.timeScale = 1f;
            _state.SetState(GameState.Menu);
            _sceneLoader.Load(SceneId.LevelSelection);
        }

        public void PlayNextLevel()
        {
            if (_outcome == null || _outcome.nextLevel == null) { GoToLevelSelection(); return; }
            GameSession.SelectedLevel = _outcome.nextLevel;
            Restart();
        }

        /// <summary>Respawn at the last checkpoint after a crash. Timer keeps its elapsed value.</summary>
        public void RespawnAtCheckpoint()
        {
            if (!_checkpoints.HasCheckpoint) { Restart(); return; }
            StartCoroutine(RespawnRoutine(_checkpoints.RespawnPosition));
        }

        /// <summary>Rewarded-ad revive: continue from where the bike crashed.</summary>
        public void TryReviveWithAd()
        {
            if (_reviveUsed || _ads == null) return;
            crashUI?.SetInteractable(false);
            _ads.Rewarded.Show(RewardedPlacement.Revive, rewarded =>
            {
                crashUI?.SetInteractable(true);
                if (!rewarded) return;
                _reviveUsed = true;
                float x = Mathf.Clamp(_bike.Chassis.position.x, _track.profile.MinX + 2f, _level.finishX - 3f);
                // Back up a little so the player is not re-dropped into the hazard.
                x = Mathf.Max(_track.profile.MinX + 2f, x - 3f);
                if (_track.profile.IsGap(x)) x = _checkpoints.RespawnPosition.x;
                var pos = new Vector2(x, _track.profile.GetHeight(x) + 1.1f);
                StartCoroutine(RespawnRoutine(pos));
            });
        }

        private IEnumerator RespawnRoutine(Vector2 position)
        {
            crashUI?.Hide();
            yield return new WaitForSecondsRealtime(0.15f);

            _bikeVisuals?.ResetRider();
            _bike.ResetTo(position, 0f);
            _bike.SetActive(false);
            if (cameraController != null) cameraController.SnapToTarget();
            _crashHandled = false;
            gameplayUI?.SetControlsVisible(true);
            gameplayUI?.ShowCountdown("READY");
            yield return new WaitForSecondsRealtime(0.7f);
            gameplayUI?.ShowCountdown("GO!");
            _state.SetState(GameState.Playing);
            _bike.SetActive(true);
            inputHandler.Enabled = true;
            timer.StartTimer();
            yield return new WaitForSecondsRealtime(0.5f);
            gameplayUI?.HideCountdown();
        }

        public void TryDoubleCoins()
        {
            if (_outcome == null || _outcome.doubledCoins || _ads == null) return;
            levelCompleteUI?.SetInteractable(false);
            _ads.Rewarded.Show(RewardedPlacement.DoubleCoins, rewarded =>
            {
                levelCompleteUI?.SetInteractable(true);
                if (!rewarded) return;
                int extra = _completion.DoubleCoins(_outcome);
                _audio.PlaySfx(_audio.Library != null ? _audio.Library.rewardCoins : null, 0.9f);
                levelCompleteUI?.ShowDoubled(_outcome, extra);
            });
        }

        /// <summary>Called by LevelCompleteUI before leaving the results screen; may show an interstitial.</summary>
        public void LeaveResults(System.Action then)
        {
            if (_ads != null && _ads.Interstitial != null)
            {
                _ads.Interstitial.TryShowAfterLevelComplete(then);
            }
            else
            {
                then?.Invoke();
            }
        }

        private void OnDestroy()
        {
            if (_bike != null) { _bike.OnCrashed -= HandleCrash; _bike.OnFlip -= HandleFlip; }
            if (_track != null && _track.finishLine != null) _track.finishLine.OnFinished -= HandleFinish;
            Time.timeScale = 1f;
        }
    }
}
