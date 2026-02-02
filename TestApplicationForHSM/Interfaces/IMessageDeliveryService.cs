namespace TestApplicationForHSM.Interfaces;

/// <summary>
/// Interface for message delivery services (WhatsApp, Signal, Telegram, etc.)
/// </summary>
public interface IMessageDeliveryService
{
    /// <summary>
    /// Gets the name of the delivery service
    /// </summary>
    string ServiceName { get; }

    /// <summary>
    /// Gets the icon or identifier for the service
    /// </summary>
    string ServiceIcon { get; }

    /// <summary>
    /// Checks if the service is available/configured
    /// </summary>
    Task<bool> IsAvailableAsync();

    /// <summary>
    /// Sends an encrypted message through this service
    /// </summary>
    /// <param name="recipient">Recipient identifier (phone number, username, etc.)</param>
    /// <param name="encryptedMessage">The encrypted message in format "alias:base64EncryptedData"</param>
    /// <returns>True if sent successfully</returns>
    Task<bool> SendMessageAsync(string recipient, string encryptedMessage);

    /// <summary>
    /// Sends an encrypted message as a QR code image through this service
    /// </summary>
    /// <param name="recipient">Recipient identifier</param>
    /// <param name="qrCodeImage">The QR code image as byte array</param>
    /// <returns>True if sent successfully</returns>
    Task<bool> SendQrCodeAsync(string recipient, byte[] qrCodeImage);

    /// <summary>
    /// Gets configuration requirements for this service
    /// </summary>
    IEnumerable<string> GetConfigurationRequirements();

    /// <summary>
    /// Configures the service with the provided settings
    /// </summary>
    Task<bool> ConfigureAsync(Dictionary<string, string> settings);
}
