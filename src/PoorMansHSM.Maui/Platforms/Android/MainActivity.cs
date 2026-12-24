using Android.App;
using Android.Content.PM;
using Android.OS;

namespace PoorMansHSM.Maui;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		// Also hides the app in the list of recent apps. Pages with only public or encrypted content allow it.
		Window?.AddFlags(Android.Views.WindowManagerFlags.Secure);
		base.OnCreate(savedInstanceState);
	}
}
