namespace TestApplicationForHSM.Interfaces;

/// <summary>
/// Interface for QR code scanning operations
/// </summary>
public interface IQrCodeScanner
{
    /// <summary>
    /// Scans a QR code from the camera
    /// </summary>
    /// <returns>The decoded QR code content, or null if cancelled/failed</returns>
    Task<string?> ScanFromCameraAsync();

    /// <summary>
    /// Scans a QR code from an image file
    /// </summary>
    /// <param name="imagePath">Path to the image file</param>
    /// <returns>The decoded QR code content, or null if not found</returns>
    Task<string?> ScanFromImageAsync(string imagePath);

    /// <summary>
    /// Scans a QR code from clipboard image
    /// </summary>
    /// <returns>The decoded QR code content, or null if not found</returns>
    Task<string?> ScanFromClipboardAsync();
}
