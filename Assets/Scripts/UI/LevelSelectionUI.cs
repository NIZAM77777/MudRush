using System.Collections.Generic;
using MudRider.Core;
using MudRider.Level;
using MudRider.Progression;
using MudRider.Utilities;
using MudRider.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    public class LevelSelectionUI : UIScreen
    {
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI worldTitle;
        [SerializeField] private TextMeshProUGUI worldProgress;
        [SerializeField] private Image headerTint;
        [SerializeField] private RectTransform gridContainer;
        [SerializeField] private LevelTileView tileTemplate;

        private readonly List<LevelTileView> _tiles = new List<LevelTileView>();
        private SceneLoader _sceneLoader;
        private ProgressionManager _progression;
        private LevelUnlockManager _unlock;
        private GameCatalog _catalog;
        private WorldData _world;

        protected override void Awake()
        {
            base.Awake();
            GameManager.EnsureExists();
            _sceneLoader = GameServices.Get<SceneLoader>();
            _progression = GameServices.Get<ProgressionManager>();
            _unlock = GameServices.Get<LevelUnlockManager>();
            _catalog = GameServices.Get<GameCatalog>();
            backButton?.onClick.AddListener(() => _sceneLoader.Load(SceneId.WorldSelection));
        }

        private void Start()
        {
            GameServices.Get<GameStateManager>().SetState(GameState.Menu);
            _world = GameSession.SelectedWorld;
            if (_world == null && GameSession.SelectedLevel != null) _world = _catalog.GetWorldOfLevel(GameSession.SelectedLevel);
            if (_world == null && _catalog.worlds.Count > 0) _world = _catalog.worlds[0];
            GameSession.SelectedWorld = _world;
            Build();
            Show();
        }

        private void Build()
        {
            if (_world == null || tileTemplate == null || gridContainer == null) return;
            tileTemplate.gameObject.SetActive(false);
            foreach (var t in _tiles) Destroy(t.gameObject);
            _tiles.Clear();

            if (worldTitle != null) worldTitle.text = _world.displayName.ToUpperInvariant();
            if (worldProgress != null)
            {
                worldProgress.text = $"{_progression.GetWorldCompletedCount(_world)}/{_world.AvailableLevelCount} levels  •  {_progression.GetWorldStars(_world)}/{_world.MaxStars} stars";
            }
            if (headerTint != null) headerTint.color = _world.primaryColor;

            foreach (var level in _world.levels)
            {
                if (level == null) continue;
                var tile = Instantiate(tileTemplate, gridContainer);
                tile.gameObject.SetActive(true);
                bool unlocked = _unlock.IsUnlocked(level);
                tile.Setup(level, unlocked, _progression.GetStars(level), _progression.GetBestTime(level), _world.accentColor);
                var captured = level;
                tile.Button.onClick.AddListener(() => Select(captured, unlocked));
                _tiles.Add(tile);
            }
        }

        private void Select(LevelData level, bool unlocked)
        {
            if (!unlocked)
            {
                if (GameServices.TryGet<Audio.AudioManager>(out var audio)) audio.PlayError();
                return;
            }
            GameSession.SelectedWorld = _world;
            GameSession.SelectedLevel = level;
            GameServices.Get<GameStateManager>().SetState(GameState.Loading);
            _sceneLoader.Load(SceneId.Gameplay);
        }
    }

    public class LevelTileView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private TextMeshProUGUI numberLabel;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI bestTimeLabel;
        [SerializeField] private StarDisplay stars;
        [SerializeField] private Image[] difficultyPips;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject comingSoonLabel;
        [SerializeField] private Color unlockedColor = new Color(0.18f, 0.26f, 0.16f);
        [SerializeField] private Color lockedColor = new Color(0.12f, 0.14f, 0.12f);
        [SerializeField] private Color completedColor = new Color(0.22f, 0.36f, 0.18f);

        public Button Button => button;

        public void Setup(LevelData level, bool unlocked, int starCount, float bestTime, Color accent)
        {
            if (numberLabel != null) numberLabel.text = level.levelNumber.ToString();
            if (nameLabel != null) nameLabel.text = level.displayName;
            if (bestTimeLabel != null) bestTimeLabel.text = bestTime >= 0f ? MathUtil.FormatTime(bestTime) : "--:--.--";
            if (stars != null) stars.Set(starCount);
            if (lockIcon != null) lockIcon.SetActive(!unlocked && level.isAvailable);
            if (comingSoonLabel != null) comingSoonLabel.SetActive(!level.isAvailable);
            if (background != null)
            {
                background.color = !unlocked ? lockedColor : (starCount > 0 ? completedColor : unlockedColor);
            }
            if (difficultyPips != null)
            {
                int d = (int)level.difficulty;
                for (int i = 0; i < difficultyPips.Length; i++)
                {
                    if (difficultyPips[i] == null) continue;
                    difficultyPips[i].color = i < d ? accent : new Color(1f, 1f, 1f, 0.15f);
                }
            }
            if (nameLabel != null) nameLabel.color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }
}
