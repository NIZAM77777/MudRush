using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// Global tunables shared by many systems. One asset lives in Resources so it is always reachable.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Config/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public const string ResourcePath = "Config/GameConfig";

        [Header("Identity")]
        public string gameTitle = "MUD RIDER: OFFROAD TRIALS";
        public string studioName = "MN7 Studios";
        public string privacyPolicyUrl = "https://mn7studios.example.com/privacy";

        [Header("Rewards")]
        [Tooltip("Coins awarded the first time a level is completed.")]
        public int firstCompletionReward = 60;
        [Tooltip("Coins awarded for every replay completion.")]
        public int replayCompletionReward = 15;
        [Tooltip("Coins awarded per star the first time that star is earned.")]
        public int rewardPerNewStar = 25;
        [Tooltip("Coins awarded when every level of a world has been completed.")]
        public int worldCompletionReward = 400;
        [Tooltip("Multiplier applied to level completion coins when the player watches a rewarded ad.")]
        public int rewardedAdCoinMultiplier = 2;

        [Header("Daily Reward")]
        public bool dailyRewardEnabled = true;
        public int[] dailyRewardCoins = { 50, 75, 100, 125, 150, 200, 300 };

        [Header("Progression")]
        [Tooltip("Stars required to unlock a world when the world has no explicit override.")]
        public int defaultWorldUnlockStars = 15;

        [Header("Gameplay")]
        [Tooltip("Seconds the bike must be upside down and nearly still before a crash is triggered.")]
        public float upsideDownCrashDelay = 1.2f;
        [Tooltip("How long the crash transition takes before the crash screen appears.")]
        public float crashScreenDelay = 1.1f;
        [Tooltip("Vertical distance below the lowest terrain point that counts as falling off the track.")]
        public float killZoneDepth = 12f;
        [Tooltip("Starting coins for a brand new player.")]
        public int startingCoins = 0;

        [Header("Ads")]
        [Tooltip("Show an interstitial after this many level completions (0 disables).")]
        public int interstitialEveryNCompletions = 3;
        [Tooltip("Minimum seconds between interstitials.")]
        public float interstitialMinInterval = 180f;

        [Header("Physics")]
        public Vector2 gravity = new Vector2(0f, -20f);

        private static GameConfig _instance;

        public static GameConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<GameConfig>(ResourcePath);
                    if (_instance == null)
                    {
                        Debug.LogWarning("[GameConfig] No GameConfig found in Resources, using defaults.");
                        _instance = CreateInstance<GameConfig>();
                    }
                }

                return _instance;
            }
        }
    }
}
