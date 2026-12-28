using System.Collections.Generic;
using UnityEngine;

namespace Archer.Scripts.Manager.Ads
{
    /// <summary>
    /// Runtime ad settings, kept in a Resources asset so the ids are editable in the Inspector
    /// and never hardcoded in a script. Loaded the same way SoundManger loads its sound data.
    /// The AdMob App ID is not here: the Google Mobile Ads plugin writes it into the Android
    /// manifest at build time from Assets > Google Mobile Ads > Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "AdsConfig", menuName = "Archer/Ads Config")]
    public class AdsConfig : ScriptableObject
    {
        public const string ResourcesPath = "Scriptables/Ads/AdsConfig";

        [Tooltip("Rewarded ad unit id from AdMob (ca-app-pub-...).  While this is blank, " +
                 "Editor and development builds use Google's test ad unit and release builds " +
                 "show no revive offer.")]
        [SerializeField] private string rewardedAdUnitId = string.Empty;

        [Tooltip("Hashed device ids of your own phones (logcat prints the id on first ad " +
                 "request). Ads on these devices are always test ads, so clicking them is safe, " +
                 "and the EEA consent test below applies to them.")]
        [SerializeField] private List<string> testDeviceIds = new List<string>();

        [Tooltip("Development builds only: make the test devices above behave as if they were " +
                 "in the EEA, so the consent form can be checked from anywhere.")]
        [SerializeField] private bool forceEeaConsentInDevBuilds;

        public string RewardedAdUnitId => rewardedAdUnitId;
        public IReadOnlyList<string> TestDeviceIds => testDeviceIds;
        public bool ForceEeaConsentInDevBuilds => forceEeaConsentInDevBuilds;

        public static AdsConfig Load()
        {
            return Resources.Load<AdsConfig>(ResourcesPath);
        }
    }
}
