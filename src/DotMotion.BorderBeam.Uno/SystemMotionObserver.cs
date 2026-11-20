#if IOS
using Foundation;
using UIKit;
#elif ANDROID
using Android.Database;
using Android.OS;
using Android.Provider;
#endif

namespace DotMotion.Effects;

internal static class SystemMotionObserver
{
    internal static IDisposable? Start(Action preferenceChanged, Action resumed)
    {
#if IOS
        return new IosObserver(preferenceChanged, resumed);
#elif ANDROID
        var resolver = Android.App.Application.Context.ContentResolver;
        var uri = Settings.Global.GetUriFor(Settings.Global.AnimatorDurationScale);
        return resolver is null || uri is null ? null : new AndroidObserver(resolver, uri, preferenceChanged);
#endif
    }

#if IOS
    sealed class IosObserver(Action preferenceChanged, Action resumed) : IDisposable
    {
        readonly NSObject _preference = UIApplication.Notifications.ObserveReduceMotionStatusDidChange(
            (_, _) => preferenceChanged());
        readonly NSObject _activated = UIApplication.Notifications.ObserveDidBecomeActive((_, _) => resumed());

        public void Dispose()
        {
            NSNotificationCenter.DefaultCenter.RemoveObserver(_preference);
            NSNotificationCenter.DefaultCenter.RemoveObserver(_activated);
            _preference.Dispose();
            _activated.Dispose();
        }
    }
#elif ANDROID
    sealed class AndroidObserver : ContentObserver
    {
        readonly Android.Content.ContentResolver _resolver;
        readonly Action _preferenceChanged;

        internal AndroidObserver(Android.Content.ContentResolver resolver, Android.Net.Uri uri, Action preferenceChanged)
            : base(new Handler(Looper.MainLooper!))
        {
            _resolver = resolver;
            _preferenceChanged = preferenceChanged;
            resolver.RegisterContentObserver(uri, false, this);
        }

        public override void OnChange(bool selfChange) => _preferenceChanged();

        protected override void Dispose(bool disposing)
        {
            if (disposing) _resolver.UnregisterContentObserver(this);
            base.Dispose(disposing);
        }
    }
#endif
}
