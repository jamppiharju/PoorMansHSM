using ZXing.Net.Maui;

namespace PoorMansHSM.Maui;

public partial class ScanCipherPage : ContentPage
{
	private bool _isProcessing;

	public ScanCipherPage()
	{
		InitializeComponent();
	}

	protected override void OnAppearing()
	{
		base.OnAppearing();
		_isProcessing = false;
		CameraView.IsDetecting = true;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		CameraView.IsDetecting = false;
	}

	private void OnBarcodesDetected(object sender, BarcodeDetectionEventArgs e)
	{
		// Prevent multiple detections
		if (_isProcessing)
			return;

		var barcode = e.Results?.FirstOrDefault();
		if (barcode != null && !string.IsNullOrWhiteSpace(barcode.Value))
		{
			_isProcessing = true;
			CameraView.IsDetecting = false;

			// Store the scanned cipher using Preferences
			Preferences.Set("ScannedCipher", barcode.Value);

			// Must dispatch UI operations to main thread
			MainThread.BeginInvokeOnMainThread(async () =>
			{
				await DisplayAlertAsync("QR Code Scanned", "Cipher text loaded. Returning to main page.", "OK");
				await Shell.Current.GoToAsync("..");
			});
		}
	}

	private async void OnCancelClicked(object sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("..");
	}
}
