using Android.Content;
using Android.Provider;
using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui;

/// <summary>
/// Shown instead of the rest of the app while the phone is not offline
/// </summary>
public partial class OnlinePage : ContentPage
{
	public OnlinePage()
	{
		InitializeComponent();
#if TEST_VERSION
		PageLayout.Add(new ConnectionCheckSwitch());
#endif
	}

	public void Show(ConnectionRisk risk, string? deletionNotice)
	{
		var steps = new List<string>();
		if (risk.HasFlag(ConnectionRisk.Wifi))
			steps.Add("Turn off Wi-Fi.");
		if (risk.HasFlag(ConnectionRisk.Sim))
			steps.Add("Take out the SIM card, or turn off the eSIM.");
		if (steps.Count == 0)
			steps.Add("Turn off the network connection.");

		ReasonLabel.Text = string.Join("\n", steps);
		NoticeLabel.Text = deletionNotice ?? "Nothing has been deleted.";
	}

	private void OnSettingsClicked(object sender, EventArgs e) =>
		Platform.CurrentActivity?.StartActivity(new Intent(Settings.ActionWirelessSettings));
}
