using System.Text;
using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Maui.Platforms.Android;
using Contact = PoorMansHSM.Domain.Entities.Contact;

namespace PoorMansHSM.Maui;

public partial class WriteMessagePage : ContentPage, IQueryAttributable
{
	public const string ContactParameter = "Contact";

	private readonly IContactService _contactService;
	private Contact _contact = new();
	private int _maxBytes;
	private bool _isBusy;

	public WriteMessagePage(IContactService contactService)
	{
		InitializeComponent();
		_contactService = contactService;
	}

	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (!query.TryGetValue(ContactParameter, out var value) || value is not Contact contact)
			return;

		_contact = contact;
		_maxBytes = PublicKeyCipher.GetMaxMessageBytes(contact.PublicKey);
		NameLabel.Text = $"To {contact.Name}";
		ShowLength();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		ScreenPrivacy.SetScreenshotsBlocked(true);
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		ScreenPrivacy.SetScreenshotsBlocked(false);
	}

	private void OnMessageChanged(object sender, TextChangedEventArgs e) => ShowLength();

	private void ShowLength()
	{
		// Letters such as å and emoji take more than one byte
		var left = _maxBytes - Encoding.UTF8.GetByteCount(MessageEditor.Text ?? string.Empty);
		LengthLabel.Text = left >= 0 ? $"{left} characters left" : $"{-left} characters too long";
		EncryptButton.IsEnabled = left >= 0 && !string.IsNullOrWhiteSpace(MessageEditor.Text);
	}

	private async void OnEncryptClicked(object sender, EventArgs e)
	{
		if (_isBusy)
			return;

		_isBusy = true;
		try
		{
			var encrypted = await _contactService.EncryptMessageAsync(_contact, MessageEditor.Text);
			MessageEditor.Text = string.Empty;
			await Shell.Current.GoToAsync(nameof(SealedMessagePage), new ShellNavigationQueryParameters
			{
				[SealedMessagePage.NameParameter] = _contact.Name,
				[SealedMessagePage.TextParameter] = encrypted
			});
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not encrypt the message", ex.Message, "OK");
		}
		finally
		{
			_isBusy = false;
		}
	}

	private async void OnDeleteClicked(object sender, EventArgs e)
	{
		try
		{
			if (!await DisplayAlertAsync($"Delete '{_contact.Name}'?", "Scan their public key again if you want to write to them later.", "Delete", "Cancel"))
				return;

			await _contactService.DeleteAsync(_contact);
			await Shell.Current.GoToAsync("..");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not delete the contact", ex.Message, "OK");
		}
	}
}
