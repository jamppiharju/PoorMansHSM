using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Maui.Platforms.Android;

namespace PoorMansHSM.Maui;

public partial class KeyPage : ContentPage, IQueryAttributable
{
	public const string KeyParameter = "Key";

	private readonly ICryptoService _cryptoService;
	private readonly ISecureKeyStore _secureKeyStore;
	private KeyPair _key = new();

	public KeyPage(ICryptoService cryptoService, ISecureKeyStore secureKeyStore)
	{
		InitializeComponent();
		_cryptoService = cryptoService;
		_secureKeyStore = secureKeyStore;
	}

	private string PublicKeyText => $"{_key.Alias}:{_key.PublicKey}";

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

	public async void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (!query.TryGetValue(KeyParameter, out var value) || value is not KeyPair key)
			return;

		_key = key;
		AliasLabel.Text = key.Alias;

		try
		{
			QrCodeImage.Source = QrCode.CreateImage(PublicKeyText);
			ProtectionLabel.Text = Describe(await _secureKeyStore.GetProtectionAsync(key.Alias));
		}
		catch (Exception ex)
		{
			ProtectionLabel.Text = ex.Message;
		}
	}

	private static string Describe(KeyProtection protection)
	{
		var unlock = protection.RequiresUnlock
			? "Locked with fingerprint, face or screen lock."
			: "This key was created before keys had a lock. Create a new key and delete this one to protect your messages.";
		var storage = protection.IsHardwareBacked
			? "Stored in this phone's secure hardware."
			: "Stored in software, because this phone has no secure hardware for keys.";
		return $"{unlock}\n{storage}";
	}

	private async void OnShareClicked(object sender, EventArgs e)
	{
		try
		{
			await Share.Default.RequestAsync(new ShareTextRequest(PublicKeyText, $"Public key {_key.Alias}"));
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not share the key", ex.Message, "OK");
		}
	}

	private async void OnDeleteClicked(object sender, EventArgs e)
	{
		try
		{
			var confirmed = await DisplayAlertAsync(
				$"Delete '{_key.Alias}'?",
				"Messages encrypted for this key can never be read again. This can't be undone.",
				"Delete",
				"Cancel");
			if (!confirmed)
				return;

			await _cryptoService.DeleteKeyPairAsync(_key.Alias);
			await Shell.Current.GoToAsync("..");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not delete the key", ex.Message, "OK");
		}
	}
}
