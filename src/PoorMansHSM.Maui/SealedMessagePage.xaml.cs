using PoorMansHSM.Maui.Platforms.Android;

namespace PoorMansHSM.Maui;

/// <summary>
/// Shows an encrypted message as a QR code for the recipient to scan
/// </summary>
public partial class SealedMessagePage : ContentPage, IQueryAttributable
{
	public const string NameParameter = "Name";
	public const string TextParameter = "Text";

	private string _text = string.Empty;

	public SealedMessagePage()
	{
		InitializeComponent();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		ScreenPrivacy.SetScreenshotsBlocked(false);
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		ScreenPrivacy.SetScreenshotsBlocked(true);
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(NameParameter, out var name))
		{
			NameLabel.Text = $"For {name}";
			HelpLabel.Text = $"Let {name} scan this code from the start page of the app. Nobody else can read it, not even you.";
		}

		if (query.TryGetValue(TextParameter, out var value) && value is string text)
		{
			_text = text;
			QrCodeImage.Source = QrCode.CreateImage(text);
		}
	}

	private async void OnDoneClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync("//MainPage");

	private async void OnShareClicked(object sender, EventArgs e)
	{
		try
		{
			await Share.Default.RequestAsync(new ShareTextRequest(_text, "Encrypted message"));
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not share the message", ex.Message, "OK");
		}
	}
}
