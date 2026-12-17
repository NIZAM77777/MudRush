using System;

namespace MudRider.Ads
{
    /// <summary>
    /// Abstraction over an ad SDK so the game runs with no ads (Disabled), fake ads (Mock) or AdMob.
    /// </summary>
    public interface IAdProvider
    {
        string Name { get; }
        bool IsInitialized { get; }
        bool IsRewardedReady { get; }
        bool IsInterstitialReady { get; }

        void Initialize(AdConfig config, Action onInitialized);
        void LoadRewarded();
        void ShowRewarded(Action<bool> onFinished);
        void LoadInterstitial();
        void ShowInterstitial(Action onClosed);
        void ShowBanner();
        void HideBanner();
        void Tick();
    }
}
