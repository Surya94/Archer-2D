using System;
using GoogleMobileAds.Api;
using UnityEngine;

namespace Archer.Scripts.Manager.Ads
{
    /// <summary>
    /// Rewarded video through Google AdMob. Keeps one ad loaded at a time and loads the next
    /// as soon as the current one is shown, so a revive is normally ready before it is needed.
    /// </summary>
    public class AdMobRewardedAdProvider : IRewardedAdProvider
    {
        private const int MaxRetryExponent = 6;

        private readonly string adUnitId;
        private readonly AdMobInitializer initializer;
        private readonly Action<Action> runOnMainThread;
        private readonly Action<float> scheduleRetry;

        private RewardedAd ad;
        private bool loading;
        private int retryAttempt;

        private Action onRewarded;
        private Action onFailedOrDismissed;
        private bool earnedRewardThisShow;

        public bool IsReady => ad != null && ad.CanShowAd();

        /// <param name="scheduleRetry">Calls Load again after the given number of real-time
        /// seconds; the game is paused (timeScale 0) on the Game Over panel.</param>
        public AdMobRewardedAdProvider(string adUnitId, AdMobInitializer initializer,
            Action<Action> runOnMainThread, Action<float> scheduleRetry)
        {
            this.adUnitId = adUnitId;
            this.initializer = initializer;
            this.runOnMainThread = runOnMainThread;
            this.scheduleRetry = scheduleRetry;
        }

        public void Initialize()
        {
            initializer.WhenReady(Load);
        }

        public void Load()
        {
            if (!initializer.IsReady || loading || ad != null) return;

            loading = true;
            RewardedAd.Load(adUnitId, new AdRequest(),
                (loadedAd, error) => runOnMainThread(() => OnLoaded(loadedAd, error)));
        }

        public void Show(Action onRewarded, Action onFailedOrDismissed)
        {
            this.onRewarded = onRewarded;
            this.onFailedOrDismissed = onFailedOrDismissed;
            earnedRewardThisShow = false;

            if (!IsReady)
            {
                Resolve(false);
                Load();
                return;
            }

            ad.Show(reward => runOnMainThread(() => earnedRewardThisShow = true));
        }

        private void OnLoaded(RewardedAd loadedAd, LoadAdError error)
        {
            loading = false;

            if (error != null || loadedAd == null)
            {
                // Exponential backoff, capped so a long offline stretch doesn't push the
                // retry interval out to hours.
                retryAttempt = Mathf.Min(retryAttempt + 1, MaxRetryExponent);
                Debug.LogWarning($"[Ads] Rewarded load failed (retry in {1 << retryAttempt}s): {error}");
                scheduleRetry(1 << retryAttempt);
                return;
            }

            retryAttempt = 0;
            ad = loadedAd;
            ad.OnAdFullScreenContentClosed += () => runOnMainThread(OnAdClosed);
            ad.OnAdFullScreenContentFailed += showError => runOnMainThread(() => OnAdShowFailed(showError));
        }

        private void OnAdClosed()
        {
            DisposeAd();
            Load();
            // The reward callback can land just after the close event on some devices; give
            // it one more main-thread turn before deciding whether the player earned it.
            runOnMainThread(() => Resolve(earnedRewardThisShow));
        }

        private void OnAdShowFailed(AdError showError)
        {
            Debug.LogWarning($"[Ads] Rewarded show failed: {showError?.GetMessage()}");
            DisposeAd();
            Load();
            Resolve(false);
        }

        private void DisposeAd()
        {
            if (ad == null) return;
            ad.Destroy();
            ad = null;
        }

        private void Resolve(bool rewarded)
        {
            Action rewardedCallback = onRewarded;
            Action failedCallback = onFailedOrDismissed;
            onRewarded = null;
            onFailedOrDismissed = null;
            earnedRewardThisShow = false;

            if (rewarded)
                rewardedCallback?.Invoke();
            else
                failedCallback?.Invoke();
        }
    }
}
