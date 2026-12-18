using System;
using MudRider.Core;
using MudRider.Save;
using UnityEngine;

namespace MudRider.Ads
{
    /// <summary>
    /// Entry point for every ad request in the game. Picks the provider from <see cref="AdConfig"/> and
    /// exposes the rewarded and interstitial controllers.
    /// </summary>
    public class AdManager : MonoBehaviour
    {
        private IAdProvider _provider;
        private AdConfig _config;

        public RewardedAdController Rewarded { get; private set; }
        public InterstitialAdController Interstitial { get; private set; }
        public bool AdsEnabled => _config != null && _config.providerMode != AdConfig.ProviderMode.Disabled;
        public string ProviderName => _provider?.Name ?? "none";

        public event Action OnInitialized;

        public void Initialize(AdConfig config, GameConfig gameConfig, SaveManager save)
        {
            _config = config != null ? config : ScriptableObject.CreateInstance<AdConfig>();
            if (config == null)
            {
                _config.providerMode = AdConfig.ProviderMode.Disabled;
            }

            _provider = CreateProvider(_config);
            Rewarded = new RewardedAdController(_provider, _config);
            Interstitial = new InterstitialAdController(_provider, _config, gameConfig, save);

            _provider.Initialize(_config, () =>
            {
                Debug.Log($"[AdManager] Provider '{_provider.Name}' ready (testAds={_config.useTestAds}).");
                OnInitialized?.Invoke();
            });
        }

        private IAdProvider CreateProvider(AdConfig config)
        {
            switch (config.providerMode)
            {
                case AdConfig.ProviderMode.Disabled:
                    return new DisabledAdProvider();

                case AdConfig.ProviderMode.AdMob:
#if MUDRIDER_ADMOB && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                    return new AdMobAdProvider();
#elif UNITY_EDITOR
                    // In the Editor the AdMob SDK cannot serve ads, so use the visible Mock overlay for QA and demos.
                    // A device build takes the real AdMobAdProvider above (with test ad units).
                    return CreateMock();
#else
                    Debug.LogWarning("[AdManager] AdMob requested but the SDK define MUDRIDER_ADMOB is not set for this platform. Falling back to Mock.");
                    return CreateMock();
#endif

                default:
                    return CreateMock();
            }
        }

        private IAdProvider CreateMock()
        {
            var overlayGo = new GameObject("MockAdOverlay");
            overlayGo.transform.SetParent(transform, false);
            var overlay = overlayGo.AddComponent<MockAdOverlay>();
            return new MockAdProvider(this, overlay);
        }

        private void Update()
        {
            _provider?.Tick();
        }

        public void ShowBanner()
        {
            if (_config != null && _config.bannerOnMainMenu) _provider?.ShowBanner();
        }

        public void HideBanner()
        {
            _provider?.HideBanner();
        }
    }
}
