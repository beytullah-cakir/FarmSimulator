using System;
using CrazyGames;
using UnityEngine;

public class RewardedAdsManager : MonoBehaviour
{
    public static RewardedAdsManager Instance;
    public bool IsReady => initialized && !adsDisabled && CrazySDK.IsInitialized;
    public bool IsBusy { get; private set; }
    public bool AdsDisabled => adsDisabled;
    private bool initialized, initializing, adsDisabled, requesting;
    private float previousTimeScale, previousVolume;
    private bool previousRunInBackground;
    private Action rewardCallback, closeCallback;
    private RewardedAdDialog dialog;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        dialog = gameObject.AddComponent<RewardedAdDialog>();
    }
    private void Start() => Initialize();
    public void Initialize()
    {
        if (initialized || initializing || !CrazySDK.IsAvailable) return;
        initializing = true;
        try
        {
            CrazySDK.Init(() =>
            {
                if (this == null) return;
                initializing = false;
                initialized = true;
                Debug.Log("[Ads] CrazyGames SDK initialized.");
            });
        }
        catch (Exception error)
        {
            initializing = false;
            Debug.LogWarning("[Ads] CrazyGames initialization failed: " + error.Message);
        }
    }
    // Compatibility for existing callers. CrazyGames loads ads on request.
    public void LoadRewarded() => Initialize();
    public void ShowRewarded(Action onRewarded = null, Action onClosed = null)
        => OfferRewarded("Bonus ödül", onRewarded, onClosed);

    public void OfferRewarded(string rewardDescription, Action onRewarded, Action onClosed)
    {
        if (IsBusy || !IsReady) { onClosed?.Invoke(); return; }
        IsBusy = true;
        rewardCallback = onRewarded;
        closeCallback = onClosed;
        previousTimeScale = Time.timeScale;
        previousVolume = AudioListener.volume;
        previousRunInBackground = Application.runInBackground;
        Time.timeScale = 0f;
        dialog.ShowOffer(rewardDescription, RequestAd, () => Complete(false));
    }
    private void RequestAd()
    {
        if (!IsBusy || requesting) return;
        if (!IsReady) { Complete(false); return; }
        requesting = true;
        dialog.ShowPending();
        try
        {
            CrazySDK.Ad.RequestAd(CrazyAdType.Rewarded,
                () => { if (this != null && IsBusy) AudioListener.volume = 0f; },
                error =>
                {
                    if (this == null || !IsBusy) return;
                    adsDisabled = error != null && error.code == "adsDisabledBasicLaunch";
                    Debug.LogWarning("[Ads] Rewarded ad unavailable: " + error);
                    requesting = false;
                    dialog.ShowMessage(adsDisabled
                        ? "Reklamlar şu anda kullanılamıyor. Oynamaya devam edebilirsin."
                        : "Reklam gösterilemedi. Ödül verilmedi; daha sonra tekrar deneyebilirsin.",
                        () => Complete(false));
                },
                () => { if (this != null) Complete(true); });
        }
        catch (Exception error)
        {
            Debug.LogWarning("[Ads] Rewarded ad request failed: " + error.Message);
            Complete(false);
        }
    }
    private void Complete(bool rewarded)
    {
        if (!IsBusy) return;
        var reward = rewardCallback;
        var closed = closeCallback;
        rewardCallback = null;
        closeCallback = null;
        IsBusy = false;
        requesting = false;
        dialog.Hide();
        RestoreGame();
        try { if (rewarded) reward?.Invoke(); }
        finally { closed?.Invoke(); }
    }
    private void RestoreGame()
    {
        Time.timeScale = previousTimeScale;
        AudioListener.volume = previousVolume;
        Application.runInBackground = previousRunInBackground;
    }
    private void OnDestroy()
    {
        if (Instance != this) return;
        if (IsBusy) RestoreGame();
        rewardCallback = null;
        closeCallback = null;
        Instance = null;
    }
}
