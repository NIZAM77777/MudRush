#if MUDRIDER_ADMOB
using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace MudRider.Ads
{
    /// <summary>
    /// Google Mobile Ads implementation. Compiled only when the MUDRIDER_ADMOB scripting define is set,
    /// which the setup tool adds after the Google Mobile Ads Unity plugin has been imported.
    /// </summary>
    public class AdMobAdProvider : IAdProvider
    {
        private AdConfig _config;
        private RewardedAd _rewarded;
        private InterstitialAd _interstitial;
        private BannerView _banner;
        private bool _rewardedLoading;
        private bool _interstitialLoading;
        private float _rewardedRetryAt = -1f;
        private float _interstitialRetryAt = -1f;
        private int _rewardedFailures;
        private int _interstitialFailures;

        // Callbacks from the SDK arrive off the main thread; queue them for Tick().
        private readonly Queue<Action> _mainThreadQueue = new Queue<Action>();
        private readonly object _queueLock = new object();

        public string Name => "AdMob";
        public bool IsInitialized { get; private set; }
        public bool IsRewardedReady => _rewarded != null && _rewarded.CanShowAd();
        public bool IsInterstitialReady => _interstitial != null && _interstitial.CanShowAd();

        public void Initialize(AdConfig config, Action onInitialized)
        {
            _config = config;

            var requestConfig = new RequestConfiguration
            {
                TestDeviceIds = new List<string>(config.testDeviceIds ?? new string[0])
            };
            MobileAds.SetRequestConfiguration(requestConfig);
            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            if (config.requestConsent)
            {
                RequestConsentThenInit(onInitialized);
            }
            else
            {
                InitSdk(onInitialized);
            }
        }

        private void RequestConsentThenInit(Action onInitialized)
        {
            var parameters = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
            ConsentInformation.Update(parameters, updateError =>
            {
                if (updateError != null)
                {
                    Debug.LogWarning($"[AdMob] Consent update failed: {updateError.Message}");
                    InitSdk(onInitialized);
                    return;
                }

                ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                {
                    if (formError != null)
                    {
                        Debug.LogWarning($"[AdMob] Consent form error: {formError.Message}");
                    }

                    if (ConsentInformation.CanRequestAds())
                    {
                        InitSdk(onInitialized);
                    }
                    else
                    {
                        Debug.Log("[AdMob] Consent not granted; ads will not be requested.");
                        onInitialized?.Invoke();
                    }
                });
            });
        }

        private void InitSdk(Action onInitialized)
        {
            MobileAds.Initialize(status =>
            {
                Enqueue(() =>
                {
                    IsInitialized = true;
                    Debug.Log("[AdMob] Initialized.");
                    onInitialized?.Invoke();
                    LoadRewarded();
                    LoadInterstitial();
                });
            });
        }

        private void Enqueue(Action action)
        {
            lock (_queueLock)
            {
                _mainThreadQueue.Enqueue(action);
            }
        }

        public void Tick()
        {
            while (true)
            {
                Action action;
                lock (_queueLock)
                {
                    if (_mainThreadQueue.Count == 0) break;
                    action = _mainThreadQueue.Dequeue();
                }
                action?.Invoke();
            }

            if (_rewardedRetryAt >= 0f && Time.unscaledTime >= _rewardedRetryAt)
            {
                _rewardedRetryAt = -1f;
                LoadRewarded();
            }

            if (_interstitialRetryAt >= 0f && Time.unscaledTime >= _interstitialRetryAt)
            {
                _interstitialRetryAt = -1f;
                LoadInterstitial();
            }
        }

        private static float RetryDelay(int failures)
        {
            return Mathf.Min(60f, 5f * Mathf.Pow(2f, Mathf.Clamp(failures, 0, 4)));
        }

        // ---------- Rewarded ----------

        public void LoadRewarded()
        {
            if (!IsInitialized || _rewardedLoading || IsRewardedReady) return;
            _rewardedLoading = true;

            if (_rewarded != null)
            {
                _rewarded.Destroy();
                _rewarded = null;
            }

            RewardedAd.Load(_config.RewardedId, new AdRequest(), (ad, error) =>
            {
                Enqueue(() =>
                {
                    _rewardedLoading = false;
                    if (error != null || ad == null)
                    {
                        _rewardedFailures++;
                        _rewardedRetryAt = Time.unscaledTime + RetryDelay(_rewardedFailures);
                        Debug.LogWarning($"[AdMob] Rewarded load failed: {error?.GetMessage()}");
                        return;
                    }

                    _rewardedFailures = 0;
                    _rewarded = ad;
                });
            });
        }

        public void ShowRewarded(Action<bool> onFinished)
        {
            if (!IsRewardedReady)
            {
                onFinished?.Invoke(false);
                LoadRewarded();
                return;
            }

            bool rewarded = false;
            bool finished = false;
            var ad = _rewarded;

            void Finish()
            {
                if (finished) return;
                finished = true;
                Enqueue(() =>
                {
                    onFinished?.Invoke(rewarded);
                    LoadRewarded();
                });
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += err =>
            {
                Debug.LogWarning($"[AdMob] Rewarded show failed: {err?.GetMessage()}");
                Finish();
            };

            ad.Show(reward => { rewarded = true; });
        }

        // ---------- Interstitial ----------

        public void LoadInterstitial()
        {
            if (!IsInitialized || _interstitialLoading || IsInterstitialReady) return;
            _interstitialLoading = true;

            if (_interstitial != null)
            {
                _interstitial.Destroy();
                _interstitial = null;
            }

            InterstitialAd.Load(_config.InterstitialId, new AdRequest(), (ad, error) =>
            {
                Enqueue(() =>
                {
                    _interstitialLoading = false;
                    if (error != null || ad == null)
                    {
                        _interstitialFailures++;
                        _interstitialRetryAt = Time.unscaledTime + RetryDelay(_interstitialFailures);
                        Debug.LogWarning($"[AdMob] Interstitial load failed: {error?.GetMessage()}");
                        return;
                    }

                    _interstitialFailures = 0;
                    _interstitial = ad;
                });
            });
        }

        public void ShowInterstitial(Action onClosed)
        {
            if (!IsInterstitialReady)
            {
                onClosed?.Invoke();
                LoadInterstitial();
                return;
            }

            bool finished = false;
            var ad = _interstitial;

            void Finish()
            {
                if (finished) return;
                finished = true;
                Enqueue(() =>
                {
                    onClosed?.Invoke();
                    LoadInterstitial();
                });
            }

            ad.OnAdFullScreenContentClosed += Finish;
            ad.OnAdFullScreenContentFailed += err => Finish();
            ad.Show();
        }

        // ---------- Banner ----------

        public void ShowBanner()
        {
            if (!IsInitialized) return;
            if (_banner == null)
            {
                _banner = new BannerView(_config.BannerId, AdSize.Banner, AdPosition.Bottom);
                _banner.LoadAd(new AdRequest());
            }
            _banner.Show();
        }

        public void HideBanner()
        {
            _banner?.Hide();
        }
    }
}
#endif
