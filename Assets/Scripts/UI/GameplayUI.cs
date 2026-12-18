using System.Collections;
using MudRider.Core;
using MudRider.Input;
using MudRider.Level;
using MudRider.Save;
using MudRider.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MudRider.UI
{
    /// <summary>
    /// In-game HUD and touch controls.
    /// </summary>
    public class GameplayUI : UIScreen
    {
        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI timerLabel;
        [SerializeField] private TextMeshProUGUI coinLabel;
        [SerializeField] private TextMeshProUGUI levelLabel;
        [SerializeField] private Image progressFill;
        [SerializeField] private RectTransform progressMarker;
        [SerializeField] private RectTransform progressTrack;
        [SerializeField] private TextMeshProUGUI countdownLabel;
        [SerializeField] private UIToast toast;
        [SerializeField] private Button pauseButton;

        [Header("Controls")]
        [SerializeField] private RectTransform controlsRoot;
        [SerializeField] private TouchControlButton leanBackButton;
        [SerializeField] private TouchControlButton leanForwardButton;
        [SerializeField] private TouchControlButton brakeButton;
        [SerializeField] private TouchControlButton throttleButton;

        private BikeInputHandler _input;
        private LevelManager _manager;
        private SettingsManager _settings;
        private float _lastTimerValue = -1f;
        private int _lastCoins;
        private Coroutine _coinPop;

        public void Bind(BikeInputHandler input, LevelManager manager)
        {
            _input = input;
            _manager = manager;
            GameServices.TryGet(out _settings);

            if (leanBackButton != null) leanBackButton.OnHeldChanged += held => _input?.SetLeanBack(held);
            if (leanForwardButton != null) leanForwardButton.OnHeldChanged += held => _input?.SetLeanForward(held);
            if (brakeButton != null) brakeButton.OnHeldChanged += held => _input?.SetBrake(held);
            if (throttleButton != null) throttleButton.OnHeldChanged += held => _input?.SetThrottle(held);
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveAllListeners();
                pauseButton.onClick.AddListener(() => _manager?.Pause());
            }

            if (_settings != null)
            {
                _settings.OnSettingsChanged -= ApplyControlSettings;
                _settings.OnSettingsChanged += ApplyControlSettings;
            }
            ApplyControlSettings();
            HideCountdown();
            _lastCoins = 0;
            if (coinLabel != null) coinLabel.transform.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.OnSettingsChanged -= ApplyControlSettings;
        }

        private void ApplyControlSettings()
        {
            float opacity = _settings != null ? _settings.ButtonOpacity : 0.75f;
            float size = _settings != null ? _settings.ButtonSize : 1f;
            foreach (var b in new[] { leanBackButton, leanForwardButton, brakeButton, throttleButton })
            {
                if (b == null) continue;
                b.SetOpacity(opacity);
                b.SetSizeScale(size);
            }
        }

        public void SetTimer(float seconds)
        {
            if (timerLabel == null) return;
            if (Mathf.Abs(seconds - _lastTimerValue) < 0.01f) return;
            _lastTimerValue = seconds;
            timerLabel.text = MathUtil.FormatTime(seconds);
        }

        public void SetCoins(int collected, int total)
        {
            if (coinLabel != null)
            {
                coinLabel.text = $"{collected}/{total}";
                if (collected > _lastCoins && isActiveAndEnabled)
                {
                    if (_coinPop != null) StopCoroutine(_coinPop);
                    _coinPop = StartCoroutine(PopText(coinLabel.transform));
                }
            }
            _lastCoins = collected;
        }

        // Scale-pop so the coin counter answers each pickup instead of snapping. Unscaled so it
        // still animates if a pickup lands on a pause edge.
        private static IEnumerator PopText(Transform t)
        {
            const float d = 0.18f;
            float e = 0f;
            while (e < d)
            {
                e += Time.unscaledDeltaTime;
                t.localScale = Vector3.one * (1f + Mathf.Sin(Mathf.Clamp01(e / d) * Mathf.PI) * 0.35f);
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        public void SetLevelName(string name, int number)
        {
            if (levelLabel != null) levelLabel.text = $"{number}. {name}";
        }

        public void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (progressFill != null) progressFill.fillAmount = value;
            if (progressMarker != null && progressTrack != null)
            {
                float width = progressTrack.rect.width;
                progressMarker.anchoredPosition = new Vector2(Mathf.Lerp(-width * 0.5f, width * 0.5f, value), progressMarker.anchoredPosition.y);
            }
        }

        public void ShowCountdown(string text)
        {
            if (countdownLabel == null) return;
            countdownLabel.gameObject.SetActive(true);
            countdownLabel.text = text;
            countdownLabel.transform.localScale = Vector3.one * 1.3f;
        }

        public void HideCountdown()
        {
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
        }

        public void ShowToast(string message)
        {
            if (toast != null) toast.Show(message);
        }

        public void SetControlsVisible(bool visible)
        {
            if (controlsRoot != null) controlsRoot.gameObject.SetActive(visible);
            if (!visible) _input?.ClearAll();
        }

        private void Update()
        {
            if (countdownLabel != null && countdownLabel.gameObject.activeSelf)
            {
                countdownLabel.transform.localScale = Vector3.Lerp(countdownLabel.transform.localScale, Vector3.one, Time.unscaledDeltaTime * 8f);
            }
        }
    }
}
