using System;
using UnityEngine;

namespace MudRider.Ads
{
    /// <summary>
    /// A provider that behaves like a real network (load delay, occasional no-fill) but never contacts
    /// anything. Shows a visible "TEST AD" overlay so flows can be verified on device without an SDK.
    /// </summary>
    public class MockAdProvider : IAdProvider
    {
        private readonly MonoBehaviour _host;
        private readonly MockAdOverlay _overlay;
        private float _rewardedReadyAt = -1f;
        private float _interstitialReadyAt = -1f;
        private bool _rewardedLoaded;
        private bool _interstitialLoaded;
        private bool _showing;

        [Tooltip("Fraction of loads that fail, to exercise no-fill handling.")]
        public float noFillChance = 0.1f;
        public float loadDelay = 1.2f;

        public MockAdProvider(MonoBehaviour host, MockAdOverlay overlay)
        {
            _host = host;
            _overlay = overlay;
        }

        public string Name => "Mock";
        public bool IsInitialized { get; private set; }
        public bool IsRewardedReady => _rewardedLoaded && !_showing;
        public bool IsInterstitialReady => _interstitialLoaded && !_showing;

        public void Initialize(AdConfig config, Action onInitialized)
        {
            IsInitialized = true;
            onInitialized?.Invoke();
            LoadRewarded();
            LoadInterstitial();
        }

        public void LoadRewarded()
        {
            if (_rewardedLoaded || _rewardedReadyAt >= 0f) return;
            _rewardedReadyAt = Time.unscaledTime + loadDelay;
        }

        public void LoadInterstitial()
        {
            if (_interstitialLoaded || _interstitialReadyAt >= 0f) return;
            _interstitialReadyAt = Time.unscaledTime + loadDelay;
        }

        public void Tick()
        {
            if (_rewardedReadyAt >= 0f && Time.unscaledTime >= _rewardedReadyAt)
            {
                _rewardedReadyAt = -1f;
                if (UnityEngine.Random.value >= noFillChance) _rewardedLoaded = true;
                else _rewardedReadyAt = Time.unscaledTime + loadDelay * 2f; // retry
            }

            if (_interstitialReadyAt >= 0f && Time.unscaledTime >= _interstitialReadyAt)
            {
                _interstitialReadyAt = -1f;
                if (UnityEngine.Random.value >= noFillChance) _interstitialLoaded = true;
                else _interstitialReadyAt = Time.unscaledTime + loadDelay * 2f;
            }
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(false);
                return;
            }

            _showing = true;
            _rewardedLoaded = false;
            _overlay.Show("TEST REWARDED AD", true, rewarded =>
            {
                _showing = false;
                LoadRewarded();
                onFinished?.Invoke(rewarded);
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady)
            {
                onClosed?.Invoke();
                return;
            }

            _showing = true;
            _interstitialLoaded = false;
            _overlay.Show("TEST INTERSTITIAL AD", false, _ =>
            {
                _showing = false;
                LoadInterstitial();
                onClosed?.Invoke();
            });
        }

        public void ShowBanner()
        {
            _overlay.ShowBanner(true);
        }

        public void HideBanner()
        {
            _overlay.ShowBanner(false);
        }
    }
}
