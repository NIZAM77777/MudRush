using System;
using MudRider.Core;
using MudRider.Economy;
using MudRider.Save;

namespace MudRider.Progression
{
    /// <summary>
    /// A once-per-day coin gift with a streak. Entirely offline; uses the device clock.
    /// </summary>
    public class DailyRewardManager
    {
        private readonly SaveManager _save;
        private readonly CurrencyManager _currency;
        private readonly GameConfig _config;

        public event Action<int, int> OnRewardClaimed; // coins, streak

        public DailyRewardManager(SaveManager save, CurrencyManager currency, GameConfig config)
        {
            _save = save;
            _currency = currency;
            _config = config;
        }

        public bool Enabled => _config.dailyRewardEnabled && _config.dailyRewardCoins != null && _config.dailyRewardCoins.Length > 0;

        public int CurrentStreak => _save.Data.dailyRewardStreak;

        public bool IsAvailable
        {
            get
            {
                if (!Enabled) return false;
                if (string.IsNullOrEmpty(_save.Data.lastDailyRewardUtc)) return true;
                if (!DateTime.TryParse(_save.Data.lastDailyRewardUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var last))
                {
                    return true;
                }

                return DateTime.UtcNow.Date > last.Date;
            }
        }

        public TimeSpan TimeUntilNext
        {
            get
            {
                if (IsAvailable) return TimeSpan.Zero;
                var tomorrow = DateTime.UtcNow.Date.AddDays(1);
                return tomorrow - DateTime.UtcNow;
            }
        }

        /// <summary>The coins the next claim will give.</summary>
        public int NextRewardAmount
        {
            get
            {
                int streakIndex = ComputeNextStreakIndex();
                return _config.dailyRewardCoins[streakIndex];
            }
        }

        private int ComputeNextStreakIndex()
        {
            int streak = _save.Data.dailyRewardStreak;
            if (!string.IsNullOrEmpty(_save.Data.lastDailyRewardUtc)
                && DateTime.TryParse(_save.Data.lastDailyRewardUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var last))
            {
                // Missing a day resets the streak.
                if ((DateTime.UtcNow.Date - last.Date).TotalDays > 1.5)
                {
                    streak = 0;
                }
            }

            return Math.Min(streak, _config.dailyRewardCoins.Length - 1);
        }

        public bool TryClaim(out int coins)
        {
            coins = 0;
            if (!IsAvailable)
            {
                return false;
            }

            int index = ComputeNextStreakIndex();
            coins = _config.dailyRewardCoins[index];
            _currency.Add(coins);

            _save.Data.dailyRewardStreak = index + 1;
            if (_save.Data.dailyRewardStreak >= _config.dailyRewardCoins.Length)
            {
                _save.Data.dailyRewardStreak = 0;
            }
            _save.Data.lastDailyRewardUtc = DateTime.UtcNow.ToString("o");
            _save.MarkDirty();
            _save.Save();

            OnRewardClaimed?.Invoke(coins, index + 1);
            return true;
        }
    }
}
