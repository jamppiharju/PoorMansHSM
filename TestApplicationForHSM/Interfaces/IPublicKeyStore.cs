namespace TestApplicationForHSM.Interfaces;

/// <summary>
/// Interface for managing stored public keys from HSM devices
/// </summary>
public interface IPublicKeyStore
{
    /// <summary>
    /// Stores a public key with its alias
    /// </summary>
    /// <param name="alias">The key alias</param>
    /// <param name="publicKeyBase64">The public key in Base64 format</param>
    /// <param name="description">Optional description for the key</param>
    Task SavePublicKeyAsync(string alias, string publicKeyBase64, string? description = null);

    /// <summary>
    /// Retrieves a public key by alias
    /// </summary>
    /// <param name="alias">The key alias</param>
    /// <returns>The public key in Base64 format, or null if not found</returns>
    Task<string?> GetPublicKeyAsync(string alias);

    /// <summary>
    /// Gets all stored public keys
    /// </summary>
    /// <returns>Dictionary of alias to public key info</returns>
    Task<IEnumerable<PublicKeyInfo>> GetAllPublicKeysAsync();

    /// <summary>
    /// Deletes a public key by alias
    /// </summary>
    /// <param name="alias">The key alias</param>
    Task DeletePublicKeyAsync(string alias);

    /// <summary>
    /// Checks if a public key exists
    /// </summary>
    /// <param name="alias">The key alias</param>
    Task<bool> KeyExistsAsync(string alias);

    /// <summary>
    /// Imports a public key from QR code content (format: "alias:publicKeyBase64")
    /// </summary>
    /// <param name="qrContent">The QR code content</param>
    /// <returns>The parsed alias, or null if invalid format</returns>
    Task<string?> ImportFromQrCodeAsync(string qrContent);
}

/// <summary>
/// Information about a stored public key
/// </summary>
public class PublicKeyInfo
{
    public string Alias { get; set; } = string.Empty;
    public string PublicKeyBase64 { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime ImportedAt { get; set; }
    public DateTime? LastUsedAt { get; set; }
}
