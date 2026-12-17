using MudRider.Audio;
using MudRider.Core;
using MudRider.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    /// <summary>Settings panel, reused by the main menu and the pause menu.</summary>
    public class SettingsUI : UIScreen
    {
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button qualityLowButton;
        [SerializeField] private Button qualityMediumButton;
        [SerializeField] private Button qualityHighButton;
        [SerializeField] private Slider opacitySlider;
        [SerializeField] private Slider sizeSlider;
        [SerializeField] private Button privacyButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button resetProgressButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button creditsCloseButton;
        [SerializeField] private TextMeshProUGUI versionLabel;
        [SerializeField] private GameObject confirmResetPanel;
        [SerializeField] private Button confirmResetYes;
        [SerializeField] private Button confirmResetNo;
        [SerializeField] private Color qualitySelected = new Color(0.96f, 0.55f, 0.11f);
        [SerializeField] private Color qualityNormal = new Color(0.18f, 0.26f, 0.16f);

        private SettingsManager _settings;
        private bool _suppress;

        protected override void Awake()
        {
            base.Awake();
            GameServices.TryGet(out _settings);

            musicSlider?.onValueChanged.AddListener(v => { if (!_suppress && _settings != null) _settings.MusicVolume = v; });
            sfxSlider?.onValueChanged.AddListener(v =>
            {
                if (_suppress || _settings == null) return;
                _settings.SfxVolume = v;
            });
            vibrationToggle?.onValueChanged.AddListener(v => { if (!_suppress && _settings != null) { _settings.Vibration = v; _settings.Vibrate(); } });
            qualityLowButton?.onClick.AddListener(() => SetQuality(0));
            qualityMediumButton?.onClick.AddListener(() => SetQuality(1));
            qualityHighButton?.onClick.AddListener(() => SetQuality(2));
            opacitySlider?.onValueChanged.AddListener(v => { if (!_suppress && _settings != null) _settings.ButtonOpacity = v; });
            sizeSlider?.onValueChanged.AddListener(v => { if (!_suppress && _settings != null) _settings.ButtonSize = v; });
            privacyButton?.onClick.AddListener(() => Application.OpenURL(GameConfig.Instance.privacyPolicyUrl));
            creditsButton?.onClick.AddListener(() => creditsPanel?.SetActive(true));
            creditsCloseButton?.onClick.AddListener(() => creditsPanel?.SetActive(false));
            resetProgressButton?.onClick.AddListener(() => confirmResetPanel?.SetActive(true));
            confirmResetNo?.onClick.AddListener(() => confirmResetPanel?.SetActive(false));
            confirmResetYes?.onClick.AddListener(ResetProgress);
            closeButton?.onClick.AddListener(() => Hide());
            if (versionLabel != null) versionLabel.text = $"v{Application.version}";
        }

        protected override void OnShown()
        {
            if (_settings == null) GameServices.TryGet(out _settings);
            if (_settings == null) return;
            _suppress = true;
            if (musicSlider != null) musicSlider.value = _settings.MusicVolume;
            if (sfxSlider != null) sfxSlider.value = _settings.SfxVolume;
            if (vibrationToggle != null) vibrationToggle.isOn = _settings.Vibration;
            if (opacitySlider != null) opacitySlider.value = _settings.ButtonOpacity;
            if (sizeSlider != null) sizeSlider.value = _settings.ButtonSize;
            _suppress = false;
            RefreshQuality();
            creditsPanel?.SetActive(false);
            confirmResetPanel?.SetActive(false);
        }

        private void SetQuality(int level)
        {
            if (_settings == null) return;
            _settings.GraphicsQuality = level;
            RefreshQuality();
        }

        private void RefreshQuality()
        {
            int q = _settings != null ? _settings.GraphicsQuality : 1;
            Paint(qualityLowButton, q == 0);
            Paint(qualityMediumButton, q == 1);
            Paint(qualityHighButton, q == 2);
        }

        private void Paint(Button button, bool selected)
        {
            if (button == null) return;
            var img = button.GetComponent<Image>();
            if (img != null) img.color = selected ? qualitySelected : qualityNormal;
        }

        private void ResetProgress()
        {
            confirmResetPanel?.SetActive(false);
            if (GameServices.TryGet<SaveManager>(out var save))
            {
                save.ResetAll();
                // Reload the main menu so every screen rebuilds from the fresh save.
                GameServices.Get<SceneLoader>().Load(SceneId.MainMenu);
            }
        }
    }
}
