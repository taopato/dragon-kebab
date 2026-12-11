using UnityEngine;

namespace DragonKebab
{
    // AdMob identifiers. Empty real IDs (or development builds) fall back to Google's public test ad units,
    // so TestFlight builds show test ads until the Ejderha Kebapçısı AdMob app and rewarded unit exist.
    public static class MonetizationConfig
    {
        public const string AndroidRewardedId = "";
        public const string IosRewardedId = "";

        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";
        private const string TestAndroidRewarded = "ca-app-pub-3940256099942544/5224354917";
        private const string TestIosRewarded = "ca-app-pub-3940256099942544/1712485313";

        public static string RewardedUnitId
        {
            get
            {
                bool iPhone = Application.platform == RuntimePlatform.IPhonePlayer;
                string real = iPhone ? IosRewardedId : AndroidRewardedId;
                if (Debug.isDebugBuild || string.IsNullOrEmpty(real)) return iPhone ? TestIosRewarded : TestAndroidRewarded;
                return real;
            }
        }
    }
}
