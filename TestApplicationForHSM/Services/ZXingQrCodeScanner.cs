using TestApplicationForHSM.Forms;
using TestApplicationForHSM.Interfaces;
using ZXing;
using ZXing.Windows.Compatibility;

namespace TestApplicationForHSM.Services;

/// <summary>
/// QR code scanner using ZXing.Net
/// </summary>
public class ZXingQrCodeScanner : IQrCodeScanner
{
    private readonly BarcodeReader _reader;

    public ZXingQrCodeScanner()
    {
        _reader = new BarcodeReader
        {
            AutoRotate = true,
            Options = new ZXing.Common.DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
            }
        };
    }

    public Task<string?> ScanFromCameraAsync()
    {
        using var scannerForm = new WebcamScannerForm();
        var result = scannerForm.ShowDialog();
        
        if (result == DialogResult.OK && !string.IsNullOrEmpty(scannerForm.ScannedContent))
        {
            return Task.FromResult<string?>(scannerForm.ScannedContent);
        }
        
        return Task.FromResult<string?>(null);
    }

    public Task<string?> ScanFromImageAsync(string imagePath)
    {
        try
        {
            if (!File.Exists(imagePath))
            {
                return Task.FromResult<string?>(null);
            }

            using var bitmap = (System.Drawing.Bitmap)Image.FromFile(imagePath);
            var result = _reader.Decode(bitmap);
            
            return Task.FromResult(result?.Text);
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    public Task<string?> ScanFromClipboardAsync()
    {
        try
        {
            if (!Clipboard.ContainsImage())
            {
                return Task.FromResult<string?>(null);
            }

            using var image = Clipboard.GetImage();
            if (image == null)
            {
                return Task.FromResult<string?>(null);
            }

            using var bitmap = new System.Drawing.Bitmap(image);
            var result = _reader.Decode(bitmap);
            
            return Task.FromResult(result?.Text);
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    /// <summary>
    /// Scans a QR code from a bitmap image
    /// </summary>
    public string? ScanFromBitmap(System.Drawing.Bitmap bitmap)
    {
        try
        {
            var result = _reader.Decode(bitmap);
            return result?.Text;
        }
        catch
        {
            return null;
        }
    }
}
