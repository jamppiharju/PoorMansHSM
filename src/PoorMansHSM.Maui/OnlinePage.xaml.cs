using Android.Content;
using Android.Provider;

namespace PoorMansHSM.Maui;

/// <summary>
/// Shown instead of the rest of the app while the phone has a network connection
/// </summary>
public partial class OnlinePage : ContentPage
{
	public OnlinePage()
	{
		InitializeComponent();
	}

	private void OnSettingsClicked(object sender, EventArgs e) =>
		Platform.CurrentActivity?.StartActivity(new Intent(Settings.ActionWirelessSettings));
}
