namespace PoorMansHSM.Relay;

public class App(MauiDevice device) : Application
{
	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new MainPage()) { Title = "PoorMansHSM Relay" };
		window.Resumed += (_, _) => device.OnResumed();
		return window;
	}
}
