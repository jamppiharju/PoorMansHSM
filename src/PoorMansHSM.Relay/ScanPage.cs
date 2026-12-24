using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace PoorMansHSM.Relay;

/// <summary>
/// Scans one QR code with the camera
/// </summary>
public class ScanPage : ContentPage
{
	private readonly TaskCompletionSource<string?> _result = new();
	private readonly CameraBarcodeReaderView _camera;

	public ScanPage()
	{
		Title = "Scan QR code";
		BackgroundColor = Colors.Black;

		_camera = new CameraBarcodeReaderView
		{
			Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode },
			IsDetecting = true
		};
		_camera.BarcodesDetected += OnBarcodesDetected;

		var cancelButton = new Button { Text = "Cancel", BackgroundColor = Colors.White, TextColor = Colors.Black };
		cancelButton.Clicked += (_, _) => _result.TrySetResult(null);

		Content = new Grid
		{
			Children =
			{
				_camera,
				new VerticalStackLayout
				{
					VerticalOptions = LayoutOptions.End,
					HorizontalOptions = LayoutOptions.Center,
					Padding = 20,
					Spacing = 10,
					Children =
					{
						new Label
						{
							Text = "Point the camera at the QR code on the offline phone",
							TextColor = Colors.White,
							BackgroundColor = Color.FromArgb("#B0000000"),
							Padding = 12,
							HorizontalTextAlignment = TextAlignment.Center
						},
						cancelButton
					}
				}
			}
		};
	}

	/// <summary>
	/// The scanned text, or null if the user cancelled
	/// </summary>
	public Task<string?> Result => _result.Task;

	protected override bool OnBackButtonPressed()
	{
		_result.TrySetResult(null);
		return true;
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		_camera.IsDetecting = false;
		_result.TrySetResult(null);
	}

	private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
	{
		if (e.Results?.FirstOrDefault()?.Value is { } text && !string.IsNullOrWhiteSpace(text))
			_result.TrySetResult(text);
	}
}
