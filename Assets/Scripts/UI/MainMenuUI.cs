using MudRider.Utilities;
using MudRider.Ads;
using MudRider.Audio;
using MudRider.Core;
using MudRider.Garage;
using MudRider.Progression;
using MudRider.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    public class MainMenuUI : UIScreen
    {
        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button garageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button dailyRewardButton;
        [SerializeField] private Button musicToggleButton;
        [SerializeField] private Button soundToggleButton;
        [SerializeField] private Image musicToggleIcon;
        [SerializeField] private Image soundToggleIcon;
        [SerializeField] private GameObject dailyRewardBadge;

        [Header("Panels")]
        [SerializeField] private SettingsUI settingsPanel;
        [SerializeField] private GameObject dailyRewardPanel;
        [SerializeField] private TextMeshProUGUI dailyRewardTitle;
        [SerializeField] private TextMeshProUGUI dailyRewardAmount;
        [SerializeField] private TextMeshProUGUI dailyRewardStreak;
        [SerializeField] private Button dailyRewardClaimButton;
        [SerializeField] private Button dailyRewardCloseButton;

        [Header("Info")]
        [SerializeField] private TextMeshProUGUI bikeNameLabel;
        [SerializeField] private TextMeshProUGUI progressLabel;
        [SerializeField] private BikePreview bikePreview;
        [SerializeField] private Color toggleOn = Color.white;
        [SerializeField] private Color toggleOff = new Color(1f, 1f, 1f, 0.35f);

        private SceneLoader _sceneLoader;
        private SettingsManager _settings;
        private DailyRewardManager _daily;
        private GarageManager _garage;
        private ProgressionManager _progression;
        private AudioManager _audio;
        private float _musicBeforeMute = 0.7f;
        private float _sfxBeforeMute = 1f;

        protected override void Awake()
        {
            base.Awake();
            GameManager.EnsureExists();
            _sceneLoader = GameServices.Get<SceneLoader>();
            _settings = GameServices.Get<SettingsManager>();
            _daily = GameServices.Get<DailyRewardManager>();
            _garage = GameServices.Get<GarageManager>();
            _progression = GameServices.Get<ProgressionManager>();
            _audio = GameServices.Get<AudioManager>();

            playButton?.onClick.AddListener(() => _sceneLoader.Load(SceneId.WorldSelection));
            garageButton?.onClick.AddListener(() => _sceneLoader.Load(SceneId.Garage));
            settingsButton?.onClick.AddListener(() => settingsPanel?.Show());
            dailyRewardButton?.onClick.AddListener(OpenDailyReward);
            dailyRewardClaimButton?.onClick.AddListener(ClaimDailyReward);
            dailyRewardCloseButton?.onClick.AddListener(() => dailyRewardPanel?.SetActive(false));
            musicToggleButton?.onClick.AddListener(ToggleMusic);
            soundToggleButton?.onClick.AddListener(ToggleSound);
        }

        private void Update()
        {
            if (!BackInput.Pressed) return;
            if (settingsPanel != null && settingsPanel.IsVisible) settingsPanel.Hide();
            else if (dailyRewardPanel != null && dailyRewardPanel.activeSelf) dailyRewardPanel.SetActive(false);
            else Application.Quit();
        }

        private void Start()
        {
            GameServices.Get<GameStateManager>().SetState(GameState.Menu);
            _audio.PlayMenuMusic();
            settingsPanel?.Hide(true);
            dailyRewardPanel?.SetActive(false);
            Refresh();
            Show();

            if (GameServices.TryGet<AdManager>(out var ads)) ads.ShowBanner();
        }

        private void OnDestroy()
        {
            if (GameServices.TryGet<AdManager>(out var ads)) ads.HideBanner();
        }

        private void Refresh()
        {
            var bike = _garage.SelectedBike;
            if (bikeNameLabel != null) bikeNameLabel.text = bike != null ? bike.displayName : "";
            if (bikePreview != null && bike != null) bikePreview.ShowBike(bike);
            if (progressLabel != null)
            {
                progressLabel.text = $"{_progression.GetTotalCompletedLevels()} levels  •  {_progression.GetTotalStars()} stars";
            }
            bool dailyAvailable = _daily != null && _daily.Enabled && _daily.IsAvailable;
            if (dailyRewardBadge != null) dailyRewardBadge.SetActive(dailyAvailable);
            if (dailyRewardButton != null) dailyRewardButton.gameObject.SetActive(_daily != null && _daily.Enabled);
            RefreshToggles();
        }

        private void RefreshToggles()
        {
            if (musicToggleIcon != null) musicToggleIcon.color = _settings.MusicVolume > 0.01f ? toggleOn : toggleOff;
            if (soundToggleIcon != null) soundToggleIcon.color = _settings.SfxVolume > 0.01f ? toggleOn : toggleOff;
        }

        private void ToggleMusic()
        {
            if (_settings.MusicVolume > 0.01f)
            {
                _musicBeforeMute = _settings.MusicVolume;
                _settings.MusicVolume = 0f;
            }
            else
            {
                _settings.MusicVolume = _musicBeforeMute > 0.05f ? _musicBeforeMute : 0.7f;
            }
            RefreshToggles();
        }

        private void ToggleSound()
        {
            if (_settings.SfxVolume > 0.01f)
            {
                _sfxBeforeMute = _settings.SfxVolume;
                _settings.SfxVolume = 0f;
            }
            else
            {
                _settings.SfxVolume = _sfxBeforeMute > 0.05f ? _sfxBeforeMute : 1f;
            }
            RefreshToggles();
        }

        private void OpenDailyReward()
        {
            if (_daily == null || dailyRewardPanel == null) return;
            dailyRewardPanel.SetActive(true);
            bool available = _daily.IsAvailable;
            if (dailyRewardTitle != null) dailyRewardTitle.text = available ? "DAILY REWARD" : "COME BACK TOMORROW";
            if (dailyRewardAmount != null) dailyRewardAmount.text = available ? $"+{_daily.NextRewardAmount}" : $"Next in {FormatSpan(_daily.TimeUntilNext)}";
            if (dailyRewardStreak != null) dailyRewardStreak.text = $"Day {Mathf.Clamp(_daily.CurrentStreak + 1, 1, 7)} of 7";
            if (dailyRewardClaimButton != null) dailyRewardClaimButton.gameObject.SetActive(available);
        }

        private static string FormatSpan(System.TimeSpan span)
        {
            return $"{(int)span.TotalHours:00}h {span.Minutes:00}m";
        }

        private void ClaimDailyReward()
        {
            if (_daily != null && _daily.TryClaim(out int coins))
            {
                _audio.PlaySfx(_audio.Library != null ? _audio.Library.rewardCoins : null, 0.9f);
                if (dailyRewardTitle != null) dailyRewardTitle.text = "CLAIMED!";
                if (dailyRewardAmount != null) dailyRewardAmount.text = $"+{coins} coins";
                if (dailyRewardClaimButton != null) dailyRewardClaimButton.gameObject.SetActive(false);
                if (dailyRewardBadge != null) dailyRewardBadge.SetActive(false);
            }
        }
    }
}
