using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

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

public partial class MainPage : ContentPage, IQueryAttributable
{
	public const string ScannedTextParameter = "ScannedText";

	private const int MaxAliasLength = 100;

	private readonly ICryptoService _cryptoService;
	private readonly HsmDatabaseInitializer _databaseInitializer;

	// The services share one database context, which can only do one thing at a time
	private readonly SemaphoreSlim _databaseLock = new(1, 1);
	private bool _isBusy;
	private bool _recoveryNoticeShown;

	public MainPage(ICryptoService cryptoService, HsmDatabaseInitializer databaseInitializer)
	{
		InitializeComponent();
		_cryptoService = cryptoService;
		_databaseInitializer = databaseInitializer;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();

		try
		{
			await RefreshKeysAsync();
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Could not show your keys", ex.Message, "OK");
		}

		if (_databaseInitializer.RestoredKeyCount is int restoredKeys && !_recoveryNoticeShown)
		{
			_recoveryNoticeShown = true;
			await DisplayAlertAsync(
				"Database replaced",
				$"The database could not be opened and was replaced. Keys found on this device: {restoredKeys}. The audit log and key dates were lost.",
				"OK");
		}
	}

	/// <summary>
	/// Receives the text from the scan page
	/// </summary>
	public void ApplyQueryAttributes(IDictionary<string, object> query)
	{
		if (query.TryGetValue(ScannedTextParameter, out var value) && value is string scannedText)
			Dispatcher.Dispatch(async () => await RunAsync(() => ReadMessageAsync(scannedText)));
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

	private async void OnPasteClicked(object sender, EventArgs e) => await RunAsync(async () =>
	{
		await ReadMessageAsync(await Clipboard.Default.GetTextAsync());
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

	private static Task ShowKeyAsync(KeyPair keyPair) =>
		Shell.Current.GoToAsync(nameof(KeyPage), new ShellNavigationQueryParameters { [KeyPage.KeyParameter] = keyPair });

	private async Task ReadMessageAsync(string? text)
	{
		if (!AliasedPayload.TryParse(text, out var alias, out var encryptedData))
		{
			await DisplayAlertAsync("No message found", "Scan or copy the whole encrypted message and try again.", "OK");
			return;
		}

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

		await Shell.Current.GoToAsync(nameof(MessagePage), new ShellNavigationQueryParameters
		{
			[MessagePage.AliasParameter] = alias,
			[MessagePage.MessageParameter] = message
		});
	}

	private async Task RefreshKeysAsync()
	{
		var keys = (await WithDatabaseAsync(_cryptoService.GetAllKeyPairsAsync))
			.Select(key => new KeyListItem(key))
			.ToList();

		BindableLayout.SetItemsSource(KeyList, keys);
		NoKeysLabel.IsVisible = keys.Count == 0;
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
