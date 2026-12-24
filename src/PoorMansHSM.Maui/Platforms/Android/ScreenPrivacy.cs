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

	private static bool _hasCopied;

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
		_hasCopied = true;
	}

	/// <summary>
	/// Empties the clipboard if a message was copied to it since the app started
	/// </summary>
	public static void ClearCopiedText()
	{
		if (!_hasCopied)
			return;

		var clipboard = (ClipboardManager)Platform.AppContext.GetSystemService(Context.ClipboardService)!;
		if (OperatingSystem.IsAndroidVersionAtLeast(28))
			clipboard.ClearPrimaryClip();
		else
			clipboard.PrimaryClip = ClipData.NewPlainText(string.Empty, string.Empty);
		_hasCopied = false;
	}
}
