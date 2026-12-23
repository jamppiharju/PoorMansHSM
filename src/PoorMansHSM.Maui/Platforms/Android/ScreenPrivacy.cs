using Android.Content;
using Android.OS;
using Android.Views;

namespace PoorMansHSM.Maui.Platforms.Android;

public static class ScreenPrivacy
{
	// ClipDescription.EXTRA_IS_SENSITIVE, which is only defined from Android 13 but is safe to set earlier
	private const string SensitiveClipExtra = "android.content.extra.IS_SENSITIVE";

	/// <summary>
	/// Also hides the app's content in the list of recent apps
	/// </summary>
	public static void SetScreenshotsBlocked(bool blocked)
	{
		var window = Platform.CurrentActivity?.Window;
		if (blocked)
			window?.AddFlags(WindowManagerFlags.Secure);
		else
			window?.ClearFlags(WindowManagerFlags.Secure);
	}

	/// <summary>
	/// Copies text without Android showing it in the clipboard preview
	/// </summary>
	public static void CopySensitiveText(string text)
	{
		var clip = ClipData.NewPlainText("Message", text)!;
		if (OperatingSystem.IsAndroidVersionAtLeast(24))
		{
			var extras = new PersistableBundle();
			extras.PutBoolean(SensitiveClipExtra, true);
			clip.Description!.Extras = extras;
		}

		var clipboard = (ClipboardManager)Platform.AppContext.GetSystemService(Context.ClipboardService)!;
		clipboard.PrimaryClip = clip;
	}
}
