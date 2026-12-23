using ZXing.Net.Maui;

namespace PoorMansHSM.Maui;

public partial class ScanCipherPage : ContentPage
{
	private bool _isProcessing;

	public ScanCipherPage()
	{
		InitializeComponent();
		CameraView.Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode };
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

			// Must dispatch UI operations to main thread
			MainThread.BeginInvokeOnMainThread(async () =>
				await Shell.Current.GoToAsync("..", new ShellNavigationQueryParameters
				{
					[MainPage.ScannedTextParameter] = barcode.Value
				}));
		}
	}

	private async void OnCancelClicked(object sender, EventArgs e)
	{
		await Shell.Current.GoToAsync("..");
	}
}
