using System;
using MudRider.Core;
using MudRider.Save;
using UnityEngine;

namespace MudRider.Ads
{
    /// <summary>
    /// Interstitial frequency control: only after level completions, never before the player has
    /// finished a few levels, at most once every N completions and never more often than the
    /// configured interval.
    /// </summary>
    public class InterstitialAdController
    {
        private readonly IAdProvider _provider;
        private readonly AdConfig _adConfig;
        private readonly GameConfig _gameConfig;
        private readonly SaveManager _save;
        private bool _showing;

        public InterstitialAdController(IAdProvider provider, AdConfig adConfig, GameConfig gameConfig, SaveManager save)
        {
            _provider = provider;
            _adConfig = adConfig;
            _gameConfig = gameConfig;
            _save = save;
        }

        public bool ShouldShowAfterLevelComplete()
        {
            if (_adConfig == null || !_adConfig.interstitialsEnabled) return false;
            if (_adConfig.providerMode == AdConfig.ProviderMode.Disabled) return false;
            if (_gameConfig.interstitialEveryNCompletions <= 0) return false;
            if (_save.Data.totalLevelCompletions < _adConfig.interstitialMinLevelCompletions) return false;

            _save.Data.interstitialCounter++;
            _save.MarkDirty();
            if (_save.Data.interstitialCounter < _gameConfig.interstitialEveryNCompletions) return false;

            if (!string.IsNullOrEmpty(_save.Data.lastInterstitialUtc)
                && DateTime.TryParse(_save.Data.lastInterstitialUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var last))
            {
                if ((DateTime.UtcNow - last).TotalSeconds < _gameConfig.interstitialMinInterval)
                {
                    return false;
                }
            }

            return _provider.IsInterstitialReady;
        }

        /// <summary>Shows if the rules allow; always invokes onDone exactly once.</summary>
        public void TryShowAfterLevelComplete(Action onDone)
        {
            if (_showing || !ShouldShowAfterLevelComplete())
            {
                _provider.LoadInterstitial();
                onDone?.Invoke();
                return;
            }

            _showing = true;
            bool done = false;
            _save.Data.interstitialCounter = 0;
            _save.Data.lastInterstitialUtc = DateTime.UtcNow.ToString("o");
            _save.MarkDirty();

            _provider.ShowInterstitial(() =>
            {
                if (done) return;
                done = true;
                _showing = false;
                Debug.Log("[Ads] Interstitial closed.");
                onDone?.Invoke();
            });
        }
    }
}
