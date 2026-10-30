using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using AndroidX.Core.View;

namespace Vereine.App;

[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    WindowSoftInputMode = SoftInput.AdjustResize,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density
)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ViewCompat.SetOnApplyWindowInsetsListener(FindViewById(Android.Resource.Id.Content)!, new KeyboardInsets());
    }

    /// <summary>
    /// Die Tastatur verkleinert die Seite, damit die Hauptaktion unten sichtbar bleibt. MAUI gibt den Einzug an eine
    /// BlazorWebView nicht weiter (Stand 11.0 RC); den Einzug der Navigationsleiste setzt die Seite selbst.
    /// </summary>
    private sealed class KeyboardInsets : Java.Lang.Object, IOnApplyWindowInsetsListener
    {
        public WindowInsetsCompat? OnApplyWindowInsets(Android.Views.View? view, WindowInsetsCompat? insets)
        {
            if (insets?.GetInsets(WindowInsetsCompat.Type.Ime()) is { } keyboard && insets.GetInsets(WindowInsetsCompat.Type.SystemBars()) is { } bars)
            {
                view?.SetPadding(0, 0, 0, Math.Max(0, keyboard.Bottom - bars.Bottom));
            }

            return insets;
        }
    }
}
