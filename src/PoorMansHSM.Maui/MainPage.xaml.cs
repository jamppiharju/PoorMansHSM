using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Maui;

public partial class MainPage : ContentPage
{
	private readonly ICryptoService _cryptoService;
	private readonly HsmDbContext _dbContext;
	private string? _scannedCipher;

	public MainPage(ICryptoService cryptoService, HsmDbContext dbContext)
	{
		InitializeComponent();
		_cryptoService = cryptoService;
		_dbContext = dbContext;
		
		// Ensure database is created
		_dbContext.Database.EnsureCreated();
	}

	private async void OnGenerateKeyClicked(object sender, EventArgs e)
	{
		try
		{
			var alias = KeyAliasEntry.Text?.Trim();
			if (string.IsNullOrWhiteSpace(alias))
			{
				await DisplayAlert("Error", "Please enter a key alias", "OK");
				return;
			}

			var keyPair = await _cryptoService.GenerateKeyPairAsync(alias);
			ResultLabel.Text = $"Key pair generated successfully!\nAlias: {keyPair.Alias}\nCreated: {keyPair.CreatedAt:yyyy-MM-dd HH:mm:ss}";
			KeyAliasEntry.Text = string.Empty;
		}
		catch (Exception ex)
		{
			await DisplayAlert("Error", ex.Message, "OK");
		}
	}

	private async void OnListKeysClicked(object sender, EventArgs e)
	{
		try
		{
			var keys = await _cryptoService.GetAllKeyPairsAsync();
			var keyList = keys.ToList();
			
			if (!keyList.Any())
			{
				ResultLabel.Text = "No keys found. Generate a key pair first.";
				return;
			}

			var result = "Available Keys:\n\n";
			foreach (var key in keyList)
			{
				result += $"• {key.Alias}\n  Created: {key.CreatedAt:yyyy-MM-dd HH:mm:ss}\n";
				if (key.LastUsedAt.HasValue)
					result += $"  Last Used: {key.LastUsedAt.Value:yyyy-MM-dd HH:mm:ss}\n";
				result += "\n";
			}
			
			ResultLabel.Text = result;
		}
		catch (Exception ex)
		{
			await DisplayAlert("Error", ex.Message, "OK");
		}
	}

	private async void OnScanQRClicked(object sender, EventArgs e)
	{
		try
		{
			await Shell.Current.GoToAsync(nameof(ScanCipherPage));
		}
		catch (Exception ex)
		{
			await DisplayAlert("Error", ex.Message, "OK");
		}
	}

	private async void OnDecryptClicked(object sender, EventArgs e)
	{
		try
		{
			var cipherText = CipherTextEditor.Text?.Trim();
			if (string.IsNullOrWhiteSpace(cipherText))
			{
				await DisplayAlert("Error", "Please enter or scan encrypted data", "OK");
				return;
			}

			// Parse the cipher text to extract alias and encrypted data
			// Expected format: "alias:encryptedData"
			var parts = cipherText.Split(':', 2);
			if (parts.Length != 2)
			{
				await DisplayAlert("Error", "Invalid cipher format. Expected: alias:encryptedData", "OK");
				return;
			}

			var alias = parts[0].Trim();
			var encryptedData = parts[1].Trim();

			var decrypted = await _cryptoService.DecryptAsync(alias, encryptedData);
			ResultLabel.Text = $"Decrypted successfully!\n\nAlias: {alias}\n\nDecrypted text:\n{decrypted}";
			CipherTextEditor.Text = string.Empty;
		}
		catch (KeyNotFoundException ex)
		{
			await DisplayAlert("Error", ex.Message, "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlert("Error", $"Decryption failed: {ex.Message}", "OK");
		}
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		
		// Check if we have scanned cipher data from the QR scan page
		if (Preferences.ContainsKey("ScannedCipher"))
		{
			_scannedCipher = Preferences.Get("ScannedCipher", string.Empty);
			if (!string.IsNullOrWhiteSpace(_scannedCipher))
			{
				CipherTextEditor.Text = _scannedCipher;
				Preferences.Remove("ScannedCipher");
			}
		}
	}
}

