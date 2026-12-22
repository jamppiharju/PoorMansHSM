using PoorMansHSM.Domain;
using PoorMansHSM.Domain.Interfaces;
using PoorMansHSM.Domain.Entities;
using PoorMansHSM.Infrastructure.Data;

namespace PoorMansHSM.Maui;

public partial class MainPage : ContentPage
{
	private readonly ICryptoService _cryptoService;
	private readonly HsmDatabaseInitializer _databaseInitializer;
	private bool _recoveryNoticeShown;
	private string? _scannedCipher;
	private List<KeyPair> _keyPairs = new();

	public MainPage(ICryptoService cryptoService, HsmDatabaseInitializer databaseInitializer)
	{
		InitializeComponent();
		_cryptoService = cryptoService;
		_databaseInitializer = databaseInitializer;
	}

	private async void OnGenerateKeyClicked(object sender, EventArgs e)
	{
		try
		{
			var alias = KeyAliasEntry.Text?.Trim();
			if (string.IsNullOrWhiteSpace(alias))
			{
				await DisplayAlertAsync("Error", "Please enter a key alias", "OK");
				return;
			}

			var keyPair = await _cryptoService.GenerateKeyPairAsync(alias);
			ResultLabel.Text = $"Key pair generated successfully!\nAlias: {keyPair.Alias}\nCreated: {keyPair.CreatedAt:yyyy-MM-dd HH:mm:ss}";
			KeyAliasEntry.Text = string.Empty;
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", ex.Message, "OK");
		}
	}

	private async void OnListKeysClicked(object sender, EventArgs e)
	{
		try
		{
			var keys = await _cryptoService.GetAllKeyPairsAsync();
			var keyList = keys.ToList();
			
			_keyPairs = keyList;
			KeyPicker.ItemsSource = _keyPairs.Select(k => k.Alias).ToList();
			KeyListContainer.IsVisible = keyList.Any();
			QrCodeContainer.IsVisible = false;
			KeyPicker.SelectedIndex = -1;
			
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
			await DisplayAlertAsync("Error", ex.Message, "OK");
		}
	}

	private async void OnKeySelected(object sender, EventArgs e)
	{
		try
		{
			if (KeyPicker.SelectedIndex < 0 || KeyPicker.SelectedIndex >= _keyPairs.Count)
			{
				QrCodeContainer.IsVisible = false;
				return;
			}

			var selectedKey = _keyPairs[KeyPicker.SelectedIndex];
			SelectedKeyAliasLabel.Text = $"Alias: {selectedKey.Alias}";
			
			// Generate QR code for the public key
			var qrContent = $"{selectedKey.Alias}:{selectedKey.PublicKey}";
			var qrImage = GenerateQrCode(qrContent);
			
			if (qrImage != null)
			{
				QrCodeImage.Source = qrImage;
				QrCodeContainer.IsVisible = true;
			}
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", $"Failed to generate QR code: {ex.Message}", "OK");
		}
	}

	private ImageSource? GenerateQrCode(string content)
	{
		var writer = new ZXing.BarcodeWriterPixelData
		{
			Format = ZXing.BarcodeFormat.QR_CODE,
			Options = new ZXing.Common.EncodingOptions
			{
				Width = 500,
				Height = 500,
				Margin = 1
			}
		};

		var pixelData = writer.Write(content);
		
		// Convert to PNG using SkiaSharp
		using var bitmap = new SkiaSharp.SKBitmap(pixelData.Width, pixelData.Height);
		
		for (int y = 0; y < pixelData.Height; y++)
		{
			for (int x = 0; x < pixelData.Width; x++)
			{
				var index = (y * pixelData.Width + x) * 4;
				var r = pixelData.Pixels[index];
				var g = pixelData.Pixels[index + 1];
				var b = pixelData.Pixels[index + 2];
				var a = pixelData.Pixels[index + 3];
				bitmap.SetPixel(x, y, new SkiaSharp.SKColor(r, g, b, a));
			}
		}

		using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
		using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
		var stream = new MemoryStream(data.ToArray());
		
		return ImageSource.FromStream(() => stream);
	}

	private async void OnScanQRClicked(object sender, EventArgs e)
	{
		try
		{
			await Shell.Current.GoToAsync(nameof(ScanCipherPage));
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", ex.Message, "OK");
		}
	}

	private async void OnDecryptClicked(object sender, EventArgs e)
	{
		try
		{
			var cipherText = CipherTextEditor.Text?.Trim();
			if (string.IsNullOrWhiteSpace(cipherText))
			{
				await DisplayAlertAsync("Error", "Please enter or scan encrypted data", "OK");
				return;
			}

			// Parse the cipher text to extract alias and encrypted data
			// Expected format: "alias:encryptedData"
			if (!AliasedPayload.TryParse(cipherText, out var alias, out var encryptedData))
			{
				await DisplayAlertAsync("Error", "Invalid cipher format. Expected: alias:encryptedData", "OK");
				return;
			}

			var decrypted = await _cryptoService.DecryptAsync(alias, encryptedData);
			ResultLabel.Text = $"Decrypted successfully!\n\nAlias: {alias}\n\nDecrypted text:\n{decrypted}";
			CipherTextEditor.Text = string.Empty;
		}
		catch (KeyNotFoundException ex)
		{
			await DisplayAlertAsync("Error", ex.Message, "OK");
		}
		catch (Exception ex)
		{
			await DisplayAlertAsync("Error", $"Decryption failed: {ex.Message}", "OK");
		}
	}

	protected override async void OnAppearing()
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

		if (_databaseInitializer.RestoredKeyCount is int restoredKeys && !_recoveryNoticeShown)
		{
			_recoveryNoticeShown = true;
			await DisplayAlertAsync(
				"Database replaced",
				$"The database could not be opened and was replaced. Keys found on this device: {restoredKeys}. The audit log and key dates were lost.",
				"OK");
		}
	}
}

