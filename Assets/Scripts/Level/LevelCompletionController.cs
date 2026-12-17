using System;
using MudRider.Ads;
using MudRider.Core;
using MudRider.Progression;
using MudRider.Save;
using UnityEngine;

namespace MudRider.Level
{
    /// <summary>
    /// Turns a finished run into a saved result and a reward, exactly once per completion.
    /// </summary>
    public class LevelCompletionController
    {
        public class Outcome
        {
            public LevelData level;
            public float time;
            public int coinsCollected;
            public int coinsTotal;
            public int stars;
            public bool timeStar;
            public bool coinStar;
            public LevelResultDelta delta;
            public RewardBreakdown reward;
            public LevelData nextLevel;
            public bool doubledCoins;
        }

        private readonly ProgressionManager _progression;
        private readonly RewardManager _rewards;
        private readonly SaveManager _save;
        private bool _consumed;

        public event Action<Outcome> OnCompleted;

        public LevelCompletionController(ProgressionManager progression, RewardManager rewards, SaveManager save)
        {
            _progression = progression;
            _rewards = rewards;
            _save = save;
        }

        public void Reset()
        {
            _consumed = false;
        }

        public Outcome Complete(LevelData level, float time, int coinsCollected, int coinsTotal, LevelData nextLevel)
        {
            if (_consumed)
            {
                Debug.LogWarning("[LevelCompletion] Completion already processed for this run; ignoring duplicate.");
                return null;
            }
            _consumed = true;

            var outcome = new Outcome
            {
                level = level,
                time = time,
                coinsCollected = coinsCollected,
                coinsTotal = coinsTotal,
                stars = LevelStarCalculator.Calculate(level, time, coinsCollected),
                timeStar = LevelStarCalculator.TimeStarEarned(level, time),
                coinStar = LevelStarCalculator.CoinStarEarned(level, coinsCollected),
                nextLevel = nextLevel
            };

            outcome.delta = _progression.RecordResult(level, outcome.stars, time, coinsCollected);
            outcome.reward = _rewards.CalculateLevelReward(level, outcome.delta, coinsCollected);
            _rewards.Grant(outcome.reward, outcome.delta);
            _save.Save();

            OnCompleted?.Invoke(outcome);
            return outcome;
        }

        /// <summary>Rewarded-ad bonus. Returns the extra coins granted (0 if already doubled).</summary>
        public int DoubleCoins(Outcome outcome)
        {
            if (outcome == null || outcome.doubledCoins) return 0;
            outcome.doubledCoins = true;
            int extra = _rewards.GrantDoubleCoins(outcome.reward);
            _save.Save();
            return extra;
        }
    }
}
