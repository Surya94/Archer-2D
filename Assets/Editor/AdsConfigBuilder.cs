using System.IO;
using UnityEditor;
using UnityEngine;
using Archer.Scripts.Manager.Ads;

namespace Archer.Editor
{
    /// <summary>
    /// Creates the AdsConfig asset in the exact Resources path AdsManager loads from.
    /// The ids start blank: while the rewarded ad unit id is empty, Editor and development
    /// builds use Google's test ad unit, so the revive flow is testable before the AdMob unit
    /// exists, and release builds hide the revive offer.
    /// </summary>
    public static class AdsConfigBuilder
    {
        private const string Dir = "Assets/Resources/Scriptables/Ads";
        private const string Path = Dir + "/AdsConfig.asset";

        [MenuItem("Archer/Ads/Create AdsConfig Asset")]
        public static void CreateAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<AdsConfig>(Path) != null)
            {
                Debug.Log("[AdsConfigBuilder] AdsConfig already exists at " + Path);
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<AdsConfig>(Path);
                return;
            }

            if (!Directory.Exists(Dir))
            {
                Directory.CreateDirectory(Dir);
                AssetDatabase.Refresh();
            }

            AdsConfig config = ScriptableObject.CreateInstance<AdsConfig>();
            AssetDatabase.CreateAsset(config, Path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = config;
            Debug.Log("[AdsConfigBuilder] Created " + Path + " (ids blank - Google test ads in dev builds).");
        }
    }
}
