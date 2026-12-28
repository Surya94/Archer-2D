using UnityEngine;

namespace Archer.Scripts.Utility
{
    /// <summary>
    /// The game's store page, and the two things the Settings screen does with it: open it so
    /// the player can rate the game, and hand a link to the system share sheet.
    ///
    /// Rating goes to the store page rather than Google's in-app review dialog on purpose: that
    /// dialog is quota-limited and may silently not appear, which Google's own guidance says
    /// makes it unsuitable behind a button.
    /// </summary>
    public static class AppLinks
    {
        private const string StorePagePrefix = "https://play.google.com/store/apps/details?id=";

        public static string StoreUrl => StorePagePrefix + Application.identifier;

        private static string ShareText =>
            "Pop balloons with a bow and arrow in " + Application.productName + "! " + StoreUrl;

        /// <summary>Opens the Play Store listing (the Play app on a phone, a browser elsewhere).</summary>
        public static void OpenStorePage()
        {
            Application.OpenURL(StoreUrl);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Opens Android's share sheet with a one-line pitch and the store link.</summary>
        public static void Share()
        {
            try
            {
                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent"))
                {
                    // Each setter returns the intent itself; dispose the extra local reference.
                    intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"))?.Dispose();
                    intent.Call<AndroidJavaObject>("setType", "text/plain")?.Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), ShareText)?.Dispose();

                    using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>(
                        "createChooser", intent, "Share " + Application.productName))
                    {
                        activity.Call("startActivity", chooser);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[AppLinks] Share sheet unavailable: " + e.Message);
            }
        }
#else
        /// <summary>No share sheet off Android: the text goes to the clipboard instead.</summary>
        public static void Share()
        {
            GUIUtility.systemCopyBuffer = ShareText;
            Debug.Log("[AppLinks] Share text copied to the clipboard: " + ShareText);
        }
#endif
    }
}
