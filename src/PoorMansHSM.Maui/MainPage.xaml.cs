using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;
using Contact = PoorMansHSM.Domain.Entities.Contact;

namespace PoorMansHSM.Maui;

public record KeyListItem(KeyPair Key)
{
	public string Alias => Key.Alias;

	public string Details => Key.LastUsedAt is DateTime lastUsed
		? $"Last used {FormatDate(lastUsed)}"
		: $"Created {FormatDate(Key.CreatedAt)}";

	private static string FormatDate(DateTime utc) =>
		DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString("d");
}

public record MessageListItem(SavedMessage Message, DateTime DeletedAt)
{
	public string Title => $"Message for {Message.KeyAlias}";

	public string Details =>
		$"Read {DateTime.SpecifyKind(Message.ReadAt, DateTimeKind.Utc).ToLocalTime():g}, deleted {DeletedAt.ToLocalTime():g}";
}

public partial class MainPage : ContentPage, IQueryAttributable
{
	public const string ScannedTextParameter = "ScannedText";

	private const int MaxAliasLength = 100;

	private readonly ICryptoService _cryptoService;
	private readonly IContactService _contactService;
	private readonly IMessageStore _messageStore;
	private readonly HsmDatabaseInitializer _databaseInitializer;

	// The services share one database context, which can only do one thing at a time
	private readonly SemaphoreSlim _databaseLock = new(1, 1);
	private readonly IDispatcherTimer _expiryTimer;
	private bool _isBusy;
	private bool _recoveryNoticeShown;

	public MainPage(ICryptoService cryptoService, IContactService contactService, IMessageStore messageStore, HsmDatabaseInitializer databaseInitializer)
	{
		InitializeComponent();
		_cryptoService = cryptoService;
		_contactService = contactService;
		_messageStore = messageStore;
		_databaseInitializer = databaseInitializer;

#if TEST_VERSION
		PageLayout.Insert(0, ConnectionCheckSwitch.CreateWarning());
#endif

		_expiryTimer = Dispatcher.CreateTimer();
		_expiryTimer.Interval = TimeSpan.FromSeconds(20);
		_expiryTimer.Tick += async (_, _) => await TryRefreshMessagesAsync();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		_expiryTimer.Start();

		try
		{
			await RefreshAsync();
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not show your keys and contacts", ex.Message, "OK");
		}

		if (((App)Application.Current!).TakeDeletionNotice() is string notice)
			await DisplayAlertAsync("The phone was not offline", notice, "OK");

		if (_databaseInitializer.RestoredKeyCount is int restoredKeys && !_recoveryNoticeShown)
		{
			_recoveryNoticeShown = true;
			await DisplayAlertAsync(
				"Database replaced",
				$"The database could not be opened and was replaced. Keys found on this device: {restoredKeys}. The audit log and key dates were lost.",
				"OK");
		}
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_expiryTimer.Stop();
	}

