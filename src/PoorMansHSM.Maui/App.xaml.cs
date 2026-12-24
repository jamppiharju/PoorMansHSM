using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Services;
using PoorMansHSM.Maui.Platforms.Android;

namespace PoorMansHSM.Maui;

public partial class App : Application
{
	private readonly INetworkGuard _networkGuard;
	private readonly ConnectionResponder _connectionResponder;
	private Window? _window;
	private bool _isStopped;
	private bool _pagesAreOutdated;
	private string? _deletionNotice;

	public App(INetworkGuard networkGuard, ConnectionResponder connectionResponder)
	{
		InitializeComponent();
		_networkGuard = networkGuard;
		_connectionResponder = connectionResponder;

		_networkGuard.Changed += (_, _) => CheckConnection();
		CheckConnection();
	}

	/// <summary>
	/// What was deleted since the last call because of a connection, or null
	/// </summary>
	public string? TakeDeletionNotice()
	{
		var notice = _deletionNotice;
		_deletionNotice = null;
		return notice;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		_window = new Window(_networkGuard.Risk == ConnectionRisk.None ? new AppShell() : CreateOnlinePage());
		_isStopped = false;
		_window.Stopped += (_, _) => _isStopped = true;
		_window.Resumed += (_, _) =>
		{
			_isStopped = false;
			CheckConnection();
		};
		return _window;
	}

	/// <summary>
	/// Also runs while the app is in the background, for as long as Android keeps it running
	/// </summary>
	private void CheckConnection()
	{
		if (_networkGuard.Risk != ConnectionRisk.None)
			Task.Run(RespondAsync);

		MainThread.BeginInvokeOnMainThread(ShowOrHideApp);
	}

	private async Task RespondAsync()
	{
		string? notice;
		try
		{
			notice = await _connectionResponder.RespondAsync() switch
			{
				ParanoiaLevel.DeleteMessages => "All saved messages were deleted.",
				ParanoiaLevel.DeleteEverything => "All messages, keys and contacts were deleted.",
				_ => null
			};
		}
		catch (Exception ex)
		{
			notice = $"Not everything could be deleted: {ex.Message}";
		}

		if (notice == null)
			return;

		MainThread.BeginInvokeOnMainThread(() =>
		{
			ScreenPrivacy.ClearCopiedText();
			_deletionNotice = notice;
			if (_window?.Page is OnlinePage page)
				page.Show(_networkGuard.Risk, notice);
		});
	}

	/// <summary>
	/// Replaces all pages, so that nothing they showed is left after a connection
	/// </summary>
	private void ShowOrHideApp()
	{
		var risk = _networkGuard.Risk;
		_pagesAreOutdated |= risk != ConnectionRisk.None;

		// Android does not allow pages to be replaced in the background
		if (_window == null || _isStopped)
			return;

		if (risk == ConnectionRisk.None)
		{
			if (_pagesAreOutdated)
				_window.Page = new AppShell();
			_pagesAreOutdated = false;
		}
		else if (_window.Page is OnlinePage page)
			page.Show(risk, _deletionNotice);
		else
			_window.Page = CreateOnlinePage();
	}

	private OnlinePage CreateOnlinePage()
	{
		var page = new OnlinePage();
		page.Show(_networkGuard.Risk, _deletionNotice);
		return page;
	}
}
