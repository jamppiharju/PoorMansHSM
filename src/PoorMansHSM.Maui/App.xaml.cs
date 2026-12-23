using PoorMansHSM.Domain.Interfaces;

namespace PoorMansHSM.Maui;

public partial class App : Application
{
	private readonly INetworkGuard _networkGuard;
	private Window? _window;
	private bool _isStopped;

	public App(INetworkGuard networkGuard)
	{
		InitializeComponent();
		_networkGuard = networkGuard;
		_networkGuard.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(ShowOrHideApp);
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		_window = new Window(_networkGuard.IsOnline ? new OnlinePage() : new AppShell());
		_isStopped = false;
		_window.Stopped += (_, _) => _isStopped = true;
		_window.Resumed += (_, _) =>
		{
			_isStopped = false;
			ShowOrHideApp();
		};
		return _window;
	}

	/// <summary>
	/// Replaces all pages, so that nothing they showed is left when the phone goes online
	/// </summary>
	private void ShowOrHideApp()
	{
		// Android does not allow pages to be replaced in the background
		if (_window == null || _isStopped)
			return;

		if (_networkGuard.IsOnline && _window.Page is not OnlinePage)
			_window.Page = new OnlinePage();
		else if (!_networkGuard.IsOnline && _window.Page is OnlinePage)
			_window.Page = new AppShell();
	}
}
