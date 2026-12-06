using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace Archer.Scripts.Manager.Ads
{
    /// <summary>
    /// Gathers ad consent through Google's User Messaging Platform, then starts the Google
    /// Mobile Ads SDK exactly once. Ad formats call WhenReady instead of initialising the SDK
    /// themselves. The consent form itself (EEA/UK/Switzerland) is designed in the AdMob
    /// dashboard under Privacy &amp; messaging; outside those regions nothing is shown.
    /// </summary>
    public class AdMobInitializer
    {
        private readonly AdsConfig config;
        private readonly Action<Action> runOnMainThread;

        private bool started;
        private bool sdkStarting;
        private bool ready;
        private Action pending;

        /// <param name="config">May be null; then no test devices or consent debugging.</param>
        /// <param name="runOnMainThread">SDK callbacks can arrive on a background thread, so
        /// every one is handed back to Unity's main thread through this.</param>
        public AdMobInitializer(AdsConfig config, Action<Action> runOnMainThread)
        {
            this.config = config;
            this.runOnMainThread = runOnMainThread;
        }

        public bool IsReady => ready;

        /// <summary>
        /// True where the law requires a way to change consent later (the EEA, UK and
        /// Switzerland). Settings shows its "Ad privacy choices" button only then.
        /// </summary>
        public bool PrivacyOptionsRequired =>
            started && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        /// <summary>Run the callback once the SDK is ready - immediately if it already is.</summary>
        public void WhenReady(Action callback)
        {
            if (ready)
            {
                callback?.Invoke();
                return;
            }

            pending += callback;
            Start();
        }

        /// <summary>Let the player change their consent. The form reports back when closed.</summary>
        public void ShowPrivacyOptions(Action onClosed)
        {
            ConsentForm.ShowPrivacyOptionsForm(error => runOnMainThread(() =>
            {
                if (error != null)
                    Debug.LogWarning($"[Ads] Privacy options form failed: {error.Message}");

                TryStartSdk();
                onClosed?.Invoke();
            }));
        }

        private void Start()
        {
            if (started) return;
            started = true;

            MobileAds.RaiseAdEventsOnUnityMainThread = true;

            ConsentRequestParameters request = new ConsentRequestParameters();
            if (Debug.isDebugBuild && config != null && config.ForceEeaConsentInDevBuilds)
            {
                request.ConsentDebugSettings = new ConsentDebugSettings
                {
                    DebugGeography = DebugGeography.EEA,
                    TestDeviceHashedIds = new List<string>(config.TestDeviceIds)
                };
            }

            ConsentInformation.Update(request, error => runOnMainThread(() => OnConsentInfoUpdated(error)));

            // Consent given in an earlier session still holds: start the SDK now rather than
            // waiting on the consent round-trip, so the first revive ad has time to load.
            if (ConsentInformation.CanRequestAds())
                StartSdk();
        }

        private void OnConsentInfoUpdated(FormError error)
        {
            if (error != null)
            {
                // Offline or misconfigured: fall back to whatever consent is already stored.
                Debug.LogWarning($"[Ads] Consent info update failed: {error.Message}");
                TryStartSdk();
                return;
            }

            ConsentForm.LoadAndShowConsentFormIfRequired(formError => runOnMainThread(() =>
            {
                if (formError != null)
                    Debug.LogWarning($"[Ads] Consent form failed: {formError.Message}");

                TryStartSdk();
            }));
        }

        private void TryStartSdk()
        {
            if (ConsentInformation.CanRequestAds())
                StartSdk();
            else
                Debug.LogWarning("[Ads] Consent has not been gathered - no ads will be requested.");
        }

        private void StartSdk()
        {
            if (sdkStarting) return;
            sdkStarting = true;

            if (config != null && config.TestDeviceIds.Count > 0)
            {
                MobileAds.SetRequestConfiguration(new RequestConfiguration
                {
                    TestDeviceIds = new List<string>(config.TestDeviceIds)
                });
            }

            MobileAds.Initialize(status => runOnMainThread(OnSdkInitialized));
        }

        private void OnSdkInitialized()
        {
            ready = true;
            Action callbacks = pending;
            pending = null;
            callbacks?.Invoke();
        }
    }
}
