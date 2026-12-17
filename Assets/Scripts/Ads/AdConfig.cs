using UnityEngine;

namespace MudRider.Ads
{
    /// <summary>
    /// Ad settings. Development builds use the mock provider or Google test ad units; the real
    /// unit ids are filled in by the developer before release.
    /// </summary>
    [CreateAssetMenu(menuName = "MudRider/Ads/Ad Config", fileName = "AdConfig")]
    public class AdConfig : ScriptableObject
    {
        public enum ProviderMode
        {
            Disabled,
            Mock,
            AdMob
        }

        [Header("Mode")]
        [Tooltip("Disabled: no ads at all. Mock: fake ads that always succeed (for testing flows). AdMob: real SDK.")]
        public ProviderMode providerMode = ProviderMode.Mock;
        [Tooltip("When true, Google's published test ad unit ids are used regardless of the ids below.")]
        public bool useTestAds = true;
        [Tooltip("Device ids registered as test devices with AdMob.")]
        public string[] testDeviceIds = new string[0];

        [Header("Android ad unit ids (live)")]
        public string androidAppId = "";
        public string androidRewardedId = "";
        public string androidInterstitialId = "";
        public string androidBannerId = "";

        [Header("Placements")]
        public bool rewardedReviveEnabled = true;
        public bool rewardedDoubleCoinsEnabled = true;
        public bool interstitialsEnabled = true;
        public bool bannerOnMainMenu = false;
        [Tooltip("Never show an interstitial before the player has completed this many levels.")]
        public int interstitialMinLevelCompletions = 3;

        [Header("Consent")]
        [Tooltip("Request the Google UMP consent form on first launch where required (EEA/UK).")]
        public bool requestConsent = true;

        // Google's public test ids (https://developers.google.com/admob/unity/test-ads).
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        public const string TestAndroidInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string TestAndroidBanner = "ca-app-pub-3940256099942544/6300978111";

        public string RewardedId => useTestAds || string.IsNullOrEmpty(androidRewardedId) ? TestAndroidRewarded : androidRewardedId;
        public string InterstitialId => useTestAds || string.IsNullOrEmpty(androidInterstitialId) ? TestAndroidInterstitial : androidInterstitialId;
        public string BannerId => useTestAds || string.IsNullOrEmpty(androidBannerId) ? TestAndroidBanner : androidBannerId;
    }
}
