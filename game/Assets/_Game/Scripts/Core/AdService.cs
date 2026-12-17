using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if DK_ADMOB
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace DragonKebab
{
    // Rewarded ads. AdMob with the Google consent form when the package is installed (DK_ADMOB);
    // otherwise a simulated backend in the editor, development and desktop builds, and no ads in release phone builds.
    public sealed class AdService : MonoBehaviour
    {
        public static AdService Instance { get; private set; }
        public float LastRewardedAt { get; private set; } = -9999f;

        private readonly Queue<Action> mainThread = new Queue<Action>();
        private bool simulated;
        private bool instant;
        private bool showing;

        public static bool RewardedReady { get { return Instance != null && !Instance.showing && Instance.HasRewarded(); } }
        public static bool PrivacyOptionsRequired { get { return Instance != null && Instance.NeedsPrivacyOptions(); } }

        // instantForTests: simulated ads that pay out in the same frame.
        public static AdService Create(bool instantForTests)
        {
            if (Instance != null) return Instance;
            GameObject host = new GameObject("Ad service");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<AdService>();
            Instance.instant = instantForTests;
#if DK_ADMOB
            // AdMob runs on phones and in the editor only; desktop test players use the simulation.
            Instance.simulated = instantForTests || !(Application.isMobilePlatform || Application.isEditor);
#else
            Instance.simulated = instantForTests || Application.isEditor || Debug.isDebugBuild || !Application.isMobilePlatform;
#endif
            if (Instance.simulated) return Instance;
            Instance.StartCoroutine(Instance.AskTrackingThenStart());
            return Instance;
        }

        private IEnumerator AskTrackingThenStart()
        {
            yield return null;
            try { StartAds(); }
            catch (Exception error) { Debug.LogWarning("[Ads] Start failed: " + error.Message); }
        }

        public static void ShowRewarded(Action<bool> done)
        {
            if (!RewardedReady) { done(false); return; }
            Instance.LastRewardedAt = Time.realtimeSinceStartup;
            Instance.showing = true;
            Action<bool> finish = ok => { Instance.showing = false; done(ok); };
            if (Instance.simulated) { Instance.Simulate(finish); return; }
            Instance.ShowRewardedAd(finish);
        }

        public static void ShowPrivacyOptions(Action done)
        {
            if (Instance == null || !Instance.NeedsPrivacyOptions()) { done(); return; }
            Instance.OpenPrivacyOptions(done);
        }

        private void Post(Action action)
        {
            lock (mainThread) mainThread.Enqueue(action);
        }

        private void Update()
        {
            while (true)
            {
                Action next;
                lock (mainThread)
                {
                    if (mainThread.Count == 0) break;
                    next = mainThread.Dequeue();
                }
                next();
            }
            KeepAdsLoaded();
        }

        private void Simulate(Action<bool> finish)
        {
            Debug.Log("[Ads] Simulated rewarded ad");
            if (instant) finish(true);
            else StartCoroutine(SimulatedWait(finish));
        }

        private static IEnumerator SimulatedWait(Action<bool> finish)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            finish(true);
        }

#if DK_ADMOB
        private RewardedAd rewarded;
        private bool sdkStarted;
        private bool loadingRewarded;
        private bool privacyOptionsOpen;
        private int consentRevision;
        private float retryRewardedAt, expiryCheckAt;

        private bool HasRewarded() { return simulated || (!privacyOptionsOpen && ConsentInformation.CanRequestAds() && rewarded != null && rewarded.CanShowAd()); }

        private bool NeedsPrivacyOptions()
        {
            return !simulated && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        }

        private void StartAds()
        {
            // Still the documented switch in this plugin version; kept until callbacks move to MobileAdsEventExecutor.
#pragma warning disable CS0618
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
#pragma warning restore CS0618
            // Consent first (EEA/UK and US states); ads start once the form says ads may be requested.
            ConsentInformation.Update(new ConsentRequestParameters(), updateError => Post(() =>
            {
                if (updateError != null) Debug.LogWarning("[Ads] Consent update failed: " + updateError.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => Post(() =>
                {
                    if (formError != null) Debug.LogWarning("[Ads] Consent form failed: " + formError.Message);
                    StartSdkIfAllowed();
                }));
            }));
            StartSdkIfAllowed();
        }

        private void StartSdkIfAllowed()
        {
            if (sdkStarted || !ConsentInformation.CanRequestAds()) return;
            sdkStarted = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = MaxAdContentRating.G });
            MobileAds.Initialize(status => Post(() => retryRewardedAt = 0f));
        }

        private void KeepAdsLoaded()
        {
            if (!sdkStarted || showing || privacyOptionsOpen || !ConsentInformation.CanRequestAds()) return;
            // A loaded rewarded ad expires after about an hour; drop it so a fresh one is requested.
            if (rewarded != null && Time.realtimeSinceStartup >= expiryCheckAt)
            {
                expiryCheckAt = Time.realtimeSinceStartup + 5f;
                if (rewarded.CanShowAd()) return;
                rewarded.Destroy();
                rewarded = null;
            }
            if (rewarded == null && !loadingRewarded && Time.realtimeSinceStartup >= retryRewardedAt) LoadRewarded();
        }

        private void LoadRewarded()
        {
            loadingRewarded = true;
            int revision = consentRevision;
            RewardedAd.Load(MonetizationConfig.RewardedUnitId, new AdRequest(), (ad, error) => Post(() =>
            {
                loadingRewarded = false;
                if (revision != consentRevision || !ConsentInformation.CanRequestAds()) { ad?.Destroy(); return; }
                if (error != null || ad == null) { retryRewardedAt = Time.realtimeSinceStartup + 30f; return; }
                rewarded = ad;
            }));
        }

        private void ShowRewardedAd(Action<bool> finish)
        {
            RewardedAd ad = rewarded;
            rewarded = null;
            bool finished = false;
            Action<bool> once = ok => { if (finished) return; finished = true; finish(ok); };
            ad.OnAdFullScreenContentClosed += () => Post(() => { ad.Destroy(); StartCoroutine(FinishAfterClose(once)); });
            ad.OnAdFullScreenContentFailed += error => Post(() => { ad.Destroy(); once(false); });
            // The reward is paid as soon as AdMob reports it; closing without it pays nothing.
            ad.Show(reward => Post(() => once(true)));
        }

        // The reward callback can arrive just after the close event; give it a moment before reporting no reward.
        private static IEnumerator FinishAfterClose(Action<bool> once)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            once(false);
        }

        private void OpenPrivacyOptions(Action done)
        {
            if (privacyOptionsOpen) return;
            privacyOptionsOpen = true;
            consentRevision++;
            rewarded?.Destroy();
            rewarded = null;
            ConsentForm.ShowPrivacyOptionsForm(error => Post(() =>
            {
                privacyOptionsOpen = false;
                if (error != null) Debug.LogWarning("[Ads] Privacy options failed: " + error.Message);
                StartSdkIfAllowed();
                retryRewardedAt = 0f;
                done();
            }));
        }
#else
        private bool HasRewarded() { return simulated; }
        private bool NeedsPrivacyOptions() { return false; }
        private void StartAds() { }
        private void KeepAdsLoaded() { }
        private void ShowRewardedAd(Action<bool> finish) { finish(false); }
        private void OpenPrivacyOptions(Action done) { done(); }
#endif
    }
}
