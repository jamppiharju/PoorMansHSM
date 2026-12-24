using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Services;
using PoorMansHSM.Maui.Platforms.Android;
using PoorMansHSM.Maui.Platforms.Android.Services;

namespace PoorMansHSM.Maui;

public partial class App : Application
{
	private readonly INetworkGuard _networkGuard;
	private readonly ConnectionResponder _connectionResponder;
	private Window? _window;
	private bool _isStopped;
	private bool _isActive;
	private bool _isUnlocked;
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
		_window = new Window();
		_isStopped = false;
		_isActive = false;
		_isUnlocked = false;
		ShowRightPage();

		_window.Activated += (_, _) =>
		{
			_isActive = true;
			(_window.Page as LockPage)?.AskOnce();
		};
		_window.Deactivated += (_, _) => _isActive = false;
		_window.Stopped += (_, _) =>
		{
			_isStopped = true;

			// Before Android 11 the unlock prompt itself can cover the app
			if (OperatingSystem.IsAndroidVersionAtLeast(30) || !UnlockPrompt.IsShowing)
				_isUnlocked = false;
		};
		_window.Resumed += (_, _) =>
		{
			_isStopped = false;
			ShowRightPage(); // At once, so that the old page is never seen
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

		MainThread.BeginInvokeOnMainThread(ShowRightPage);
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
	/// Replaces all pages when the phone goes online or the app is locked, so that nothing they showed is left
	/// </summary>
	private void ShowRightPage()
	{
		var risk = _networkGuard.Risk;
		_pagesAreOutdated |= risk != ConnectionRisk.None;

		// Android does not allow pages to be replaced in the background
		if (_window == null || _isStopped)
			return;

		if (risk != ConnectionRisk.None)
		{
			var page = _window.Page as OnlinePage ?? new OnlinePage();
			page.Show(risk, _deletionNotice);
			SetPage(page);
		}
		else if (!_isUnlocked && UnlockPrompt.HasScreenLock)
		{
			SetPage(_window.Page as LockPage ?? new LockPage(OnUnlocked));
			if (_isActive)
				((LockPage)_window.Page!).AskOnce();
		}
		else if (_window.Page is not AppShell || _pagesAreOutdated)
		{
			_pagesAreOutdated = false;
			SetPage(new AppShell());
		}
	}

	private void SetPage(Page page)
	{
		if (_window!.Page != page)
			_window.Page = page;
	}

	private void OnUnlocked()
	{
		_isUnlocked = true;
		ShowRightPage();
	}
}
