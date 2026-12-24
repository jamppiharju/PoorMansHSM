using Microsoft.AspNetCore.Components.WebView.Maui;

namespace PoorMansHSM.Relay;

/// <summary>
/// Shows the Blazor screens from PoorMansHSM.Relay.Core
/// </summary>
public class MainPage : ContentPage
{
	public MainPage()
	{
		// Keep clear of the status bar, the navigation bar and the keyboard
		SafeAreaEdges = SafeAreaEdges.All;
		this.SetAppThemeColor(BackgroundColorProperty, Color.FromArgb("#F5F7F8"), Color.FromArgb("#12191C"));

		Content = new BlazorWebView
		{
			HostPage = "wwwroot/index.html",
			RootComponents = { new RootComponent { Selector = "#app", ComponentType = typeof(Routes) } }
		};
	}
}
