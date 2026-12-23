namespace PoorMansHSM.Maui;

public static class QrCode
{
	private const int Size = 500;

	public static ImageSource CreateImage(string content)
	{
		var writer = new ZXing.BarcodeWriterPixelData
		{
			Format = ZXing.BarcodeFormat.QR_CODE,
			Options = new ZXing.Common.EncodingOptions
			{
				Width = Size,
				Height = Size,
				Margin = 1
			}
		};
		var pixelData = writer.Write(content);

		var info = new SkiaSharp.SKImageInfo(pixelData.Width, pixelData.Height, SkiaSharp.SKColorType.Bgra8888);
		using var image = SkiaSharp.SKImage.FromPixelCopy(info, pixelData.Pixels);
		using var data = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
		var png = data.ToArray();

		return ImageSource.FromStream(() => new MemoryStream(png));
	}
}
