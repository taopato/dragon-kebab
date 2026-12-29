using UnityEngine;

namespace DragonKebab
{
    // Share sheet and store rating page. Both stores ask that a "rate" button opens the store page instead of
    // the system review pop-up: https://developer.android.com/guide/playcore/in-app-review and
    // https://developer.apple.com/documentation/storekit/requesting-app-store-reviews
    public static class StoreLinks
    {
        public const string PlayInstaller = "com.android.vending";
        // Numeric App Store ID ("Apple ID" on the App Information page). The rate button stays hidden on iPhone without it.
        public const string AppleId = "";

        // The game's public page. It works before the store pages open, so shared links are never empty.
        public static string PageUrl(bool english)
            => english ? "https://takosware.com/en/?lang=en#dragon-kebab" : "https://takosware.com/?lang=tr#ejderha-kebapcisi";

        public static string ShareText => Loc.T("share.text") + "\n" + PageUrl(Loc.English);

        // A copy installed by the store itself always has a store page to open (closed testers included).
        // Side-loaded, TestFlight and editor copies do not, so they get no button.
        public static bool CanRate => CanRateOn(Application.platform, Application.installerName, MonetizationConfig.IsTestFlight, AppleId);

        public static bool CanRateOn(RuntimePlatform platform, string installer, bool testFlight, string appleId)
        {
            if (platform == RuntimePlatform.Android) return installer == PlayInstaller;
            if (platform == RuntimePlatform.IPhonePlayer) return !testFlight && !string.IsNullOrEmpty(appleId);
            return false;
        }

        // Opens the system share sheet. Returns false when the text was copied to the clipboard instead.
        public static bool Share()
        {
            string text = ShareText;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var intentClass = new AndroidJavaClass("android.content.Intent");
                using var send = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                send.Call<AndroidJavaObject>("setType", "text/plain")?.Dispose();
                send.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text)?.Dispose();
                using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", send, Loc.T("menu.share"));
                Start(chooser);
                return true;
            }
            catch (AndroidJavaException error) { Debug.LogWarning("[Share] " + error.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            DK_ShareText(text);
            return true;
#endif
#pragma warning disable CS0162
            GUIUtility.systemCopyBuffer = text;
            return false;
#pragma warning restore CS0162
        }

        public static bool Rate()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var uriClass = new AndroidJavaClass("android.net.Uri");
                using var uri = uriClass.CallStatic<AndroidJavaObject>("parse",
                    "https://play.google.com/store/apps/details?id=" + Application.identifier);
                using var view = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW", uri);
                // Only the Play app knows a tester's page; a browser would show "not found" until the public release.
                view.Call<AndroidJavaObject>("setPackage", PlayInstaller)?.Dispose();
                Start(view);
                return true;
            }
            catch (AndroidJavaException error) { Debug.LogWarning("[Rate] " + error.Message); return false; }
#elif UNITY_IOS && !UNITY_EDITOR
            Application.OpenURL("https://apps.apple.com/app/id" + AppleId + "?action=write-review");
            return true;
#else
            return false;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void Start(AndroidJavaObject intent)
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("startActivity", intent);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void DK_ShareText(string text);
#endif
    }
}
