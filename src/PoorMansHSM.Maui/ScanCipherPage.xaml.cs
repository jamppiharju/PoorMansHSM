using ZXing.Net.Maui;

namespace PoorMansHSM.Maui;

public partial class ScanCipherPage : ContentPage
{
	public ScanCipherPage()
	{
		InitializeComponent();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		CameraView.IsDetecting = true;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		CameraView.IsDetecting = false;
	}

	private async void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
	{
		var barcode = e.Results?.FirstOrDefault();
		if (barcode != null && !string.IsNullOrWhiteSpace(barcode.Value))
		{
			CameraView.IsDetecting = false;
			
			// Store the scanned cipher using Preferences
			Preferences.Set("ScannedCipher", barcode.Value);
			
			await DisplayAlert("QR Code Scanned", "Cipher text loaded. Returning to main page.", "OK");
			await Shell.Current.GoToAsync("..");
		}
	}

	private async void OnCancelClicked(object sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("..");
	}
}
