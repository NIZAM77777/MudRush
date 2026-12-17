namespace MudRider.Level
{
    /// <summary>
    /// 1 star: finish. 2 stars: finish under the target time. 3 stars: target time and the coin goal.
    /// </summary>
    public static class LevelStarCalculator
    {
        public static int Calculate(LevelData level, float time, int coinsCollected)
        {
            if (level == null) return 0;
            int stars = 1;
            bool underTime = time <= level.targetTime;
            if (underTime) stars = 2;
            if (underTime && coinsCollected >= level.RequiredCoinsForThreeStars) stars = 3;
            return stars;
        }

        public static bool TimeStarEarned(LevelData level, float time) => level != null && time <= level.targetTime;

        public static bool CoinStarEarned(LevelData level, int coins) => level != null && coins >= level.RequiredCoinsForThreeStars;
    }
}
