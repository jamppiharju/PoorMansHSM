namespace PoorMansHSM.Domain.Interfaces;

/// <summary>
/// Platform-specific secure key storage abstraction (Android Keystore, etc.)
/// </summary>
public interface ISecureKeyStore
{
    /// <summary>
    /// Generates and stores a key pair in the platform's secure storage
    /// </summary>
    /// <param name="alias">Unique identifier for the key</param>
    /// <returns>The public key in Base64 format</returns>
    Task<string> GenerateKeyPairAsync(string alias);

    /// <summary>
    /// Decrypts data using a key stored in secure storage, after the user has unlocked it
    /// </summary>
    /// <exception cref="OperationCanceledException">The user did not unlock the key</exception>
    /// <param name="alias">Key identifier</param>
    /// <param name="encryptedData">Base64 encoded encrypted data</param>
    /// <returns>Decrypted plaintext</returns>
    Task<string> DecryptAsync(string alias, string encryptedData);

    /// <summary>
    /// Retrieves the public key for a given alias
    /// </summary>
    /// <param name="alias">Key identifier</param>
    /// <returns>Public key in Base64 format, or null if not found</returns>
    Task<string?> GetPublicKeyAsync(string alias);

    /// <summary>
    /// Describes how a key is protected on this device
    /// </summary>
    Task<KeyProtection> GetProtectionAsync(string alias);

    /// <summary>
    /// Checks if a key exists in secure storage
    /// </summary>
    Task<bool> KeyExistsAsync(string alias);

    /// <summary>
    /// Securely deletes a key from secure storage
    /// </summary>
    Task DeleteKeyAsync(string alias);

    /// <summary>
    /// Lists all key aliases in secure storage
    /// </summary>
    Task<IEnumerable<string>> GetAllKeyAliasesAsync();
}

/// <param name="RequiresUnlock">The key can only be used after fingerprint, face or screen lock</param>
/// <param name="IsHardwareBacked">The private key is held by secure hardware rather than software</param>
public record KeyProtection(bool RequiresUnlock, bool IsHardwareBacked);
