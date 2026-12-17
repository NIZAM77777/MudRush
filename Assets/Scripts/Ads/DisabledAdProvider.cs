using System;

namespace MudRider.Ads
{
    /// <summary>Provider used when ads are turned off. Every call reports "not available".</summary>
    public class DisabledAdProvider : IAdProvider
    {
        public string Name => "Disabled";
        public bool IsInitialized => true;
        public bool IsRewardedReady => false;
        public bool IsInterstitialReady => false;

        public void Initialize(AdConfig config, Action onInitialized) => onInitialized?.Invoke();
        public void LoadRewarded() { }
        public void ShowRewarded(Action<bool> onFinished) => onFinished?.Invoke(false);
        public void LoadInterstitial() { }
        public void ShowInterstitial(Action onClosed) => onClosed?.Invoke();
        public void ShowBanner() { }
        public void HideBanner() { }
        public void Tick() { }
    }
}
