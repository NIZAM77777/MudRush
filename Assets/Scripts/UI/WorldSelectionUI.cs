using System.Collections.Generic;
using MudRider.Core;
using MudRider.Progression;
using MudRider.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    /// <summary>World cards built from a template at runtime.</summary>
    public class WorldSelectionUI : UIScreen
    {
        [SerializeField] private Button backButton;
        [SerializeField] private RectTransform cardContainer;
        [SerializeField] private WorldCardView cardTemplate;
        [SerializeField] private TextMeshProUGUI totalStarsLabel;

        private readonly List<WorldCardView> _cards = new List<WorldCardView>();
        private SceneLoader _sceneLoader;
        private ProgressionManager _progression;
        private WorldUnlockManager _unlock;
        private GameCatalog _catalog;

        protected override void Awake()
        {
            base.Awake();
            GameManager.EnsureExists();
            _sceneLoader = GameServices.Get<SceneLoader>();
            _progression = GameServices.Get<ProgressionManager>();
            _unlock = GameServices.Get<WorldUnlockManager>();
            _catalog = GameServices.Get<GameCatalog>();
            backButton?.onClick.AddListener(() => _sceneLoader.Load(SceneId.MainMenu));
        }

        private void Start()
        {
            GameServices.Get<GameStateManager>().SetState(GameState.Menu);
            Build();
            Show();
        }

        private void Build()
        {
            if (cardTemplate == null || cardContainer == null) return;
            cardTemplate.gameObject.SetActive(false);
            foreach (var c in _cards) Destroy(c.gameObject);
            _cards.Clear();

            foreach (var world in _catalog.worlds)
            {
                if (world == null) continue;
                var card = Instantiate(cardTemplate, cardContainer);
                card.gameObject.SetActive(true);
                bool unlocked = _unlock.IsUnlocked(world);
                card.Setup(world, unlocked, _unlock.GetLockReason(world),
                    _progression.GetWorldCompletedCount(world), world.AvailableLevelCount,
                    _progression.GetWorldStars(world), world.MaxStars);
                var captured = world;
                card.Button.onClick.AddListener(() => Select(captured, unlocked));
                _cards.Add(card);
            }

            if (totalStarsLabel != null) totalStarsLabel.text = _progression.GetTotalStars().ToString();
        }

        private void Select(WorldData world, bool unlocked)
        {
            if (!unlocked)
            {
                if (GameServices.TryGet<Audio.AudioManager>(out var audio)) audio.PlayError();
                return;
            }
            GameSession.SelectedWorld = world;
            GameSession.SelectedLevel = null;
            _sceneLoader.Load(SceneId.LevelSelection);
        }
    }

    /// <summary>One world card.</summary>
    public class WorldCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image artwork;
        [SerializeField] private Image tint;
        [SerializeField] private TextMeshProUGUI nameLabel;
        [SerializeField] private TextMeshProUGUI descriptionLabel;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private TextMeshProUGUI starsLabel;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private TextMeshProUGUI lockLabel;
        [SerializeField] private GameObject comingSoonBadge;
        [SerializeField] private Image progressFill;

        public Button Button => button;

        public void Setup(WorldData world, bool unlocked, string lockReason, int completed, int total, int stars, int maxStars)
        {
            if (nameLabel != null) nameLabel.text = world.displayName.ToUpperInvariant();
            if (descriptionLabel != null) descriptionLabel.text = world.description;
            if (artwork != null)
            {
                if (world.artwork != null) artwork.sprite = world.artwork;
                artwork.color = world.artwork != null ? Color.white : world.primaryColor;
            }
            if (tint != null) tint.color = world.primaryColor;
            if (progressLabel != null) progressLabel.text = world.comingSoon ? "10 levels" : $"{completed}/{total} levels";
            if (starsLabel != null) starsLabel.text = world.comingSoon ? "" : $"{stars}/{maxStars}";
            if (progressFill != null) progressFill.fillAmount = total > 0 ? completed / (float)total : 0f;
            if (lockOverlay != null) lockOverlay.SetActive(!unlocked);
            if (lockLabel != null) lockLabel.text = lockReason;
            if (comingSoonBadge != null) comingSoonBadge.SetActive(world.comingSoon);
            if (button != null) button.interactable = true;
        }
    }
}
