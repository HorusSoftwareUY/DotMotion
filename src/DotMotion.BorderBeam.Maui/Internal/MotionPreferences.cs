namespace DotMotion;

/// <summary>Reads the OS accessibility setting that asks apps to reduce motion.</summary>
internal static class MotionPreferences
{
    public static bool IsReduceMotionEnabled()
    {
        try
        {
#if IOS || MACCATALYST
            return UIKit.UIAccessibility.IsReduceMotionEnabled;
#elif ANDROID
            var resolver = Android.App.Application.Context.ContentResolver;
            float scale = Android.Provider.Settings.Global.GetFloat(
                resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f);
            return scale == 0f;
#else
            return false;
#endif
        }
        catch
        {
            // Never let an accessibility lookup crash the UI.
            return false;
        }
    }
}
