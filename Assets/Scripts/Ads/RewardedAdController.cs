using System;
using UnityEngine;

namespace MudRider.Ads
{
    public enum RewardedPlacement
    {
        Revive,
        DoubleCoins,
        BonusReward
    }

    /// <summary>
    /// Rewarded ad placements. Guards against double callbacks and keeps an ad pre-loaded.
    /// </summary>
    public class RewardedAdController
    {
        private readonly IAdProvider _provider;
        private readonly AdConfig _config;
        private bool _showing;

        public RewardedAdController(IAdProvider provider, AdConfig config)
        {
            _provider = provider;
            _config = config;
        }

        public bool IsPlacementEnabled(RewardedPlacement placement)
        {
            if (_config == null || _config.providerMode == AdConfig.ProviderMode.Disabled) return false;
            switch (placement)
            {
                case RewardedPlacement.Revive: return _config.rewardedReviveEnabled;
                case RewardedPlacement.DoubleCoins: return _config.rewardedDoubleCoinsEnabled;
                default: return true;
            }
        }

        public bool IsReady(RewardedPlacement placement)
        {
            return IsPlacementEnabled(placement) && _provider.IsRewardedReady && !_showing;
        }

        public void Show(RewardedPlacement placement, Action<bool> onFinished)
        {
            if (!IsReady(placement))
            {
                _provider.LoadRewarded();
                onFinished?.Invoke(false);
                return;
            }

            _showing = true;
            bool done = false;
            _provider.ShowRewarded(rewarded =>
            {
                if (done) return;
                done = true;
                _showing = false;
                Debug.Log($"[Ads] Rewarded ({placement}) finished, rewarded={rewarded}");
                onFinished?.Invoke(rewarded);
            });
        }

        public void Preload()
        {
            _provider.LoadRewarded();
        }
    }
}
