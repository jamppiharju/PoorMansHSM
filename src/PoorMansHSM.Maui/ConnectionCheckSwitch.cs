#if TEST_VERSION
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Maui.Platforms.Android.Services;

namespace PoorMansHSM.Maui;

/// <summary>
/// Lets the test version run on phones with Wi-Fi or a SIM. Not part of the real app.
/// </summary>
public class ConnectionCheckSwitch : VerticalStackLayout
{
	private readonly Switch _switch;

	public ConnectionCheckSwitch()
	{
		Margin = new Thickness(0, 28, 0, 0);
		_switch = new Switch { IsToggled = !Guard.IsCheckDisabled };
		_switch.Toggled += OnToggled;
		SemanticProperties.SetDescription(_switch, "Check Wi-Fi and SIM");

		Add(new Label { Text = "Test version: check Wi-Fi and SIM", FontSize = 17 });
		Add(_switch);
	}

	private static AndroidNetworkGuard Guard =>
		(AndroidNetworkGuard)IPlatformApplication.Current!.Services.GetRequiredService<INetworkGuard>();

	public static Label CreateWarning() => new()
	{
		Text = "TEST VERSION: the Wi-Fi and SIM check is off",
		IsVisible = Guard.IsCheckDisabled,
		TextColor = Colors.White,
		BackgroundColor = Color.FromArgb("#D13438"),
		Padding = 12,
		HorizontalTextAlignment = TextAlignment.Center
	};

	private async void OnToggled(object? sender, ToggledEventArgs e)
	{
		if (e.Value == !Guard.IsCheckDisabled)
			return;

		// Turning the check on carries out the paranoia level at once if the phone has a connection
		var level = IPlatformApplication.Current!.Services.GetRequiredService<IAppSettings>().ParanoiaLevel;
		if (e.Value && level != ParanoiaLevel.LockOnly && !await Application.Current!.Windows[0].Page!.DisplayAlertAsync(
			"Turn on the check?",
			$"If the phone has Wi-Fi or a SIM right now, {(level == ParanoiaLevel.DeleteEverything ? "all messages, keys and contacts" : "all messages")} are deleted at once.",
			"Turn on",
			"Cancel"))
		{
			_switch.IsToggled = false;
			return;
		}

		Guard.IsCheckDisabled = !e.Value;
	}
}
#endif
