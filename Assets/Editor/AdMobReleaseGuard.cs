using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Archer.Editor
{
    /// <summary>
    /// Stops a release Android build that would ship without a real AdMob App ID. Google's
    /// sample App ID is fine for development builds on a phone, but a store build carrying it
    /// would serve no paid ads at all. Development builds are let through.
    /// </summary>
    public class AdMobReleaseGuard : IPreprocessBuildWithReport
    {
        private const string SettingsAssetPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string GoogleSamplePublisherPrefix = "ca-app-pub-3940256099942544";

        // Before the Google Mobile Ads manifest processor, so the message is ours.
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            if ((report.summary.options & BuildOptions.Development) != 0) return;

            string appId = ReadAndroidAppId();

            if (string.IsNullOrWhiteSpace(appId))
                throw new BuildFailedException(
                    "AdMob Android App ID is empty. Enter it in Assets > Google Mobile Ads > Settings.");

            if (appId.Trim().StartsWith(GoogleSamplePublisherPrefix))
                throw new BuildFailedException(
                    "AdMob Android App ID is still Google's sample ID. A release build needs your own " +
                    "App ID (Assets > Google Mobile Ads > Settings), or tick Development Build to test.");
        }

        private static string ReadAndroidAppId()
        {
            Object settings = AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath);
            if (settings == null) return null;

            SerializedProperty property = new SerializedObject(settings).FindProperty("adMobAndroidAppId");
            return property != null ? property.stringValue : null;
        }
    }
}
