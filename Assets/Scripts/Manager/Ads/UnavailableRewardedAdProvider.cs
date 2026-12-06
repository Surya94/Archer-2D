using System;
using UnityEngine;

namespace Archer.Scripts.Manager.Ads
{
    /// <summary>
    /// Used in release builds when the real ad network is not configured. It is never ready,
    /// so the Game Over panel hides the revive offer instead of serving test ads or granting
    /// the revive for free.
    /// </summary>
    public class UnavailableRewardedAdProvider : IRewardedAdProvider
    {
        private readonly string reason;

        public bool IsReady => false;

        public UnavailableRewardedAdProvider(string reason)
        {
            this.reason = reason;
        }

        public void Initialize()
        {
            Debug.LogError($"[Ads] Rewarded ads unavailable in this release build: {reason}");
        }

        public void Load()
        {
        }

        public void Show(Action onRewarded, Action onFailedOrDismissed)
        {
            onFailedOrDismissed?.Invoke();
        }
    }
}
