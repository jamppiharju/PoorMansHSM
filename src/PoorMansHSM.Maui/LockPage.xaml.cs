using PoorMansHSM.Maui.Platforms.Android.Services;

namespace PoorMansHSM.Maui;

/// <summary>
/// Shown instead of the rest of the app until the user unlocks with fingerprint, face or screen lock
/// </summary>
public partial class LockPage : ContentPage
{
	private readonly Action _onUnlocked;
	private bool _hasAsked;

	public LockPage(Action onUnlocked)
	{
		InitializeComponent();
		_onUnlocked = onUnlocked;
	}

	/// <summary>
	/// Shows the prompt without a tap the first time, but not again if the user dismisses it
	/// </summary>
	public void AskOnce()
	{
		if (_hasAsked)
			return;

		_hasAsked = true;
		Dispatcher.Dispatch(async () => await UnlockAsync());
	}

	private async void OnUnlockClicked(object sender, EventArgs e) => await UnlockAsync();

	private async Task UnlockAsync()
	{
		if (UnlockPrompt.IsShowing)
			return;

		try
		{
			ErrorLabel.Text = string.Empty;
			await UnlockPrompt.ShowAsync("Unlock Poor Man's HSM", subtitle: null, cipher: null);
			_onUnlocked();
		}
		catch (OperationCanceledException)
		{
			// The button asks again
		}
		catch (Exception ex)
		{
			ErrorLabel.Text = ex.Message;
		}
	}
}
