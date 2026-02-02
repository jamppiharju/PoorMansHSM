using System.Drawing.Imaging;
using TestApplicationForHSM.Interfaces;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

namespace TestApplicationForHSM.Services;

/// <summary>
/// QR code generator using ZXing.Net
/// </summary>
public class ZXingQrCodeGenerator : IQrCodeGenerator
{
    public Image GenerateQrCode(string content, int width = 300, int height = 300)
    {
        var writer = new BarcodeWriter
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new EncodingOptions
            {
                Width = width,
                Height = height,
                Margin = 1,
                PureBarcode = false
            }
        };

        return writer.Write(content);
    }

    public void SaveQrCodeToFile(string content, string filePath, int width = 300, int height = 300)
    {
        using var image = GenerateQrCode(content, width, height);
        
        var format = Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => ImageFormat.Jpeg,
            ".bmp" => ImageFormat.Bmp,
            ".gif" => ImageFormat.Gif,
            _ => ImageFormat.Png
        };

        image.Save(filePath, format);
    }

    public byte[] GenerateQrCodeBytes(string content, int width = 300, int height = 300)
    {
        using var image = GenerateQrCode(content, width, height);
        using var ms = new MemoryStream();
        image.Save(ms, ImageFormat.Png);
        return ms.ToArray();
    }
}
