using System.Runtime.InteropServices;
using UnityEngine;

namespace DragonKebab
{
    // AdMob identifiers (AdMob app "Dragon Kebab Tycoon", one per platform, created 2026-12-12).
    // Development builds and TestFlight installs use Google's public test units, so testers never tap live
    // ads (AdMob counts that as invalid traffic); App Store / Play installs use the real rewarded units.
    public static class MonetizationConfig
    {
        public const string AndroidRewardedId = "ca-app-pub-2540161740534897/2474622966";
        public const string IosRewardedId = "ca-app-pub-2540161740534897/7588842138";

        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";
        private const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        private const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";

        public static string RewardedUnitId
        {
            get
            {
                bool iPhone = Application.platform == RuntimePlatform.IPhonePlayer;
#if DK_CLOSED_TEST
                return iPhone ? TestIosRewarded : TestAndroidRewarded;
#else
                string real = iPhone ? IosRewardedId : AndroidRewardedId;
                if (Debug.isDebugBuild || string.IsNullOrEmpty(real) || IsTestFlight) return iPhone ? TestIosRewarded : TestAndroidRewarded;
                return real;
#endif
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern bool DK_IsTestFlight();
        public static bool IsTestFlight => DK_IsTestFlight();
#else
        public static bool IsTestFlight => false;
#endif
    }
}
