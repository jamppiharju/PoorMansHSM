using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Maui.Platforms.Android;

namespace PoorMansHSM.Maui;

/// <summary>
/// Shows a decrypted message until the user hides it or leaves the app
/// </summary>
public partial class MessagePage : ContentPage, IQueryAttributable
{
	public const string AliasParameter = "Alias";
	public const string MessageParameter = "Message";
	public const string SavedParameter = "Saved";

	private readonly IMessageStore _messageStore;
	private SavedMessage? _saved;
	private Window? _window;

	public MessagePage(IMessageStore messageStore)
	{
		InitializeComponent();
		_messageStore = messageStore;
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(AliasParameter, out var alias))
			AliasLabel.Text = $"Encrypted for {alias}";
		if (query.TryGetValue(MessageParameter, out var message))
			MessageLabel.Text = message as string;

		if (query.TryGetValue(SavedParameter, out var value) && value is SavedMessage saved)
		{
			_saved = saved;
			DeleteButton.IsVisible = true;
			RetentionLabel.Text = $"The message is hidden when you leave the app. It is kept until {_messageStore.GetDeletionTime(saved).ToLocalTime():g}.";
		}
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		ScreenPrivacy.SetScreenshotsBlocked(true);

		// The page's own Window property is not set yet at this point
		_window = Application.Current!.Windows[0];
		_window.Stopped += OnAppLeft;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		MessageLabel.Text = string.Empty;
		ScreenPrivacy.SetScreenshotsBlocked(false);

		if (_window != null)
			_window.Stopped -= OnAppLeft;
		_window = null;
	}

	private async void OnAppLeft(object? sender, EventArgs e)
	{
		MessageLabel.Text = string.Empty;
		// The page may already be gone, if the phone went online
		if (Shell.Current?.CurrentPage == this)
			await Shell.Current.GoToAsync("..", animate: false);
	}

	private async void OnHideClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("..");

	private async void OnDeleteClicked(object sender, EventArgs e)
	{
		try
		{
			await _messageStore.DeleteAsync(_saved!);
			await Shell.Current.GoToAsync("..");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not delete the message", ex.Message, "OK");
		}
	}

	private void OnCopyClicked(object sender, EventArgs e)
	{
		ScreenPrivacy.CopySensitiveText(MessageLabel.Text);
		CopyButton.Text = "Copied";
	}
}
