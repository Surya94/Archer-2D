using System;
using System.Collections;
using System.Collections.Concurrent;
using UnityEngine;

namespace Archer.Scripts.Manager.Ads
{
    /// <summary>
    /// Single entry point for ads. Owns consent and SDK start-up (AdMobInitializer), picks the
    /// rewarded provider once, lazily, and hides which one it landed on from every caller.
    /// </summary>
    public class AdsManager : Singleton<AdsManager>
    {
        /// <summary>Google's public sample unit: always fills with a test ad and never pays.</summary>
        private const string GoogleTestRewardedUnitId = "ca-app-pub-3940256099942544/5224354917";

        private readonly ConcurrentQueue<Action> mainThreadQueue = new ConcurrentQueue<Action>();

        private AdMobInitializer initializer;
        private IRewardedAdProvider provider;
        private Coroutine retryRoutine;

        private AdMobInitializer Initializer =>
            initializer ?? (initializer = new AdMobInitializer(AdsConfig.Load(), RunOnMainThread));

        /// <summary>
        /// Provider is created on first touch rather than in Awake/Start, so callers get a
        /// working manager no matter how the singleton came into being (scene object, lazy
        /// auto-creation, or the eager warm-up in SplashScreenLoader).
        /// </summary>
        private IRewardedAdProvider Provider
        {
            get
            {
                if (provider == null)
                {
                    provider = CreateProvider();
                    provider.Initialize();
                    provider.Load();
                }

                return provider;
            }
        }

        public bool IsRewardedReady => Provider.IsReady;

        /// <summary>True where players must be able to change their ad consent (EEA, UK, CH).</summary>
        public bool PrivacyOptionsRequired => Initializer.PrivacyOptionsRequired;

        /// <summary>
        /// Gather consent, start the SDK and the first rewarded load at boot. Left lazy,
        /// nothing touched the provider until the first Game Over, so the first revive offer
        /// almost never had an ad.
        /// </summary>
        public void Preload()
        {
            _ = Provider;
        }

        /// <summary>
        /// Show a rewarded ad. Exactly one of the callbacks runs. Callers must tolerate the
        /// callback arriving on a later frame, and while Time.timeScale is 0.
        /// </summary>
        public void ShowRewarded(Action onRewarded, Action onFailedOrDismissed = null)
        {
            // Android does not reliably pause the game under the ad's own activity, so the
            // music would otherwise play over the ad. Silenced rather than paused, so a click
            // sound cut off here does not finish playing when the ad closes.
            float volumeBeforeAd = AudioListener.volume;
            AudioListener.volume = 0f;

            Provider.Show(
                () =>
                {
                    AudioListener.volume = volumeBeforeAd;
                    onRewarded?.Invoke();
                },
                () =>
                {
                    AudioListener.volume = volumeBeforeAd;
                    onFailedOrDismissed?.Invoke();
                });
        }

        /// <summary>Open Google's consent form so the player can change their choice.</summary>
        public void ShowPrivacyOptions(Action onClosed = null)
        {
            Initializer.ShowPrivacyOptions(onClosed);
        }

        private IRewardedAdProvider CreateProvider()
        {
            // Development builds always use Google's test unit: it fills every time, even while
            // the AdMob app is still unreviewed, and clicking our own live ads in testing risks
            // the AdMob account for invalid traffic.
            if (Debug.isDebugBuild)
            {
                Debug.Log("[Ads] Development build - using Google's test rewarded ad unit.");
                return new AdMobRewardedAdProvider(GoogleTestRewardedUnitId, Initializer, RunOnMainThread, RetryLoadAfter);
            }

            AdsConfig config = AdsConfig.Load();
            string unitId = config != null ? config.RewardedAdUnitId : null;

            // A release build must never ship test ads or hand out free revives: without a
            // real unit it gets a provider that is never ready, so the offer stays hidden.
            if (string.IsNullOrWhiteSpace(unitId))
                return new UnavailableRewardedAdProvider(config == null
                    ? $"No AdsConfig found at Resources/{AdsConfig.ResourcesPath}."
                    : "AdsConfig has no rewarded ad unit id.");

            return new AdMobRewardedAdProvider(unitId.Trim(), Initializer, RunOnMainThread, RetryLoadAfter);
        }

        /// <summary>Queue work for Unity's main thread; ad SDK callbacks may arrive off it.</summary>
        private void RunOnMainThread(Action action)
        {
            if (action != null)
                mainThreadQueue.Enqueue(action);
        }

        private void Update()
        {
            // Update keeps running at timeScale 0, so callbacks still land on the paused
            // Game Over panel.
            while (mainThreadQueue.TryDequeue(out Action action))
                action();
        }

        /// <summary>Re-request an ad after a backoff delay. Used by the provider's retry path.</summary>
        private void RetryLoadAfter(float seconds)
        {
            if (retryRoutine != null)
                StopCoroutine(retryRoutine);

            retryRoutine = StartCoroutine(RetryLoadRoutine(seconds));
        }

        private IEnumerator RetryLoadRoutine(float seconds)
        {
            // Unscaled: retries must keep ticking while the game is paused on the Game Over panel.
            yield return new WaitForSecondsRealtime(seconds);
            retryRoutine = null;
            Provider.Load();
        }
    }
}
