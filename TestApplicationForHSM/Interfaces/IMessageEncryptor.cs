namespace TestApplicationForHSM.Interfaces;

/// <summary>
/// Interface for encrypting messages using stored public keys
/// </summary>
public interface IMessageEncryptor
{
    /// <summary>
    /// Encrypts a message using the public key for the specified alias
    /// </summary>
    /// <param name="alias">The key alias</param>
    /// <param name="plainText">The message to encrypt</param>
    /// <returns>Encrypted message in format "alias:base64EncryptedData"</returns>
    Task<string> EncryptMessageAsync(string alias, string plainText);

    /// <summary>
    /// Validates that a message can be encrypted (key exists, message not too long)
    /// </summary>
    /// <param name="alias">The key alias</param>
    /// <param name="plainText">The message to encrypt</param>
    /// <returns>Validation result with any error message</returns>
    Task<(bool IsValid, string? ErrorMessage)> ValidateMessageAsync(string alias, string plainText);

    /// <summary>
    /// Gets the maximum message length for RSA-OAEP encryption
    /// </summary>
    int MaxMessageLength { get; }
}
