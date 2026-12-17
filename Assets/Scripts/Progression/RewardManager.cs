using MudRider.Core;
using MudRider.Economy;
using MudRider.Level;
using UnityEngine;

namespace MudRider.Progression
{
    /// <summary>
    /// Converts level results into coin payouts. Pays once per new achievement; replays pay a
    /// smaller fixed amount plus the coins picked up on the track.
    /// </summary>
    public class RewardManager
    {
        private readonly CurrencyManager _currency;
        private readonly ProgressionManager _progression;
        private readonly GameConfig _config;

        public RewardManager(CurrencyManager currency, ProgressionManager progression, GameConfig config)
        {
            _currency = currency;
            _progression = progression;
            _config = config;
        }

        public RewardBreakdown CalculateLevelReward(LevelData level, LevelResultDelta delta, int coinsCollected)
        {
            var breakdown = new RewardBreakdown
            {
                collectedCoins = Mathf.Max(0, coinsCollected)
            };

            if (delta.firstCompletion)
            {
                breakdown.completionBonus = _config.firstCompletionReward + level.bonusFirstCompletionCoins;
            }
            else
            {
                breakdown.completionBonus = _config.replayCompletionReward;
            }

            breakdown.starBonus = delta.NewStarsEarned * _config.rewardPerNewStar;

            if (delta.worldJustCompleted != null && !_progression.HasWorldRewardBeenPaid(delta.worldJustCompleted))
            {
                breakdown.worldBonus = _config.worldCompletionReward;
            }

            return breakdown;
        }

        /// <summary>Pays the breakdown out. Safe to call once per completion; the caller guards double calls.</summary>
        public void Grant(RewardBreakdown breakdown, LevelResultDelta delta)
        {
            if (breakdown.worldBonus > 0 && delta.worldJustCompleted != null)
            {
                _progression.MarkWorldRewardPaid(delta.worldJustCompleted);
            }

            _currency.Add(breakdown.Total);
        }

        /// <summary>Extra coins when the player watches a rewarded ad on the results screen.</summary>
        public int GrantDoubleCoins(RewardBreakdown breakdown)
        {
            int extra = breakdown.Total * (_config.rewardedAdCoinMultiplier - 1);
            if (extra > 0)
            {
                _currency.Add(extra);
            }
            return extra;
        }
    }

    public class RewardBreakdown
    {
        public int collectedCoins;
        public int completionBonus;
        public int starBonus;
        public int worldBonus;

        public int Total => collectedCoins + completionBonus + starBonus + worldBonus;
    }
}