	/// <summary>
	/// Receives the text from the scan page
	/// </summary>
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(ScannedTextParameter, out var value) && value is string scannedText)
			Dispatcher.Dispatch(async () => await RunAsync(() => OpenAsync(scannedText)));
	}

	private async void OnScanClicked(object sender, EventArgs e) => await RunAsync(async () =>
	{
		if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
		{
			if (await DisplayAlertAsync("Camera is off", "Allow the camera in the app settings to scan QR codes.", "Open settings", "Cancel"))
				AppInfo.Current.ShowSettingsUI();
			return;
		}

		await Shell.Current.GoToAsync(nameof(ScanCipherPage));
	});

	private async void OnSettingsClicked(object sender, EventArgs e) => await RunAsync(() => Shell.Current.GoToAsync(nameof(SettingsPage)));

	private async void OnMessageTapped(object sender, TappedEventArgs e) => await RunAsync(async () =>
	{
		if (sender is BindableObject { BindingContext: MessageListItem item })
			await ReadMessageAsync(item.Message.KeyAlias, item.Message.EncryptedData);
	});

	private async void OnPasteClicked(object sender, EventArgs e) => await RunAsync(async () =>
	{
		await OpenAsync(await Clipboard.Default.GetTextAsync());
	});

	private async void OnNewKeyClicked(object sender, EventArgs e) => await RunAsync(async () =>
	{
		var alias = (await DisplayPromptAsync(
			"New key",
			"Give the key a name. If you turn off the screen lock on this phone, the key stops working for good.",
			accept: "Create",
			placeholder: "For example Work",
			maxLength: MaxAliasLength))?.Trim();
		if (string.IsNullOrEmpty(alias))
			return;

		var keyPair = await WithDatabaseAsync(() => _cryptoService.GenerateKeyPairAsync(alias));
		await ShowKeyAsync(keyPair);
	});

	private async void OnKeyTapped(object sender, TappedEventArgs e) => await RunAsync(async () =>
	{
		if (sender is BindableObject { BindingContext: KeyListItem item })
			await ShowKeyAsync(item.Key);
	});

	private async void OnContactTapped(object sender, TappedEventArgs e) => await RunAsync(async () =>
	{
		if (sender is BindableObject { BindingContext: Contact contact })
			await WriteToAsync(contact);
	});

	private static Task WriteToAsync(Contact contact) =>
		Shell.Current.GoToAsync(nameof(WriteMessagePage), new ShellNavigationQueryParameters { [WriteMessagePage.ContactParameter] = contact });

	private static Task ShowKeyAsync(KeyPair keyPair) =>
		Shell.Current.GoToAsync(nameof(KeyPage), new ShellNavigationQueryParameters { [KeyPage.KeyParameter] = keyPair });

	/// <summary>
	/// Reads a message, or adds a contact if the text is a public key
	/// </summary>
	private async Task OpenAsync(string? text)
	{
		if (!AliasedPayload.TryParse(text, out var alias, out var data))
			await DisplayAlertAsync("Nothing to read", "Scan or copy a whole encrypted message or public key and try again.", "OK");
		else if (PublicKeyCipher.IsPublicKey(data))
			await AddContactAsync(alias, data);
		else
			await ReadMessageAsync(alias, data);
	}

	private async Task AddContactAsync(string keyAlias, string publicKey)
	{
		var ownKeys = await WithDatabaseAsync(_cryptoService.GetAllKeyPairsAsync);
		if (ownKeys.Any(key => key.PublicKey == publicKey))
		{
			await DisplayAlertAsync("This is your own key", $"Let someone else scan the QR code of '{keyAlias}', so they can write to you.", "OK");
			return;
		}

		var contact = await WithDatabaseAsync(() => _contactService.FindByPublicKeyAsync(publicKey));
		if (contact == null)
		{
			var name = (await DisplayPromptAsync(
				"New contact",
				"This is a public key. Whose is it?",
				accept: "Save",
				maxLength: MaxAliasLength,
				initialValue: keyAlias))?.Trim();
			if (string.IsNullOrEmpty(name))
				return;

			contact = await WithDatabaseAsync(() => _contactService.AddAsync(name, keyAlias, publicKey));
		}

		await WriteToAsync(contact);
	}

	private async Task ReadMessageAsync(string alias, string encryptedData)
	{

		string message;
		try
		{
			message = await WithDatabaseAsync(() => _cryptoService.DecryptAsync(alias, encryptedData));
		}
		catch (KeyNotFoundException)
		{
			await DisplayAlertAsync("Key not found", $"The message was encrypted for the key '{alias}', which is not on this phone.", "OK");
			return;
		}

		var parameters = new ShellNavigationQueryParameters
		{
			[MessagePage.AliasParameter] = alias,
			[MessagePage.MessageParameter] = message
		};
		if (await WithDatabaseAsync(() => _messageStore.SaveAsync(alias, encryptedData)) is SavedMessage saved)
			parameters[MessagePage.SavedParameter] = saved;

		await Shell.Current.GoToAsync(nameof(MessagePage), parameters);
	}

	private async Task RefreshMessagesAsync()
	{
		var messages = (await WithDatabaseAsync(_messageStore.GetAllAsync))
			.Select(message => new MessageListItem(message, _messageStore.GetDeletionTime(message)))
			.ToList();
		BindableLayout.SetItemsSource(MessageList, messages);
	}

	private async Task TryRefreshMessagesAsync()
	{
		try
		{
			await RefreshMessagesAsync();
		}
		catch (Exception)
		{
			// Tried again at the next tick, and errors are shown when the page appears
		}
	}

	private async Task RefreshAsync()
	{
		await RefreshMessagesAsync();

		var keys = (await WithDatabaseAsync(_cryptoService.GetAllKeyPairsAsync))
			.Select(key => new KeyListItem(key))
			.ToList();

		BindableLayout.SetItemsSource(KeyList, keys);
		NoKeysLabel.IsVisible = keys.Count == 0;

		var contacts = await WithDatabaseAsync(_contactService.GetAllAsync);
		BindableLayout.SetItemsSource(ContactList, contacts);
		NoContactsLabel.IsVisible = contacts.Count == 0;
	}

	private async Task<T> WithDatabaseAsync<T>(Func<Task<T>> operation)
	{
		await _databaseLock.WaitAsync();
		try
		{
			return await operation();
		}
		finally
		{
			_databaseLock.Release();
		}
	}

	/// <summary>
	/// Runs one user action at a time and shows its errors
	/// </summary>
	private async Task RunAsync(Func<Task> action)
	{
		if (_isBusy)
			return;

		_isBusy = true;
		try
		{
			await action();
		}
		catch (OperationCanceledException)
		{
			// The user dismissed the unlock prompt
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Something went wrong", ex.Message, "OK");
		}
		finally
		{
			_isBusy = false;
		}
	}
}
