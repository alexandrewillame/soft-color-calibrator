using Android.Content;
using Google.Android.Gms.Ads;
using Google.Android.Gms.Ads.Initialization;
using Android.Views;
using Android.Widget;
using Xamarin.Google.UserMesssagingPlatform;

namespace SoftCal.Phone;

/// <summary>
/// The ad at the bottom of the screen (Google AdMob), which pays for the app. In countries where the law asks for it,
/// Google's consent form comes first and no ad is asked for without an answer; the choice can be changed later
/// (<see cref="ChoicesNeeded"/>). Whatever fails here, the app works on without an ad.
/// </summary>
internal sealed class AdBanner : Java.Lang.Object, IOnInitializationCompleteListener, IConsentInformationOnConsentInfoUpdateSuccessListener,
    IConsentInformationOnConsentInfoUpdateFailureListener, IConsentFormOnConsentFormDismissedListener
{
    /// <summary>The banner's id in AdMob; Google's own test banner outside release builds (tapping real ads while
    /// testing is forbidden). The app's id is in the project file.</summary>
#if TEST_ADS
    private const string UnitId = "ca-app-pub-3940256099942544/9214589741";
#else
    private const string UnitId = "ca-app-pub-4668070386151961/8806825505";
#endif

    private readonly Activity _activity;
    private readonly FrameLayout _slot;
    private readonly IConsentInformation _consent;
    private AdView? _ad;
    private bool _started;
    private bool _gone;

    public AdBanner(Activity activity, FrameLayout slot)
    {
        _activity = activity;
        _slot = slot;
        _slot.Visibility = ViewStates.Gone;
        _consent = UserMessagingPlatform.GetConsentInformation(activity)!;
    }

    /// <summary>Raised when <see cref="ChoicesNeeded"/> may have changed.</summary>
    public event EventHandler? ConsentChanged;

    /// <summary>The law where the phone is asks for a way to change the ad choices later.</summary>
    public bool ChoicesNeeded => _consent.PrivacyOptionsRequirementStatus == ConsentInformationPrivacyOptionsRequirementStatus.Required;

    /// <summary>Asks Google whether consent is needed here (at every start), and for it when it is. An answer given
    /// before lets the ad come at once.</summary>
    public void Start()
    {
        _consent.RequestConsentInfoUpdate(_activity, new ConsentRequestParameters.Builder().Build(), this, this);
        ShowIfAllowed();
    }

    /// <summary>Shows Google's form again, to change the answer.</summary>
    public void ShowChoices() => UserMessagingPlatform.ShowPrivacyOptionsForm(_activity, this);

    public void Pause() => _ad?.Pause();

    public void Resume() => _ad?.Resume();

    public void Close()
    {
        _gone = true;
        _slot.RemoveAllViews();
        _ad?.Destroy();
        _ad = null;
    }

    public void OnConsentInfoUpdateSuccess()
    {
        if (!_gone)
        {
            UserMessagingPlatform.LoadAndShowConsentFormIfRequired(_activity, this);
        }
    }

    /// <summary>No network, or no form published in AdMob: an answer given before still counts.</summary>
    public void OnConsentInfoUpdateFailure(FormError? error) => AfterConsent(error);

    public void OnConsentFormDismissed(FormError? error) => AfterConsent(error);

    public void OnInitializationComplete(IInitializationStatus status) => _activity.RunOnUiThread(Load);

    private void AfterConsent(FormError? error)
    {
        if (error is not null)
        {
            Android.Util.Log.Info("SoftCal", "Ad consent: " + error.Message);
        }

        ConsentChanged?.Invoke(this, EventArgs.Empty);
        ShowIfAllowed();
    }

    /// <summary>Starts Google's ads once, when allowed (its start-up is slow: not on the screen's thread).</summary>
    private void ShowIfAllowed()
    {
        if (_started || _gone || !_consent.CanRequestAds())
        {
            return;
        }

        _started = true;
        var context = _activity.ApplicationContext!;
        _ = Task.Run(() => MobileAds.Initialize(context, this));
    }

    private void Load()
    {
        if (_gone || _ad is not null)
        {
            return;
        }

        // As wide as the screen; Google picks the height that suits it.
        var metrics = _activity.Resources!.DisplayMetrics!;
        var ad = _ad = new AdView(_activity) { AdUnitId = UnitId };
        ad.AdSize = AdSize.GetLargeAnchoredAdaptiveBannerAdSize(_activity, (int)(metrics.WidthPixels / metrics.Density));
        _slot.AddView(ad, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent, GravityFlags.Center));
        _slot.Visibility = ViewStates.Visible;
        ad.LoadAd(new AdRequest.Builder().Build());
    }
}
