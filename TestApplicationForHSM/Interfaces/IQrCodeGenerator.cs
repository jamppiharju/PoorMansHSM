namespace TestApplicationForHSM.Interfaces;

/// <summary>
/// Interface for QR code generation
/// </summary>
public interface IQrCodeGenerator
{
    /// <summary>
    /// Generates a QR code image from content
    /// </summary>
    /// <param name="content">The content to encode</param>
    /// <param name="width">Width of the QR code image</param>
    /// <param name="height">Height of the QR code image</param>
    /// <returns>The QR code as a bitmap image</returns>
    System.Drawing.Image GenerateQrCode(string content, int width = 300, int height = 300);

    /// <summary>
    /// Generates a QR code and saves it to a file
    /// </summary>
    /// <param name="content">The content to encode</param>
    /// <param name="filePath">Path to save the image</param>
    /// <param name="width">Width of the QR code image</param>
    /// <param name="height">Height of the QR code image</param>
    void SaveQrCodeToFile(string content, string filePath, int width = 300, int height = 300);

    /// <summary>
    /// Generates a QR code as byte array (PNG format)
    /// </summary>
    /// <param name="content">The content to encode</param>
    /// <param name="width">Width of the QR code image</param>
    /// <param name="height">Height of the QR code image</param>
    /// <returns>PNG image as byte array</returns>
    byte[] GenerateQrCodeBytes(string content, int width = 300, int height = 300);
}
